using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace MaviKirmizi.Tests
{
    public class ThemeTests
    {
        private static GameConfig Config => AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Settings/GameConfig.asset");
        private static Theme Named(string title) => Config.themes.Single(t => t.title == title);
        private static GameRules QuietRules() => new GameRules { guardsPerWave = 0 };

        [TestCase("SELCUKLU", Team.Blue)]
        [TestCase("selçuklu", Team.Blue)]
        [TestCase("Selçuklu!!", Team.Blue)]
        [TestCase("SELÇUKLU en büyük", Team.Blue)]
        [TestCase("Selc\u0327uklu", Team.Blue)]
        [TestCase("osmanlı", Team.Red)]
        [TestCase("OSMANLI", Team.Red)]
        [TestCase("osmanli", Team.Red)]
        [TestCase("OSMANLİ 🔥", Team.Red)]
        public void HistoryWordsIgnoreCaseAndTurkishLetters(string comment, Team expected)
        {
            Assert.IsTrue(Named("Osmanlı - Selçuklu").ToSides().TryParse(comment, out Team team));
            Assert.AreEqual(expected, team);
        }

        [TestCase("mavi")]
        [TestCase("osmanlılar")]
        [TestCase("selam osmanlı")]
        [TestCase("\ud83d")]
        public void HistoryIgnoresOtherComments(string comment) => Assert.IsFalse(Named("Osmanlı - Selçuklu").ToSides().TryParse(comment, out _));

        [TestCase("Sarı-Lacivert - Sarı-Kırmızı", "LACIVERT", Team.Blue)]
        [TestCase("Sarı-Lacivert - Sarı-Kırmızı", "LACİVERT", Team.Blue)]
        [TestCase("Sarı-Lacivert - Sarı-Kırmızı", "KIRMIZI", Team.Red)]
        [TestCase("Sarı-Lacivert - Sarı-Kırmızı", "kirmizi", Team.Red)]
        [TestCase("Ünlüler - Gönüllüler", "UNLULER", Team.Blue)]
        [TestCase("Ünlüler - Gönüllüler", "ünlüler!", Team.Blue)]
        [TestCase("Ünlüler - Gönüllüler", "gonulluler", Team.Red)]
        [TestCase("Ünlüler - Gönüllüler", "GÖNÜLLÜLER", Team.Red)]
        [TestCase("iPhone'cular - Androidciler", "AYFON", Team.Blue)]
        [TestCase("iPhone'cular - Androidciler", "iPhone", Team.Blue)]
        [TestCase("iPhone'cular - Androidciler", "İPHONE", Team.Blue)]
        [TestCase("iPhone'cular - Androidciler", "iPhone'cular", Team.Blue)]
        [TestCase("iPhone'cular - Androidciler", "ANDROİD", Team.Red)]
        [TestCase("Altın - Dolar", "ALTIN", Team.Blue)]
        [TestCase("Altın - Dolar", "altin", Team.Blue)]
        [TestCase("Altın - Dolar", "dolar", Team.Red)]
        public void WordsOfTheOtherThemesIgnoreCaseAndTurkishLetters(string title, string comment, Team expected)
        {
            Assert.IsTrue(Named(title).ToSides().TryParse(comment, out Team team));
            Assert.AreEqual(expected, team);
        }

        [Test]
        public void GoldAndDollarSayThatThisIsNoAdvice() => Assert.AreEqual("Yatırım tavsiyesi değildir", Named("Altın - Dolar").notice);

        [Test]
        public void EveryThemeHasAllPictures()
        {
            foreach (Theme theme in Config.themes)
            {
                Assert.IsTrue(theme.background != null, theme.title + ": background");
                foreach (Team t in new[] { Team.Blue, Team.Red })
                {
                    Theme.SideLook look = theme.Look(t);
                    Assert.IsTrue(look.castle != null, $"{theme.title}, {look.name}: castle");
                    foreach (UnitKind kind in new[] { UnitKind.Soldier, UnitKind.Archer, UnitKind.Knight, UnitKind.Giant, UnitKind.Guard })
                        Assert.IsTrue(look.Picture(kind) != null, $"{theme.title}, {look.name}: {kind}");
                }
            }
        }

        [Test]
        public void WordsWithASpaceWorkAndTheLongerOneWins()
        {
            string[] units = { "a", "b", "c", "d" };
            var sides = new Sides(new Side("Altın", new[] { "altın" }, units), new Side("Altın Orda", new[] { "altın orda" }, units));
            Assert.IsTrue(sides.TryParse("ALTIN  ORDA!", out Team team));
            Assert.AreEqual(Team.Red, team);
            Assert.IsTrue(sides.TryParse("altin", out team));
            Assert.AreEqual(Team.Blue, team);
        }

        [TestCase("iPhone'cular", "IPHONE'CULAR")]
        [TestCase("Androidciler", "ANDROİDCİLER")]
        [TestCase("Kırmızı", "KIRMIZI")]
        public void SideNamesGetTurkishCapitals(string name, string expected) =>
            Assert.AreEqual(expected, new Side(name, new[] { "x" }, new[] { "a", "b", "c", "d" }).UpperName);

        // Counts and order are kept up to date in small steps, so compare them with a full recount.
        [Test]
        public void ALongLineComesOutMergedWithNothingLost()
        {
            var rules = QuietRules();
            rules.maxUnitsPerTeam = 5;
            rules.mergeAboveWaiting = 20;
            rules.mergeLimit = 10;
            var m = new Match(rules, 1);
            m.Handle(LiveEvent.Chat("a", "A", "mavi"));
            m.Handle(LiveEvent.Chat("b", "B", "mavi"));
            m.Step(1f / 60f); // the two free soldiers
            for (int i = 0; i < 30; i++) m.Handle(LiveEvent.Gift("a", "A", "Gül", 1, 1));
            m.Handle(LiveEvent.Gift("b", "B", "Gül", 1, 3));

            var sizes = new Dictionary<string, List<int>> { ["A"] = new List<int>(), ["B"] = new List<int>() };
            m.Battle.Spawned += u =>
            {
                if (u.Owner == null) return;
                sizes[u.Owner].Add(u.Size);
                Assert.AreEqual(rules.soldier.health * u.Size * m.Battle.Boost(u.Team), u.MaxHealth, 0.01f);
                Assert.AreEqual(rules.soldier.damage * u.Size * m.Battle.Boost(u.Team), u.Damage, 0.01f);
            };
            // Nobody fights, so make room by removing the blue units.
            for (int i = 0; i < 60 && m.Waiting(Team.Blue) > 0; i++)
            {
                m.Step(1f / 60f);
                if (!m.Battle.HasRoom(Team.Blue)) foreach (Unit u in m.Battle.Units) u.Health = 0f;
            }
            Assert.AreEqual(0, m.Waiting(Team.Blue));
            Assert.AreEqual(30, sizes["A"].Sum());
            Assert.AreEqual(3, sizes["B"].Sum());
            Assert.AreEqual(10, sizes["A"].Max());
            Assert.IsFalse(m.IsMerging(Team.Blue));
        }

        [Test]
        public void AShortLineNeverMerges()
        {
            var rules = QuietRules();
            rules.maxUnitsPerTeam = 5;
            var m = new Match(rules, 1);
            m.Handle(LiveEvent.Chat("a", "A", "mavi"));
            m.Handle(LiveEvent.Gift("a", "A", "Gül", 1, 100));
            m.Battle.Spawned += u => Assert.AreEqual(1, u.Size);
            for (int i = 0; i < 120; i++) m.Step(1f / 60f);
            Assert.IsFalse(m.IsMerging(Team.Blue));
        }

        [Test]
        public void RankingAndQueueStayRightUnderLoad()
        {
            var m = new Match(new GameRules(), 3);
            var random = new System.Random(3);
            var coins = new Dictionary<string, long>();
            m.RoundEnded += _ => coins.Clear();
            int sent = 0, spawned = 0;
            m.Battle.Spawned += u => { if (u.Owner != null) spawned += u.Size; };
            for (int tick = 0; tick < 60 * 60 && !m.InIntermission; tick++)
            {
                for (int i = 0; i < 5; i++)
                {
                    string id = "v" + random.Next(500);
                    int value = new[] { 1, 5, 20, 100 }[random.Next(4)], count = 1 + random.Next(4);
                    m.Handle(LiveEvent.Gift(id, id, "x", value, count));
                    coins[id] = (coins.TryGetValue(id, out long c) ? c : 0) + value * count;
                    sent += count;
                }
                m.Step(1f / 60f);
                Assert.AreEqual(sent - spawned, m.Waiting(Team.Blue) + m.Waiting(Team.Red));
                if (tick % 60 != 0 || m.InIntermission) continue;
                Assert.AreEqual(coins.Count, m.Ranking.Count);
                for (int i = 0; i < m.Ranking.Count; i++)
                {
                    Assert.AreEqual(coins[m.Ranking[i].Name], m.Ranking[i].Coins);
                    if (i > 0) Assert.GreaterOrEqual(m.Ranking[i - 1].Coins, m.Ranking[i].Coins);
                }
            }
            Assert.Greater(sent, 1000);
        }

        [Test]
        public void EveryThemeIsCompleteAndItsWordsAreClear()
        {
            Assert.IsNotEmpty(Config.themes);
            foreach (Theme theme in Config.themes)
            {
                Sides sides = theme.ToSides();
                foreach (Team t in new[] { Team.Blue, Team.Red })
                {
                    foreach (string word in theme.Look(t).words)
                    {
                        Assert.IsTrue(sides.TryParse(word, out Team read), theme.title + ": " + word);
                        Assert.AreEqual(t, read, theme.title + ": " + word);
                    }
                    foreach (UnitKind kind in new[] { UnitKind.Soldier, UnitKind.Archer, UnitKind.Knight, UnitKind.Giant })
                        Assert.IsNotEmpty(sides[t].UnitName(kind), theme.title);
                }
            }
        }

        [Test]
        public void GiftsUseTheUnitNamesOfTheSide()
        {
            var m = new Match(QuietRules(), 1, Named("Osmanlı - Selçuklu").ToSides());
            var texts = new List<string>();
            m.Announced += (text, _) => texts.Add(text);
            m.Handle(LiveEvent.Chat("o", "Ayşe", "osmanli"));
            m.Handle(LiveEvent.Gift("o", "Ayşe", "Gül", 1, 2));
            m.Handle(LiveEvent.Chat("s", "Efe", "selcuklu"));
            m.Handle(LiveEvent.Gift("s", "Efe", "Aslan", 100, 1));
            CollectionAssert.AreEqual(new[] { "Ayşe: OSMANLI tarafında", "Ayşe: Gül x2, Yeniçeri", "Efe: SELÇUKLU tarafında", "Efe: Aslan x1, Çift Başlı Kartal" }, texts);
        }

        [Test]
        public void NewSidesForgetChoicesAndWinsButKeepPaidUnits()
        {
            var rules = QuietRules();
            rules.maxUnitsPerTeam = 5;
            rules.castleHealth = 500f;
            var m = new Match(rules, 1);
            m.Handle(LiveEvent.Chat("a", "A", "mavi"));
            m.Handle(LiveEvent.Gift("a", "A", "Gül", 1, 500));
            for (int i = 0; i < 60 * 300 && !m.InIntermission; i++) m.Step(1f / 60f);
            Assert.AreEqual(1, m.Wins(Team.Blue));
            int paid = m.Waiting(Team.Blue);
            Assert.Greater(paid, 0);
            m.Handle(LiveEvent.Chat("b", "B", "kırmızı")); // free soldier of the coming round

            m.ChangeSides(Named("Osmanlı - Selçuklu").ToSides());
            Assert.IsFalse(m.TryGetTeam("a", out _));
            Assert.IsFalse(m.TryGetTeam("b", out _));
            Assert.AreEqual(0, m.Wins(Team.Blue));
            Assert.AreEqual(paid, m.Waiting(Team.Blue));
            Assert.AreEqual(0, m.Waiting(Team.Red));

            m.Handle(LiveEvent.Chat("b", "B", "mavi"));
            Assert.IsFalse(m.TryGetTeam("b", out _), "words of the old theme still work");
            m.Handle(LiveEvent.Chat("b", "B", "osmanlı"));
            Assert.IsTrue(m.TryGetTeam("b", out Team side));
            Assert.AreEqual(Team.Red, side);
            Assert.AreEqual(1, m.Waiting(Team.Red));
        }
    }
}
