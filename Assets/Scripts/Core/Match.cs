using System;
using System.Collections.Generic;

namespace MaviKirmizi
{
    public sealed class Contributor
    {
        public string UserId, Name;
        public Team Team;
        public long Coins;
        internal int Place; // index in the ranking
    }

    /// <summary>Turns viewer events into battle actions and runs one round after another.</summary>
    public sealed class Match
    {
        private sealed class Viewer
        {
            public string Name;
            public bool HasTeam;
            public Team Team;
            public int FreeSoldierRound = -1;
            public double LastSeen;
        }

        private struct Order
        {
            public UnitKind Kind;
            public string UserId, Owner;
            public int Count;
            public bool Paid;
        }

        /// <summary>Far above any real gift. One broken event must not fill the line for the rest of the stream.</summary>
        private const int MaxRepeat = 10000;

        private readonly GameRules _rules;
        private readonly Random _random;
        private readonly Dictionary<string, Viewer> _viewers = new Dictionary<string, Viewer>();
        private readonly Dictionary<string, Contributor> _contributors = new Dictionary<string, Contributor>();
        private readonly List<Contributor> _ranking = new List<Contributor>();
        private readonly LinkedList<Order>[] _orders = { new LinkedList<Order>(), new LinkedList<Order>() };
        private readonly int[,] _waiting = new int[Teams.Count, (int)UnitKind.Giant + 1]; // units in _orders by kind, asked for every frame
        // While a side merges: the one waiting order of each viewer and kind. Null otherwise.
        private readonly Dictionary<(string, UnitKind), LinkedListNode<Order>>[] _merging = new Dictionary<(string, UnitKind), LinkedListNode<Order>>[Teams.Count];
        private readonly int[] _wins = new int[Teams.Count];
        private double _clock;
        private float _guardTimer;
        private readonly bool[] _lastStandAnnounced = new bool[Teams.Count];
        private readonly int[] _active = new int[Teams.Count];
        private float _activeTimer;

        /// <summary>Text to show, and the side it belongs to.</summary>
        public event Action<string, Team> Announced;
        /// <summary>Name, side and number of likes that repaired a castle.</summary>
        public event Action<string, Team, int> Liked;
        public event Action<RoundResult> RoundEnded;

        public Match(GameRules rules, int seed, Sides sides = null)
        {
            Sides = sides ?? Sides.Classic;
            _rules = rules;
            _random = new Random(seed);
            Battle = new Battle(rules, _random);
        }

        public Battle Battle { get; }
        public Sides Sides { get; private set; }
        public int Round { get; private set; }
        public float IntermissionLeft { get; private set; }
        public bool InIntermission => Battle.Result != RoundResult.None;
        public int ActiveViewers => _active[0] + _active[1];

        /// <summary>Contributors of this round, highest first.</summary>
        public IReadOnlyList<Contributor> Ranking => _ranking;

        public int Wins(Team team) => _wins[(int)team];

        public int Waiting(Team team)
        {
            int sum = 0;
            for (int kind = 0; kind < _waiting.GetLength(1); kind++) sum += _waiting[(int)team, kind];
            return sum;
        }

        /// <summary>True while waiting units of one viewer come out as one.</summary>
        public bool IsMerging(Team team) => _merging[(int)team] != null;

        public bool TryGetTeam(string userId, out Team team)
        {
            team = Team.Blue;
            if (!_viewers.TryGetValue(userId, out Viewer v) || !v.HasTeam) return false;
            team = v.Team;
            return true;
        }

        // During the intermission everything a viewer does already counts for the round that is about to start.
        private int CurrentRound => InIntermission ? Round + 1 : Round;

        public void Handle(LiveEvent e)
        {
            if (string.IsNullOrEmpty(e.UserId) || e.IsUnfinishedStreak) return;
            if (!_viewers.TryGetValue(e.UserId, out Viewer viewer))
                _viewers[e.UserId] = viewer = new Viewer();
            viewer.Name = Nicknames.Clean(e.Nickname, e.UserId);
            viewer.LastSeen = _clock;

            switch (e.Kind)
            {
                case LiveEventKind.Chat:
                    if (Sides.TryParse(e.Comment, out Team side)) Join(e.UserId, viewer, side);
                    break;
                case LiveEventKind.Like:
                    if (!viewer.HasTeam) break;
                    int likes = Math.Max(1, e.LikeCount);
                    Battle.Repair(viewer.Team, likes * _rules.healthPerLike);
                    if (!InIntermission) Liked?.Invoke(viewer.Name, viewer.Team, likes);
                    break;
                case LiveEventKind.Gift:
                    Gift(e.UserId, viewer, Math.Max(1, e.Coins), Math.Min(MaxRepeat, Math.Max(1, e.RepeatCount)), Nicknames.Clean(e.GiftName, "hediye"));
                    break;
            }
        }

        public void Step(float dt)
        {
            _clock += dt;
            CountActiveViewers(dt);
            if (InIntermission)
            {
                IntermissionLeft -= dt;
                if (IntermissionLeft <= 0f) NextRound();
                return;
            }

            SpawnGuards(dt);
            SpawnOrders(Team.Blue);
            SpawnOrders(Team.Red);
            Battle.Step(dt);
            AnnounceLastStand(Team.Blue);
            AnnounceLastStand(Team.Red);
            if (Battle.Result != RoundResult.None) EndRound();
        }

