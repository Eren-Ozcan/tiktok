using System;
using System.Collections.Generic;

namespace MaviKirmizi
{
    public sealed class Unit
    {
        public int Id;
        public Team Team;
        public UnitKind Kind;
        public UnitStats Stats;
        /// <summary>Null for guards.</summary>
        public string Owner;
        /// <summary>Tells viewers with the same nickname apart. Null for guards.</summary>
        public string OwnerId;
        /// <summary>How many sent units came out as this one; their health and damage are added up.</summary>
        public int Size;
        public float X, Y;
        public float Health, MaxHealth, Damage;
        public float Cooldown;
        /// <summary>1 right after a hit, falls to 0; drives the lunge.</summary>
        public float Lunge;
        /// <summary>Seconds since it came out.</summary>
        public float Age;
    }

    public struct Shot
    {
        public Team Team;
        public bool FromCastle;
        public float FromX, FromY, ToX, ToY;
    }

    public enum RoundResult { None, BlueWins, RedWins, Draw }

    /// <summary>
    /// The fight itself: units, castles and the clock. Knows nothing about viewers.
    /// Coordinates are stage pixels, y grows downwards, red castle on top.
    /// </summary>
    public sealed class Battle
    {
        public const float Width = 1080f;
        public const float RedCastleY = 390f;
        public const float BlueCastleY = 1330f;
        private const float CastleHalfDepth = 55f;
        private const float SpawnOffset = 70f;
        private const float SideMargin = 50f;

        private readonly GameRules _rules;
        private readonly Random _random;
        private readonly List<Unit> _units = new List<Unit>(256);
        private readonly Stack<Unit> _pool = new Stack<Unit>();
        private readonly float[] _castle = new float[Teams.Count];
        private readonly int[] _count = new int[Teams.Count];
        private readonly int[] _guards = new int[Teams.Count];
        private readonly float[] _boost = { 1f, 1f };
        private readonly float[] _volleyTimer = new float[Teams.Count];
        private readonly float[] _arrows = new float[Teams.Count];
        private readonly List<Unit> _targets = new List<Unit>();
        private int _nextId;

        public event Action<Unit> Spawned;
        public event Action<Unit> Died;
        public event Action<Shot> ShotFired;
        public event Action Cleared;

        public Battle(GameRules rules, Random random)
        {
            _rules = rules;
            _random = random;
            Reset();
        }

        public IReadOnlyList<Unit> Units => _units;
        public float TimeLeft { get; private set; }
        public RoundResult Result { get; private set; }

        public float CastleHealth(Team team) => _castle[(int)team];
        public int UnitCount(Team team) => _count[(int)team];
        public int GuardCount(Team team) => _guards[(int)team];
        public bool HasRoom(Team team) => _count[(int)team] < _rules.maxUnitsPerTeam;
        public static float CastleY(Team team) => team == Team.Blue ? BlueCastleY : RedCastleY;

        public void Reset()
        {
            foreach (Unit u in _units) _pool.Push(u);
            _units.Clear();
            for (int i = 0; i < Teams.Count; i++)
            {
                _castle[i] = _rules.castleHealth;
                _count[i] = 0;
                _guards[i] = 0;
                _volleyTimer[i] = 0f;
                _arrows[i] = 0f;
            }
            TimeLeft = _rules.roundSeconds;
            Result = RoundResult.None;
            Cleared?.Invoke();
        }

        /// <summary>Health and damage factor for units that come out from now on.</summary>
        public float Boost(Team team) => _boost[(int)team];
        public void SetBoost(Team team, float factor) => _boost[(int)team] = factor;

        public bool InLastStand(Team team) =>
            Result == RoundResult.None && _castle[(int)team] > 0f && _castle[(int)team] < _rules.castleHealth * _rules.lastStandShare;

        /// <summary>Total unit health plus castle health.</summary>
        public float Strength(Team team)
        {
            float sum = _castle[(int)team];
            foreach (Unit u in _units) if (u.Team == team) sum += u.Health;
            return sum;
        }

