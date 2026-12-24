using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace MaviKirmizi.Tests
{
    public class TournamentTests
    {
        private static Cup Named(string file) => AssetDatabase.LoadAssetAtPath<Cup>("Assets/Settings/Cups/" + file + ".asset");
        private string _folder;

        [SetUp]
        public void UseOwnFolder() => CupStore.Folder = _folder = Path.Combine(Path.GetTempPath(), "mks-" + Guid.NewGuid());

        [TearDown]
        public void RemoveOwnFolder()
        {
            CupStore.Folder = null;
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        [Test]
        public void EverySizeEndsWithOneUnbeatenChampion([Values(2, 3, 5, 6, 8, 17, 64, 81)] int contestants)
        {
            var random = new Random(contestants);
            for (int run = 0; run < 20; run++)
            {
                var t = new Tournament(contestants, random);
                var beaten = new HashSet<int>();
                int matches = 0;
                while (!t.IsOver)
                {
                    Pairing p = t.Current;
                    Assert.IsFalse(beaten.Contains(p.Bottom) || beaten.Contains(p.Top) || p.Bottom == p.Top);
                    bool known = t.TryGetNext(out Pairing next);
                    int winner = random.Next(2) == 0 ? p.Bottom : p.Top;
                    beaten.Add(winner == p.Bottom ? p.Top : p.Bottom);
                    t.Report(winner);
                    matches++;
                    if (known) Assert.AreEqual((next.Bottom, next.Top), (t.Current.Bottom, t.Current.Top), "the announced match did not follow");
                }
                Assert.AreEqual(contestants - 1, matches);
                Assert.IsFalse(beaten.Contains(t.Champion));
            }
        }

        [Test]
        public void EightyOneCitiesPlaySeventeenMatchesBeforeTheLast64()
        {
            var t = new Tournament(81, new Random(1));
            Assert.AreEqual("Ön eleme", t.StageName);
            Assert.AreEqual(17, t.MatchesInStage);
            for (int i = 0; i < 17; i++) t.Report(t.Current.Top);
            Assert.AreEqual("Son 64", t.StageName);
            Assert.AreEqual(32, t.MatchesInStage);
            Assert.AreEqual(1, t.MatchInStage);
        }

        [Test]
        public void OnlyAPlayerOfTheMatchCanWin()
        {
            var t = new Tournament(8, new Random(1));
            int other = Enumerable.Range(0, 8).First(i => i != t.Current.Bottom && i != t.Current.Top);
            Assert.Throws<ArgumentException>(() => t.Report(other));
        }

        [Test]
        public void ContinuesFromDiskAtTheSameMatch()
        {
            Cup cup = Named("Cities");
            var t = new Tournament(81, new Random(5));
            for (int i = 0; i < 40; i++) t.Report(t.Current.Bottom);
            CupStore.Save(cup, t);
            CupStore.Save(cup, t); // replaces the first file
            Tournament loaded = CupStore.Load(cup);
            Assert.AreEqual((t.Current.Bottom, t.Current.Top), (loaded.Current.Bottom, loaded.Current.Top));
            Assert.AreEqual(t.MatchInStage, loaded.MatchInStage);
            Assert.AreEqual(t.StageName, loaded.StageName);
        }

        [TestCase("")]
        [TestCase("{ not json")]
        [TestCase("{\"contestants\":[\"Adana\"],\"state\":{\"draw\":[0,1],\"winners\":[0]}}")]
        public void ADamagedFileIsSetAside(string content)
        {
            Cup cup = Named("States");
            Assert.IsNull(CupStore.Load(cup));
            Directory.CreateDirectory(_folder);
            File.WriteAllText(CupStore.PathOf(cup), content);
            Assert.IsNull(CupStore.Load(cup));
            Assert.AreEqual(content, File.ReadAllText(CupStore.PathOf(cup) + ".bad"));
        }

        [Test]
        public void AStateThatDoesNotFitIsRefused()
        {
            Assert.Throws<ArgumentException>(() => new Tournament(3, new TournamentState { draw = new[] { 0, 1, -1, -1 } }));
            Assert.Throws<ArgumentException>(() => new Tournament(3, new TournamentState { draw = new[] { 0, 0, 1, -1 } }));
            Assert.Throws<ArgumentException>(() => new Tournament(3, new TournamentState { draw = new[] { 0, 1, 2, -1 }, winners = new List<int> { 2 } }));
        }

        [Test]
        public void ADamagedFileContinuesFromTheVersionBefore()
        {
            Cup cup = Named("States");
            var t = new Tournament(8, new Random(3));
            CupStore.Save(cup, t);
            for (int i = 0; i < 4; i++)
            {
                t.Report(t.Current.Top);
                CupStore.Save(cup, t);
            }
            File.WriteAllText(CupStore.PathOf(cup), "\0\0\0");
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            Tournament loaded = CupStore.Load(cup);
            Assert.AreEqual(3, loaded.State.winners.Count);
            // Going on must not push the damaged file onto the good one.
            loaded.Report(loaded.Current.Top);
            CupStore.Save(cup, loaded);
            Assert.AreEqual(4, CupStore.Load(cup).State.winners.Count);
            File.WriteAllText(CupStore.PathOf(cup), "");
            Assert.AreEqual(3, CupStore.Load(cup).State.winners.Count);
        }

        [TestCase("States", 8)]
        [TestCase("Cities", 81)]
        public void CupsAreComplete(string file, int count)
        {
            Cup cup = Named(file);
            Assert.AreEqual(count, cup.contestants.Length);
            Assert.AreEqual(count, cup.contestants.Select(c => c.name).Distinct().Count());
            Assert.AreEqual(8, cup.looks.Length);
            Assert.IsNotNull(cup.background);
            foreach (Cup.Look look in cup.looks)
                foreach (Theme.SideLook side in new[] { look.bottom, look.top })
                {
                    foreach (UnitKind kind in Enum.GetValues(typeof(UnitKind))) Assert.IsNotNull(side.Picture(kind));
                    Assert.IsNotNull(side.castle);
                }
            // Any two may meet, so every word must lead to its own side only.
            foreach (Cup.Contestant a in cup.contestants)
                foreach (Cup.Contestant b in cup.contestants)
                {
                    if (a == b) continue;
                    var units = new[] { "1", "2", "3", "4" };
                    var sides = new Sides(new Side(a.name, a.words, units), new Side(b.name, b.words, units));
                    foreach (string word in a.words)
                        Assert.IsTrue(sides.TryParse(word.ToUpperInvariant() + "!", out Team team) && team == Team.Blue, word + " against " + b.name);
                }
        }

        [Test]
        public void CitiesThatMeetNeverLookAlike()
        {
            for (int a = 0; a < 8; a++)
                for (int b = 0; b < 8; b++)
                {
                    int d = Math.Abs(a - Cup.Apart(a, b, 8));
                    Assert.GreaterOrEqual(Math.Min(d, 8 - d), 2);
                }
        }
    }
}