        /// <summary>
        /// New sides: everyone has to pick again and the wins start from zero. Call it between rounds.
        /// Paid units that still wait keep their castle, because their viewers paid for them.
        /// </summary>
        public void ChangeSides(Sides sides)
        {
            Sides = sides ?? throw new ArgumentNullException(nameof(sides));
            foreach (Viewer v in _viewers.Values)
            {
                v.HasTeam = false;
                v.FreeSoldierRound = -1;
            }
            _wins[0] = _wins[1] = 0;
            DropFreeSoldiers();
            _activeTimer = 0f;
        }

        /// <summary>Drops the current round without a winner.</summary>
        public void RestartRound()
        {
            DropFreeSoldiers(); // they are given again
            NextRound();
        }

        private void Join(string userId, Viewer viewer, Team side)
        {
            bool changed = !viewer.HasTeam || viewer.Team != side;
            viewer.HasTeam = true;
            viewer.Team = side;
            if (_contributors.TryGetValue(userId, out Contributor c)) c.Team = side;
            if (changed) Announced?.Invoke(viewer.Name + ": " + Sides[side].UpperName + " tarafında", side);
            if (viewer.FreeSoldierRound == CurrentRound) return;
            viewer.FreeSoldierRound = CurrentRound;
            Enqueue(side, new Order { Kind = UnitKind.Soldier, UserId = userId, Owner = viewer.Name, Count = 1 });
        }

        private void Gift(string userId, Viewer viewer, int coins, int count, string giftName)
        {
            if (!viewer.HasTeam)
            {
                viewer.HasTeam = true;
                viewer.Team = WeakerSide();
            }
            UnitKind kind = _rules.KindForCoins(coins);
            Enqueue(viewer.Team, new Order { Kind = kind, UserId = userId, Owner = viewer.Name, Count = count, Paid = true });

            if (InIntermission && !_rankingIsForNextRound) ClearRanking();
            if (!_contributors.TryGetValue(userId, out Contributor c))
            {
                _contributors[userId] = c = new Contributor { UserId = userId, Place = _ranking.Count };
                _ranking.Add(c);
            }
            c.Name = viewer.Name;
            c.Team = viewer.Team;
            c.Coins += (long)coins * count;
            MoveUp(c);
            Announced?.Invoke($"{viewer.Name}: {giftName} x{count}, {Sides[viewer.Team].UnitName(kind)}", viewer.Team);
        }

        // Only this contributor gained coins, so the rest of the list is still in order.
        private void MoveUp(Contributor c)
        {
            while (c.Place > 0 && _ranking[c.Place - 1].Coins < c.Coins)
            {
                Contributor passed = _ranking[c.Place - 1];
                _ranking[c.Place] = passed;
                passed.Place = c.Place--;
            }
            _ranking[c.Place] = c;
        }

        // Counts units still waiting to come out, otherwise gifts sent together would all land on one side.
        // In the break only those matter: the field is about to be cleared.
        private Team WeakerSide()
        {
            float blue = WaitingHealth(Team.Blue), red = WaitingHealth(Team.Red);
            if (!InIntermission)
            {
                blue += Battle.Strength(Team.Blue);
                red += Battle.Strength(Team.Red);
            }
            if (blue == red) return _random.Next(2) == 0 ? Team.Blue : Team.Red;
            return blue < red ? Team.Blue : Team.Red;
        }

        private float WaitingHealth(Team team)
        {
            float sum = 0f;
            for (int kind = 0; kind < _waiting.GetLength(1); kind++)
                if (_waiting[(int)team, kind] > 0) sum += _waiting[(int)team, kind] * _rules.Stats((UnitKind)kind).health;
            return sum;
        }

        private bool _rankingIsForNextRound;

        private void ClearRanking()
        {
            _contributors.Clear();
            _ranking.Clear();
            _rankingIsForNextRound = InIntermission;
        }

        private void Enqueue(Team team, Order order)
        {
            _waiting[(int)team, (int)order.Kind] += order.Count;
            LinkedListNode<Order> node = _orders[(int)team].AddLast(order);
            if (_merging[(int)team] != null) Gather(team, node);
        }

        // A long line means minutes of waiting, so it moves faster while a viewer's units share one place on the stage.
        private void UpdateMerging(Team team)
        {
            bool isLong = _rules.mergeAboveWaiting > 0 && Waiting(team) > _rules.mergeAboveWaiting;
            if (!isLong)
            {
                _merging[(int)team] = null;
                return;
            }
            if (_merging[(int)team] != null || Battle.HasRoom(team)) return;
            _merging[(int)team] = new Dictionary<(string, UnitKind), LinkedListNode<Order>>();
            for (LinkedListNode<Order> n = _orders[(int)team].First; n != null;)
            {
                LinkedListNode<Order> next = n.Next;
                Gather(team, n);
                n = next;
            }
        }

