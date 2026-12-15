using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;

namespace MaviKirmizi.Tests
{
    /// <summary>
    /// The targets of docs/VISION.md, played with the numbers of the real config asset.
    /// Seeds are fixed, so a failure means the balance moved. Tune with Tools/BalanceSim.
    /// </summary>
    public class BalanceTests
    {
        private const float Tick = 1f / 60f;

        private struct Outcome
        {
            public float LargerWins, BlueWins, AverageSeconds;
            public int Rounds;
        }

        [Test]
        public void LargerSideWinsAtMost65PercentAndRoundsLast2To3Minutes()
        {
            Outcome o = Play(23, 17, 240);
            TestContext.WriteLine($"average 23-17: larger side {o.LargerWins:P1}, {o.AverageSeconds:0} s, {o.Rounds} decided rounds");
            Assert.LessOrEqual(o.LargerWins, 0.65f);
            Assert.That(o.AverageSeconds, Is.InRange(120f, 180f));
        }

        [Test]
        public void EvenSidesStayFair()
        {
            Outcome o = Play(20, 20, 240);
            TestContext.WriteLine($"average 20-20: first side {o.LargerWins:P1}, blue {o.BlueWins:P1}, {o.AverageSeconds:0} s, {o.Rounds} decided rounds");
            Assert.That(o.LargerWins, Is.InRange(0.4f, 0.6f));
            Assert.That(o.BlueWins, Is.InRange(0.4f, 0.6f), "one end of the stage has an advantage");
            Assert.That(o.AverageSeconds, Is.InRange(120f, 180f));
        }

        private static Outcome Play(int large, int small, int rounds)
        {
            GameRules rules = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Settings/GameConfig.asset").rules;
            const int perMatch = 10;
            var results = new List<(bool decided, bool largeWon, bool blueWon, float seconds)>[rounds / perMatch];
            Parallel.For(0, results.Length, new ParallelOptions { MaxDegreeOfParallelism = 8 }, i =>
            {
                Team largeTeam = i % 2 == 0 ? Team.Blue : Team.Red;
                var log = results[i] = new List<(bool, bool, bool, float)>();
                var match = new Match(rules, 100 + i);
                var fake = new FakeLiveEventSource(900 + i, large + small, 0.45f, largeTeam == Team.Blue ? large : small) { AudienceOn = true };
                match.RoundEnded += r =>
                {
                    log.Add((r != RoundResult.Draw, r == (largeTeam == Team.Blue ? RoundResult.BlueWins : RoundResult.RedWins), r == RoundResult.BlueWins, rules.roundSeconds - match.Battle.TimeLeft));
                    fake.ForgetSides();
                };
                var events = new List<LiveEvent>();
                while (log.Count < perMatch)
                {
                    events.Clear();
                    fake.Poll(Tick, events);
                    foreach (LiveEvent e in events) match.Handle(e);
                    match.Step(Tick);
                }
            });
            var all = results.SelectMany(r => r).ToList();
            int decided = all.Count(r => r.decided);
            return new Outcome { Rounds = decided, LargerWins = all.Count(r => r.largeWon) / (float)decided, BlueWins = all.Count(r => r.blueWon) / (float)decided, AverageSeconds = all.Average(r => r.seconds) };
        }
    }
}
