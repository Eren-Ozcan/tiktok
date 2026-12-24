using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace MaviKirmizi.Tests
{
    public class SideParserTests
    {
        [TestCase("mavi", Team.Blue)]
        [TestCase("MAVİ", Team.Blue)]
        [TestCase("MAVI!!!", Team.Blue)]
        [TestCase("Mavi\u0307 olsun", Team.Blue)]
        [TestCase("  mavi💙", Team.Blue)]
        [TestCase("blue", Team.Blue)]
        [TestCase("kırmızı", Team.Red)]
        [TestCase("KIRMIZI", Team.Red)]
        [TestCase("KİRMİZİ", Team.Red)]
        [TestCase("kirmizi", Team.Red)]
        [TestCase("Kırmizi en iyisi", Team.Red)]
        [TestCase("❤️ RED", Team.Red)]
        public void ReadsSide(string comment, Team expected)
        {
            Assert.IsTrue(Sides.Classic.TryParse(comment, out Team team));
            Assert.AreEqual(expected, team);
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("mavimsi")]
        [TestCase("redmi telefon")]
        [TestCase("merhaba mavi")]
        [TestCase("!!!")]
        public void IgnoresOtherComments(string comment) => Assert.IsFalse(Sides.Classic.TryParse(comment, out _));
    }

    public class MatchTests
    {
        private const float Tick = 1f / 60f;

        private static GameRules QuietRules() => new GameRules { guardsPerWave = 0, castleHealth = 1500f, underdogPower = 0f, lastStandShare = 0f };

        private static void Run(Match m, float seconds)
        {
            for (int i = 0; i < seconds / Tick; i++) m.Step(Tick);
        }

        private static List<Unit> SpawnLog(Match m)
        {
            var log = new List<Unit>();
            m.Battle.Spawned += u => log.Add(new Unit { Team = u.Team, Kind = u.Kind, Owner = u.Owner });
            return log;
        }

        private static void RunToRoundEnd(Match m)
        {
            for (int i = 0; i < 60 * 300 && !m.InIntermission; i++) m.Step(Tick);
            Assert.IsTrue(m.InIntermission, "round never ended");
        }

        [Test]
        public void EachRoundGivesOneFreeSoldier()
        {
            var m = new Match(QuietRules(), 1);
            var log = SpawnLog(m);
            m.Handle(LiveEvent.Chat("a", "Ayşe", "mavi"));
            m.Handle(LiveEvent.Chat("a", "Ayşe", "mavi"));
            m.Handle(LiveEvent.Chat("a", "Ayşe", "kırmızı"));
            Run(m, 0.5f);
            Assert.AreEqual(1, log.Count);
            Assert.AreEqual("Ayşe", log[0].Owner);

            RunToRoundEnd(m);
            m.Handle(LiveEvent.Chat("a", "Ayşe", "mavi")); // written in the break: counts for the next round
            Run(m, 9f);
            m.Handle(LiveEvent.Chat("a", "Ayşe", "mavi"));
            Run(m, 0.5f);
            Assert.AreEqual(2, log.Count);
        }

        [Test]
        public void StreakOfFiveSpawnsExactlyFive()
        {
            var m = new Match(QuietRules(), 1);
            m.Handle(LiveEvent.Chat("a", "A", "mavi"));
            Run(m, 0.2f);
            var log = SpawnLog(m);
            for (int n = 1; n <= 5; n++) m.Handle(LiveEvent.Gift("a", "A", "Gül", 1, n, true, false));
            m.Handle(LiveEvent.Gift("a", "A", "Gül", 1, 5, true, true));
            Run(m, 0.5f);
            Assert.AreEqual(5, log.Count(u => u.Kind == UnitKind.Soldier && u.Team == Team.Blue));
            Assert.AreEqual(5, log.Count);
            Assert.AreEqual(5, m.Ranking[0].Coins);
        }

        [TestCase(1, UnitKind.Soldier)]
        [TestCase(4, UnitKind.Soldier)]
        [TestCase(5, UnitKind.Archer)]
        [TestCase(20, UnitKind.Knight)]
        [TestCase(99, UnitKind.Knight)]
        [TestCase(100, UnitKind.Giant)]
        [TestCase(30000, UnitKind.Giant)]
        public void CoinsPickTheUnit(int coins, UnitKind kind) => Assert.AreEqual(kind, new GameRules().KindForCoins(coins));

        [Test]
        public void GiftWithoutSideGoesToTheWeakerSide()
        {
            var m = new Match(QuietRules(), 1);
            m.Handle(LiveEvent.Chat("a", "A", "mavi"));
            Run(m, 0.2f);
            m.Handle(LiveEvent.Gift("b", "B", "Gül", 1, 1));
            Assert.IsTrue(m.TryGetTeam("b", out Team team));
            Assert.AreEqual(Team.Red, team);
        }

        [Test]
        public void GiftsSentTogetherWithoutSideAreSpread()
        {
            var m = new Match(QuietRules(), 1);
            m.Handle(LiveEvent.Gift("a", "A", "Dev", 100, 1));
            m.Handle(LiveEvent.Gift("b", "B", "Dev", 100, 1));
            m.TryGetTeam("a", out Team a);
            m.TryGetTeam("b", out Team b);
            Assert.AreNotEqual(a, b);
        }

        [Test]
        public void LikesRepairOwnCastleUpToFull()
        {
            var m = new Match(QuietRules(), 1);
            m.Handle(LiveEvent.Chat("r", "R", "kırmızı"));
            for (int i = 0; i < 60 * 60 && m.Battle.CastleHealth(Team.Blue) >= 1400f; i++) m.Step(Tick);
            float before = m.Battle.CastleHealth(Team.Blue);
            Assert.Less(before, 1400f);
            m.Handle(LiveEvent.Like("nobody", "N", 100));
            Assert.AreEqual(before, m.Battle.CastleHealth(Team.Blue));
            m.Handle(LiveEvent.Chat("b", "B", "mavi"));
            m.Handle(LiveEvent.Like("b", "B", 100));
            Assert.AreEqual(before + 20f, m.Battle.CastleHealth(Team.Blue), 0.01f);
            m.Handle(LiveEvent.Like("b", "B", 1000000));
            Assert.AreEqual(1500f, m.Battle.CastleHealth(Team.Blue));
        }

        [Test]
        public void TeamIsCappedAndTheRestWaits()
        {
            var m = new Match(QuietRules(), 1);
            m.Handle(LiveEvent.Chat("a", "A", "mavi"));
            m.Handle(LiveEvent.Gift("a", "A", "Gül", 1, 500));
            Run(m, 2f);
            Assert.AreEqual(120, m.Battle.UnitCount(Team.Blue));
            Assert.AreEqual(381, m.Waiting(Team.Blue));
        }

        [Test]
        public void BigGiftDoesNotHoldBackOthers()
        {
            var m = new Match(QuietRules(), 1);
            m.Handle(LiveEvent.Chat("a", "A", "mavi"));
            m.Handle(LiveEvent.Chat("b", "B", "mavi"));
            Run(m, 0.2f);
            var log = SpawnLog(m);
            m.Handle(LiveEvent.Gift("a", "A", "Gül", 1, 100));
            m.Handle(LiveEvent.Gift("b", "B", "5 jeton", 5, 1));
            m.Step(Tick);
            Assert.IsTrue(log.Any(u => u.Owner == "B"));
        }

        [Test]
        public void GiftDuringTheBreakFightsInTheNextRound()
        {
            var m = new Match(QuietRules(), 1);
            m.Handle(LiveEvent.Chat("a", "A", "mavi"));
            RunToRoundEnd(m);
            int round = m.Round;
            var log = SpawnLog(m);
            m.Handle(LiveEvent.Gift("a", "A", "100 jeton", 100, 1));
            Run(m, 9f);
            Assert.AreEqual(round + 1, m.Round);
            Assert.AreEqual(1, log.Count(u => u.Kind == UnitKind.Giant));
            Assert.AreEqual(100, m.Ranking.Single().Coins);
        }

        [Test]
        public void GuardsAreEqualAndLeaveWhenViewersCome()
        {
            var m = new Match(new GameRules(), 1);
            var log = SpawnLog(m);
            Run(m, 20f);
            Assert.Greater(log.Count, 0);
            Assert.AreEqual(log.Count(u => u.Team == Team.Blue), log.Count(u => u.Team == Team.Red));
            Assert.IsTrue(log.All(u => u.Kind == UnitKind.Guard && u.Owner == null));

            for (int i = 0; i < 12; i++) m.Handle(LiveEvent.Chat("v" + i, "V" + i, i % 2 == 0 ? "mavi" : "kırmızı"));
            Run(m, 1.1f);
            log.Clear();
            Run(m, 15f);
            Assert.AreEqual(0, log.Count(u => u.Kind == UnitKind.Guard));
        }

        [Test]
        public void SmallerSideComesOutStronger()
        {
            var rules = new GameRules();
            var m = new Match(rules, 1);
            for (int i = 0; i < 6; i++) m.Handle(LiveEvent.Chat("b" + i, "B", "mavi"));
            Run(m, 1.1f);
            Assert.AreEqual(1f, m.Battle.Boost(Team.Red), "an empty side gets no boost");
            m.Handle(LiveEvent.Chat("r", "R", "kırmızı"));
            Run(m, 1.1f);
            Assert.AreEqual(1f, m.Battle.Boost(Team.Blue));
            Assert.That(m.Battle.Boost(Team.Red), Is.GreaterThan(1.2f).And.LessThanOrEqualTo(rules.underdogMaxBoost));
            Unit boosted = m.Battle.Spawn(UnitKind.Soldier, Team.Red, "R"), guard = m.Battle.Spawn(UnitKind.Guard, Team.Red, null);
            Assert.AreEqual(rules.soldier.health * m.Battle.Boost(Team.Red), boosted.Health, 0.01f);
            Assert.AreEqual(rules.guard.health, guard.Health, 0.01f);
        }

        [Test]
        public void LastStandShootsBackAndIsAnnouncedOnce()
        {
            var rules = new GameRules { guardsPerWave = 0, castleHealth = 1000f };
            var m = new Match(rules, 1);
            int castleShots = 0, announced = 0;
            m.Battle.ShotFired += s => { if (s.FromCastle) { castleShots++; Assert.AreEqual(Team.Blue, s.Team); Assert.IsTrue(m.Battle.CastleHealth(Team.Blue) < 500f); } };
            m.Announced += (text, _) => { if (text.Contains("son savunma")) announced++; };
            m.Handle(LiveEvent.Chat("r", "R", "kırmızı"));
            m.Handle(LiveEvent.Gift("r", "R", "Gül", 1, 10));
            RunToRoundEnd(m);
            Assert.Greater(castleShots, 0);
            Assert.AreEqual(1, announced);
        }

        [TestCase(Team.Red, 1440f)]
        [TestCase(Team.Blue, 280f)]
        public void AUnitPushedPastTheCastleComesBack(Team team, float y)
        {
            var m = new Match(new GameRules { guardsPerWave = 0 }, 1);
            Unit knight = m.Battle.Spawn(UnitKind.Knight, team, "K");
            knight.Y = y;
            Run(m, 5f);
            Assert.Less(m.Battle.CastleHealth(Teams.Other(team)), new GameRules().castleHealth);
            Assert.Less(System.Math.Abs(knight.Y - Battle.CastleY(Teams.Other(team))), 120f);
        }

        [Test]
        public void AFallenCastleIsNotRepaired()
        {
            var m = new Match(new GameRules(), 1);
            m.Handle(LiveEvent.Chat("b", "B", "mavi"));
            m.Battle.GiveUp(Team.Blue);
            m.Handle(LiveEvent.Like("b", "B", 100));
            m.Step(Tick);
            Assert.AreEqual(RoundResult.RedWins, m.Battle.Result);
        }

        [Test]
        public void OneBrokenGiftDoesNotBreakTheLine()
        {
            var m = new Match(new GameRules(), 1);
            m.Handle(LiveEvent.Chat("a", "A", "mavi"));
            m.Handle(LiveEvent.Chat("b", "B", "mavi"));
            m.Handle(LiveEvent.Gift("a", "A", "Gül", 1, int.MaxValue));
            m.Handle(LiveEvent.Gift("b", "B", "Gül", 1, 500));
            Run(m, 5f);
            Assert.That(m.Waiting(Team.Blue), Is.InRange(1000, 20000));
            Assert.IsTrue(m.Battle.Units.Any(u => u.OwnerId == "b"));
        }

        [Test]
        public void ARestartGivesOnlyOneFreeSoldier()
        {
            var m = new Match(new GameRules { guardsPerWave = 0, maxUnitsPerTeam = 1 }, 1);
            m.Handle(LiveEvent.Chat("a", "A", "mavi"));
            Run(m, 0.5f);
            m.Handle(LiveEvent.Chat("b", "B", "mavi"));
            m.RestartRound();
            m.Handle(LiveEvent.Chat("b", "B", "mavi"));
            Run(m, 0.5f);
            Assert.AreEqual(1, m.Battle.UnitCount(Team.Blue) + m.Waiting(Team.Blue));
        }

        [TestCase("Ayşe", "Ayşe")]
        [TestCase("  çok \n boşluk ", "çok boşluk")]
        [TestCase("\u200b\u3164\u2800\0", "user7")]
        [TestCase("Ali\u2028Veli\u202e", "Ali Veli")]
        [TestCase("👨\u200d👩 민준", "👨\u200d👩 민준")]
        [TestCase(null, "user7")]
        public void NicknamesAlwaysShowSomethingOnOneLine(string nickname, string shown)
        {
            var m = new Match(new GameRules { guardsPerWave = 0 }, 1);
            m.Handle(LiveEvent.Chat("user7", nickname, "mavi"));
            Run(m, 0.1f);
            Assert.AreEqual(shown, m.Battle.Units[0].Owner);
        }

        [Test]
        public void TheRankingFollowsAChangeOfSides()
        {
            var m = new Match(new GameRules(), 1);
            m.Handle(LiveEvent.Chat("a", "A", "mavi"));
            m.Handle(LiveEvent.Gift("a", "A", "Gül", 1, 5));
            m.Handle(LiveEvent.Chat("a", "A", "kırmızı"));
            Assert.AreEqual(Team.Red, m.Ranking[0].Team);
        }

        [Test]
        public void LikesNameTheirViewer()
        {
            var m = new Match(new GameRules(), 1);
            string heard = "";
            m.Liked += (name, team, likes) => heard += $"{name} {team} {likes};";
            m.Handle(LiveEvent.Like("a", "Ayşe", 5)); // no side yet
            m.Handle(LiveEvent.Chat("a", "Ayşe", "mavi"));
            m.Handle(LiveEvent.Like("a", "Ayşe", 15));
            Assert.AreEqual("Ayşe Blue 15;", heard);
        }

        [Test]
        public void TheNameOnTheCastleWorksInTheChat()
        {
            var sides = new Sides(new Side("Sarı-Lacivert", new[] { "lacivert" }, new[] { "1", "2", "3", "4" }), new Side("Sarı-Kırmızı", new[] { "kırmızı" }, new[] { "1", "2", "3", "4" }));
            Assert.IsTrue(sides.TryParse("SARI KIRMIZI!", out Team team) && team == Team.Red);
            Assert.IsTrue(sides.TryParse("sarı-lacivert", out team) && team == Team.Blue);
            Assert.IsFalse(sides.TryParse("sarı", out _));
        }

        [Test]
        public void EmptyStreamStillFinishesItsRound()
        {
            var m = new Match(new GameRules(), 3);
            RunToRoundEnd(m);
        }

        [Test]
        public void TwentyRoundsWithFakeViewersKeepTheRules()
        {
            var rules = new GameRules();
            var results = new Dictionary<RoundResult, int>();
            float total = 0f;
            for (int seed = 0; seed < 2; seed++)
            {
                var m = new Match(rules, seed);
                var fake = new FakeLiveEventSource(seed + 100) { AudienceOn = true };
                var events = new List<LiveEvent>();
                int ended = 0;
                m.RoundEnded += r =>
                {
                    ended++;
                    total += rules.roundSeconds - m.Battle.TimeLeft;
                    results.TryGetValue(r, out int n);
                    results[r] = n + 1;
                    fake.ForgetSides();
                };
                for (int i = 0; i < 60 * 3000 && ended < 10; i++)
                {
                    events.Clear();
                    fake.Poll(Tick, events);
                    foreach (LiveEvent e in events) m.Handle(e);
                    m.Step(Tick);
                    if (i % 30 == 0) CheckInvariants(m, rules);
                }
                Assert.AreEqual(10, ended);
            }
            TestContext.WriteLine($"average round {total / 20f:0.0} s; " + string.Join(", ", results.Select(p => p.Key + " " + p.Value)));
        }

        private static void CheckInvariants(Match m, GameRules rules)
        {
            foreach (Team t in new[] { Team.Blue, Team.Red })
            {
                Assert.AreEqual(m.Battle.Units.Count(u => u.Team == t), m.Battle.UnitCount(t));
                Assert.LessOrEqual(m.Battle.UnitCount(t), rules.maxUnitsPerTeam);
                Assert.That(m.Battle.CastleHealth(t), Is.InRange(0f, rules.castleHealth));
            }
            foreach (Unit u in m.Battle.Units)
            {
                Assert.That(u.X, Is.InRange(0f, 1080f));
                Assert.That(u.Y, Is.InRange(200f, 1500f));
                Assert.Greater(u.Health, 0f);
            }
        }
    }
}