        // Adds an order to the viewer's earlier one, which keeps its better place in the line.
        private void Gather(Team team, LinkedListNode<Order> node)
        {
            Order order = node.Value;
            if (!order.Paid) return;
            var key = (order.UserId, order.Kind);
            if (!_merging[(int)team].TryGetValue(key, out LinkedListNode<Order> first))
            {
                _merging[(int)team][key] = node;
                return;
            }
            order.Count += first.Value.Count;
            first.Value = order;
            _orders[(int)team].Remove(node);
        }

        // One unit per order in turn, so a x500 gift does not hold back everyone who comes after it.
        private void SpawnOrders(Team team)
        {
            UpdateMerging(team);
            LinkedList<Order> orders = _orders[(int)team];
            for (int i = 0; i < _rules.maxSpawnsPerTick && orders.Count > 0 && Battle.HasRoom(team); i++)
            {
                LinkedListNode<Order> node = orders.First;
                orders.RemoveFirst();
                Order order = node.Value;
                int size = IsMerging(team) ? Math.Max(1, Math.Min(order.Count, _rules.mergeLimit)) : 1;
                Battle.Spawn(order.Kind, team, order.Owner, size, order.UserId);
                _waiting[(int)team, (int)order.Kind] -= size;
                order.Count -= size;
                if (order.Count <= 0)
                {
                    if (order.Paid) _merging[(int)team]?.Remove((order.UserId, order.Kind));
                    continue;
                }
                node.Value = order;
                orders.AddLast(node);
            }
        }

        // Both sides always get the same number of guards at the same moment.
        private void SpawnGuards(float dt)
        {
            _guardTimer -= dt;
            if (_guardTimer > 0f) return;
            _guardTimer += _rules.guardWaveSeconds;
            float share = 1f - (float)ActiveViewers / Math.Max(1, _rules.guardsGoneAtViewers);
            int wave = share <= 0f ? 0 : (int)Math.Ceiling(_rules.guardsPerWave * share);
            foreach (Team t in new[] { Team.Blue, Team.Red })
            {
                wave = Math.Min(wave, _rules.maxGuardsPerTeam - Battle.GuardCount(t));
                wave = Math.Min(wave, _rules.maxUnitsPerTeam - Battle.UnitCount(t));
            }
            for (int i = 0; i < wave; i++)
            {
                Battle.Spawn(UnitKind.Guard, Team.Blue, null);
                Battle.Spawn(UnitKind.Guard, Team.Red, null);
            }
        }

        private void CountActiveViewers(float dt)
        {
            _activeTimer -= dt;
            if (_activeTimer > 0f) return;
            _activeTimer = 1f;
            _active[0] = _active[1] = 0;
            foreach (Viewer v in _viewers.Values)
                if (v.HasTeam && _clock - v.LastSeen <= _rules.viewerActiveSeconds) _active[(int)v.Team]++;
            Battle.SetBoost(Team.Blue, UnderdogBoost(_active[0], _active[1]));
            Battle.SetBoost(Team.Red, UnderdogBoost(_active[1], _active[0]));
        }

        // Once per round: likes can lift a castle back over the line many times.
        private void AnnounceLastStand(Team team)
        {
            if (_lastStandAnnounced[(int)team] || !Battle.InLastStand(team)) return;
            _lastStandAnnounced[(int)team] = true;
            Announced?.Invoke(Sides[team].UpperName + " kalesi son savunmada!", team);
        }

        private float UnderdogBoost(int own, int other)
        {
            // An empty side has nobody to help, and a lone viewer must not face stronger enemies for being first.
            if (own == 0 || own >= other || _rules.underdogPower <= 0f) return 1f;
            double ratio = (other + _rules.underdogSmoothing) / (own + _rules.underdogSmoothing);
            return (float)Math.Min(_rules.underdogMaxBoost, Math.Pow(ratio, _rules.underdogPower));
        }

        private void EndRound()
        {
            if (Battle.Result == RoundResult.BlueWins) _wins[(int)Team.Blue]++;
            if (Battle.Result == RoundResult.RedWins) _wins[(int)Team.Red]++;
            IntermissionLeft = _rules.intermissionSeconds;
            DropFreeSoldiers();
            RoundEnded?.Invoke(Battle.Result);
        }

        // Gifts that found no room yet were paid for, so they fight in the next round. Free soldiers are given again anyway.
        private void DropFreeSoldiers()
        {
            for (int team = 0; team < _orders.Length; team++)
            {
                LinkedList<Order> orders = _orders[team];
                for (LinkedListNode<Order> n = orders.First; n != null;)
                {
                    LinkedListNode<Order> next = n.Next;
                    if (!n.Value.Paid)
                    {
                        _waiting[team, (int)n.Value.Kind] -= n.Value.Count;
                        orders.Remove(n);
                    }
                    n = next;
                }
            }
        }

        private void NextRound()
        {
            if (!_rankingIsForNextRound) ClearRanking();
            _rankingIsForNextRound = false;
            Round++;
            _guardTimer = 0f;
            _lastStandAnnounced[0] = _lastStandAnnounced[1] = false;
            Battle.Reset();
        }
    }
}