        public void Repair(Team team, float amount)
        {
            // A castle that fell during this step stays fallen.
            if (Result != RoundResult.None || amount <= 0f || _castle[(int)team] <= 0f) return;
            _castle[(int)team] = Math.Min(_rules.castleHealth, _castle[(int)team] + amount);
        }

        /// <summary>Ends the round at the next step, for the test panel.</summary>
        public void GiveUp(Team team) => _castle[(int)team] = 0f;

        public Unit Spawn(UnitKind kind, Team team, string owner, int size = 1, string ownerId = null)
        {
            Unit u = _pool.Count > 0 ? _pool.Pop() : new Unit();
            u.Id = _nextId++;
            u.Team = team;
            u.Kind = kind;
            u.Stats = _rules.Stats(kind);
            u.Owner = owner;
            u.OwnerId = ownerId ?? owner;
            u.Size = size;
            u.X = 120f + (float)_random.NextDouble() * (Width - 240f);
            u.Y = CastleY(team) + Forward(team) * SpawnOffset;
            float boost = kind == UnitKind.Guard ? 1f : _boost[(int)team]; // guards stay equal on both sides
            u.Health = u.MaxHealth = u.Stats.health * boost * size;
            u.Damage = u.Stats.damage * boost * size;
            u.Cooldown = (float)_random.NextDouble() * 0.4f;
            u.Lunge = 0f;
            u.Age = 0f;
            _units.Add(u);
            _count[(int)team]++;
            if (kind == UnitKind.Guard) _guards[(int)team]++;
            Spawned?.Invoke(u);
            return u;
        }

        public void Step(float dt)
        {
            if (Result != RoundResult.None) return;
            TimeLeft = Math.Max(0f, TimeLeft - dt);
            foreach (Unit u in _units) Act(u, dt);
            Defend(Team.Blue, dt);
            Defend(Team.Red, dt);
            Separate();
            RemoveDead();
            Judge();
        }

        /// <summary>+1 is down the screen: blue marches up, red marches down.</summary>
        public static float Forward(Team team) => team == Team.Blue ? -1f : 1f;

        // Units that die during this step still act in it, so list order gives no side an advantage.
        private void Act(Unit u, float dt)
        {
            u.Age += dt;
            u.Cooldown -= dt;
            u.Lunge = Math.Max(0f, u.Lunge - dt * 5f);

            Unit target = null;
            float gap = float.MaxValue;
            foreach (Unit e in _units)
            {
                if (e.Team == u.Team || e.Health <= 0f) continue;
                float d = Distance(e.X - u.X, e.Y - u.Y) - e.Stats.radius;
                if (d < gap) { gap = d; target = e; }
            }

            Team enemy = Teams.Other(u.Team);
            float castleY = CastleY(enemy);
            float castleGap = Math.Abs(castleY - u.Y) - CastleHalfDepth;

            if (target != null && gap <= u.Stats.range)
            {
                if (u.Cooldown > 0f) return;
                BeginAttack(u, target.X, target.Y);
                target.Health -= u.Damage;
                if (u.Stats.splashRadius > 0f) Splash(u, target);
            }
            else if (castleGap <= u.Stats.range)
            {
                if (u.Cooldown > 0f) return;
                BeginAttack(u, u.X, castleY);
                _castle[(int)enemy] -= u.Damage;
            }
            else
            {
                // Towards the castle, not simply forward: a crowd can push a unit past it.
                float dx = 0f, dy = Math.Sign(castleY - u.Y);
                if (target != null && gap < _rules.aggroRange)
                {
                    float d = Math.Max(1f, Distance(target.X - u.X, target.Y - u.Y));
                    dx = (target.X - u.X) / d;
                    dy = (target.Y - u.Y) / d;
                }
                u.X += dx * u.Stats.speed * dt;
                u.Y += dy * u.Stats.speed * dt;
            }
        }

        // Shoots at the enemies closest to the wall; the lower the castle, the more arrows.
        private void Defend(Team team, float dt)
        {
            if (!InLastStand(team)) return;
            _volleyTimer[(int)team] -= dt;
            if (_volleyTimer[(int)team] > 0f) return;
            _volleyTimer[(int)team] = _rules.lastStandInterval;

            float wall = CastleY(team);
            _targets.Clear();
            foreach (Unit u in _units)
                if (u.Team != team && u.Health > 0f && Math.Abs(u.Y - wall) <= _rules.lastStandRange) _targets.Add(u);
            _targets.Sort((a, b) =>
            {
                int byWall = Math.Abs(a.Y - wall).CompareTo(Math.Abs(b.Y - wall));
                return byWall != 0 ? byWall : a.Id.CompareTo(b.Id);
            });

            float need = 1f - _castle[(int)team] / (_rules.castleHealth * _rules.lastStandShare);
            float share = _rules.lastStandShareHitMin + (_rules.lastStandShareHitMax - _rules.lastStandShareHitMin) * need;
            _arrows[(int)team] += _targets.Count * share;
            int arrows = (int)_arrows[(int)team];
            _arrows[(int)team] -= arrows; // the fraction waits for the next volley
            for (int i = 0; i < arrows && i < _targets.Count; i++)
            {
                // A merged unit loses the same share as its units would, so merging does not weaken the last stand.
                _targets[i].Health -= _rules.lastStandDamage * _targets[i].Size;
                ShotFired?.Invoke(new Shot { Team = team, FromCastle = true, FromX = Width * (i + 1) / (arrows + 1), FromY = wall, ToX = _targets[i].X, ToY = _targets[i].Y });
            }
        }

        private void BeginAttack(Unit u, float toX, float toY)
        {
            u.Cooldown = u.Stats.attackInterval;
            u.Lunge = 1f;
            if (u.Kind == UnitKind.Archer)
                ShotFired?.Invoke(new Shot { Team = u.Team, FromX = u.X, FromY = u.Y, ToX = toX, ToY = toY });
        }

        private void Splash(Unit u, Unit target)
        {
            float damage = u.Damage * u.Stats.splashDamageFactor;
            foreach (Unit e in _units)
            {
                if (e == target || e.Team == u.Team) continue;
                if (Distance(e.X - target.X, e.Y - target.Y) < u.Stats.splashRadius) e.Health -= damage;
            }
        }

        // Pushes overlapping units apart; the smaller one moves more.
        private void Separate()
        {
            for (int i = 0; i < _units.Count; i++)
            {
                Unit a = _units[i];
                for (int j = i + 1; j < _units.Count; j++)
                {
                    Unit b = _units[j];
                    float ra = a.Stats.radius, rb = b.Stats.radius;
                    float min = (ra + rb) * 0.8f;
                    float dx = b.X - a.X, dy = b.Y - a.Y;
                    if (dx > min || dx < -min || dy > min || dy < -min) continue;
                    float d = Math.Max(1f, Distance(dx, dy));
                    if (d >= min) continue;
                    float push = (min - d) / d * 0.12f;
                    float shareA = rb / (ra + rb);
                    a.X -= dx * push * shareA;
                    a.Y -= dy * push * shareA;
                    b.X += dx * push * (1f - shareA);
                    b.Y += dy * push * (1f - shareA);
                }
                a.X = Math.Max(SideMargin, Math.Min(Width - SideMargin, a.X));
            }
        }

        private void RemoveDead()
        {
            int kept = 0;
            for (int i = 0; i < _units.Count; i++)
            {
                Unit u = _units[i];
                if (u.Health > 0f) { _units[kept++] = u; continue; }
                _count[(int)u.Team]--;
                if (u.Kind == UnitKind.Guard) _guards[(int)u.Team]--;
                Died?.Invoke(u);
                _pool.Push(u);
            }
            _units.RemoveRange(kept, _units.Count - kept);
        }

        private void Judge()
        {
            float blue = _castle[0] = Math.Max(0f, _castle[0]);
            float red = _castle[1] = Math.Max(0f, _castle[1]);
            if (blue > 0f && red > 0f && TimeLeft > 0f) return;
            Result = blue == red ? RoundResult.Draw : blue > red ? RoundResult.BlueWins : RoundResult.RedWins;
        }

        private static float Distance(float dx, float dy) => (float)Math.Sqrt(dx * dx + dy * dy);
    }
}
