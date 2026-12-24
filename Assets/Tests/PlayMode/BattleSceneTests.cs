using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MaviKirmizi.Tests
{
    public class BattleSceneTests
    {
        private BattleRunner _runner;

        [UnitySetUp]
        public IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            _runner = Object.FindFirstObjectByType<BattleRunner>();
            Assert.IsNotNull(_runner);
        }

        // The test runner fails this by itself if anything logs an error or an exception.
        [UnityTest, Timeout(300000)]
        public IEnumerator TenRoundsWithFakeViewers()
        {
            int ended = 0;
            _runner.Match.RoundEnded += _ => ended++;
            _runner.Fake.AudienceOn = true;
            _runner.Speed = 40f;
            float deadline = Time.realtimeSinceStartup + 240f;
            while (ended < 10 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                Assert.AreEqual(_runner.Match.Battle.Units.Count, _runner.VisibleUnits);
            }
            Assert.AreEqual(10, ended);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TakePictures()
        {
            yield return Wait(4f);
            yield return Capture("1-quiet-guards");

            foreach (string side in new[] { "mavi", "kırmızı" })
            {
                string id = "u_" + side;
                _runner.Fake.Push(LiveEvent.Chat(id, side == "mavi" ? "Çağrı Işık" : "Şükrü ĞÜİ", side));
                _runner.Fake.Push(LiveEvent.Gift(id, side == "mavi" ? "Çağrı Işık" : "Şükrü ĞÜİ", "5 jeton", 5, 3));
                _runner.Fake.Push(LiveEvent.Gift(id + 2, "<b>민준😀", "20 jeton", 20, 2));
                _runner.Fake.Push(LiveEvent.Gift(id + 3, "çok uzun bir takma ad", "Dev", 100, 1));
            }
            yield return Wait(6f);
            yield return Capture("2-all-units");

            _runner.Fake.AudienceOn = true;
            yield return Wait(9f);
            yield return Capture("3-crowd");

            _runner.Speed = 10f;
            float deadline = Time.realtimeSinceStartup + 60f;
            while (!_runner.Match.InIntermission && !InStand() && Time.realtimeSinceStartup < deadline) yield return null;
            if (InStand())
            {
                yield return Wait(3f);
                yield return Capture("5-last-stand");
                _runner.Speed = 10f;
            }
            while (!_runner.Match.InIntermission && Time.realtimeSinceStartup < deadline) yield return null;
            _runner.Speed = 1f;
            yield return null;
            Assert.IsTrue(_runner.Match.InIntermission);
            while (_runner.Match.IntermissionLeft > 6.5f) yield return null;
            yield return Capture("4-result");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ThemeWaitsForTheEndOfTheRound()
        {
            Theme first = _runner.Theme, history = null;
            foreach (Theme t in _runner.Themes) if (t.title == "Osmanlı - Selçuklu") history = t;
            _runner.Fake.Push(LiveEvent.Chat("a", "Ayşe", "mavi"));
            _runner.Fake.Push(LiveEvent.Gift("a", "Ayşe", "Gül", 1, 100));
            yield return Wait(1f);
            _runner.SelectTheme(history);
            Assert.AreSame(first, _runner.Theme, "the theme changed in the middle of a round");
            Assert.AreSame(history, _runner.PendingTheme);

            _runner.Speed = 40f;
            float deadline = Time.realtimeSinceStartup + 60f;
            while (!_runner.Match.InIntermission && Time.realtimeSinceStartup < deadline) yield return null;
            _runner.Speed = 0f;
            yield return null;
            Assert.AreSame(history, _runner.Theme);
            Assert.IsNull(_runner.PendingTheme);
            Assert.IsFalse(_runner.Match.TryGetTeam("a", out _));
            yield return Capture("theme-history-break");

            _runner.Speed = 40f;
            while (_runner.Match.InIntermission && Time.realtimeSinceStartup < deadline) yield return null;
            string[] units = { "Gül", "5 jeton", "20 jeton", "100 jeton" };
            int[] coins = { 1, 5, 20, 100 };
            foreach (string side in new[] { "SELCUKLU", "osmanlı" })
                for (int i = 0; i < 4; i++)
                {
                    _runner.Fake.Push(LiveEvent.Chat(side + i, side + i, side));
                    _runner.Fake.Push(LiveEvent.Gift(side + i, side + i, units[i], coins[i], 2));
                }
            yield return Wait(6f);
            yield return Capture("theme-history");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator ATournamentIsPlayedAndSurvivesARestart()
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "mks-" + System.Guid.NewGuid());
            CupStore.Folder = folder;
            try
            {
                yield return StartCup("States");
                int matches = 0;
                while (matches < 7)
                {
                    Pairing p = _runner.Tournament.Current;
                    if (matches == 0)
                    {
                        // A draw is played again.
                        _runner.Match.Battle.GiveUp(Team.Blue);
                        _runner.Match.Battle.GiveUp(Team.Red);
                        yield return UntilNextRound(null);
                        Assert.AreEqual((p.Bottom, p.Top), (_runner.Tournament.Current.Bottom, _runner.Tournament.Current.Top));
                    }
                    if (matches == 3)
                    {
                        // The game closes and opens again in the middle.
                        yield return StartCup("States");
                        Assert.AreEqual((p.Bottom, p.Top), (_runner.Tournament.Current.Bottom, _runner.Tournament.Current.Top));
                    }
                    if (matches == 0 || matches == 6)
                    {
                        SendOneOfEach();
                        yield return Wait(4f);
                        AssertInSight("tournament");
                        yield return Capture(matches == 0 ? "cup-states" : "cup-states-final");
                    }
                    string winner = _runner.Theme.top.name;
                    _runner.Match.Battle.GiveUp(Team.Blue);
                    matches++;
                    yield return UntilNextRound(matches == 1 ? "cup-states-break" : matches == 7 ? "cup-states-champion" : null);
                    if (matches == 7) Assert.AreEqual(1, _runner.Tournament.MatchInStage, "a new tournament follows after " + winner);
                }

                yield return StartCup("Cities");
                SendOneOfEach();
                yield return Wait(4f);
                yield return Capture("cup-cities");
                _runner.Match.Battle.GiveUp(Team.Red);
                yield return UntilNextRound("cup-cities-break");
            }
            finally
            {
                CupStore.Folder = null;
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        // Finishing a match dresses the next one, which once made the game forget what the streamer had picked.
        [UnityTest, Timeout(300000)] // runs first, so it also waits for everything Unity loads once
        public IEnumerator AThemePickedDuringATournamentMatchStartsAfterIt()
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "mks-" + System.Guid.NewGuid());
            CupStore.Folder = folder;
            try
            {
                yield return StartCup("States");
                Theme island = _runner.Themes.First(t => t.name == "Island");
                _runner.SelectTheme(island);
                Assert.AreSame(island, _runner.PendingTheme);
                _runner.Match.Battle.GiveUp(Team.Blue);
                yield return UntilNextRound(null);
                Assert.AreSame(island, _runner.Theme);
                Assert.IsNull(_runner.Cup);

                yield return StartCup("States");
                Cup cities = _runner.Cups.First(c => c.name == "Cities");
                _runner.SelectCup(cities);
                _runner.Match.Battle.GiveUp(Team.Blue);
                yield return UntilNextRound(null);
                Assert.AreSame(cities, _runner.Cup);
            }
            finally
            {
                CupStore.Folder = null;
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator NamesForgetViewersWhoLeftTheStage()
        {
            for (int wave = 0; wave < 4; wave++)
            {
                for (int i = 0; i < 40; i++) _runner.Fake.Push(LiveEvent.Chat($"w{wave}-{i}", $"dalga{wave}-{i}", i % 2 == 0 ? "mavi" : "kırmızı"));
                yield return Wait(2f);
                Assert.Greater(_runner.Names.Remembered, 0);
                _runner.Match.RestartRound();
                yield return null;
            }
            Assert.LessOrEqual(_runner.Names.Remembered, 40);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TheBattleIsHeard()
        {
            SendOneOfEach();
            yield return Wait(5f);
            Assert.Greater(_runner.Sounds.Started, 5);
            float old = _runner.Sounds.Volume;
            try
            {
                _runner.Sounds.Volume = 0f;
                int before = _runner.Sounds.Started;
                yield return Wait(3f);
                Assert.AreEqual(before, _runner.Sounds.Started, "silent means no sound at all");
            }
            finally { _runner.Sounds.Volume = old; }
        }

        private IEnumerator StartCup(string cup)
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            _runner = Object.FindFirstObjectByType<BattleRunner>();
            _runner.Match.Battle.GiveUp(Team.Red);
            while (!_runner.Match.InIntermission) yield return null;
            _runner.SelectCup(_runner.Cups.First(c => c.name == cup));
            yield return UntilNextRound(null);
        }

        private IEnumerator UntilNextRound(string picture)
        {
            while (!_runner.Match.InIntermission) yield return null;
            if (picture != null)
            {
                _runner.Speed = 1f;
                while (_runner.Match.IntermissionLeft > 6.5f) yield return null;
                yield return Capture(picture);
                while (_runner.Match.IntermissionLeft > 3.5f) yield return null;
                yield return Capture(picture + "-table");
            }
            _runner.Speed = 40f;
            while (_runner.Match.InIntermission) yield return null;
            _runner.Speed = 1f;
        }

        private void SendOneOfEach()
        {
            int[] coins = { 1, 5, 20, 100 };
            foreach (Theme.SideLook side in new[] { _runner.Theme.bottom, _runner.Theme.top })
                for (int i = 0; i < 4; i++)
                {
                    string id = side.name + i;
                    _runner.Fake.Push(LiveEvent.Chat(id, "izleyici" + i, side.words[0]));
                    _runner.Fake.Push(LiveEvent.Gift(id, "izleyici" + i, "Hediye", coins[i], i == 3 ? 1 : 3));
                }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator EveryThemeInPictures()
        {
            string[] viewers = { "Ayşe", "mehmet_34", "Zeynep K.", "burak61" };
            int[] coins = { 1, 5, 20, 100 };
            foreach (Theme theme in _runner.Themes)
            {
                yield return SceneManager.LoadSceneAsync("Battle");
                _runner = Object.FindFirstObjectByType<BattleRunner>();
                // The first round has not started yet, so end it to change the theme at once.
                _runner.Match.Battle.GiveUp(Team.Red);
                _runner.Speed = 1f;
                while (!_runner.Match.InIntermission) yield return null;
                _runner.SelectTheme(theme);
                _runner.Speed = 40f;
                while (_runner.Match.InIntermission) yield return null;
                foreach (Theme.SideLook side in new[] { theme.bottom, theme.top })
                    for (int i = 0; i < 4; i++)
                    {
                        string id = side.name + i, name = side == theme.top ? viewers[3 - i] + "_2" : viewers[i];
                        _runner.Fake.Push(LiveEvent.Chat(id, name, side.words[0]));
                        _runner.Fake.Push(LiveEvent.Gift(id, name, "Hediye", coins[i], i == 3 ? 1 : 4));
                    }
                yield return Wait(1f);
                yield return Capture("theme-" + theme.name + "-start");
                yield return Wait(5f);
                yield return Capture("theme-" + theme.name);
            }
        }

        // TikTok draws its chips over the top of the stage and the chat over the lower third.
        [UnityTest, Timeout(120000)]
        public IEnumerator NothingViewersNeedLiesUnderTikTok()
        {
            SendOneOfEach();
            string[] seconds = { "gifts-blue", "top-three", "gifts-red", "likes" };
            foreach (string page in seconds)
            {
                yield return Wait(page == "gifts-blue" ? 2f : page == "likes" ? 6f : 7f); // in the middle of each page of the row
                AssertInSight(page);
                yield return Capture("row-" + page);
            }
            _runner.Match.Battle.GiveUp(Team.Red);
            while (!_runner.Match.InIntermission) yield return null;
            yield return null;
            AssertInSight("result");
        }

        private void AssertInSight(string moment)
        {
            int seen = 0;
            foreach (TMPro.TextMeshPro text in Object.FindObjectsByType<TMPro.TextMeshPro>(FindObjectsSortMode.None))
            {
                if (!text.enabled || text.text == "" || !text.GetComponent<Renderer>().enabled) continue;
                Bounds b = text.GetComponent<Renderer>().bounds;
                if (b.size.y == 0f) continue;
                seen++;
                float top = Stage.Height / 2f - b.max.y * Stage.PixelsPerUnit, low = Stage.Height / 2f - b.min.y * Stage.PixelsPerUnit;
                Assert.GreaterOrEqual(top, Stage.SafeTop - 5f, $"{moment}: \"{text.text}\" ({text.name}) lies under the chips");
                Assert.LessOrEqual(low, Stage.SafeBottom + 5f, $"{moment}: \"{text.text}\" ({text.name}) lies under the chat");
            }
            Assert.Greater(seen, 8, moment);
        }

        // The same frozen moment drawn with each name style, for the user to choose from.
        [UnityTest, Timeout(180000)]
        public IEnumerator CompareNameStyles()
        {
            string[] nicknames = { "Ayşe", "mehmet_34", "Zeynep K.", "ali.can", "Elifnur", "burak61", "Deniz", "Kralex", "nisa💙", "Hüseyin Abi", "gamzeli", "Efe", "Sude Naz", "yusuf.ff", "Mert" };
            _runner.Fake.AudienceOn = false;
            var random = new System.Random(4);
            for (int i = 0; i < 40; i++)
            {
                string id = "n" + i, name = i < nicknames.Length ? nicknames[i] : nicknames[i % nicknames.Length] + i;
                _runner.Fake.Push(LiveEvent.Chat(id, name, i % 2 == 0 ? "mavi" : "kırmızı"));
            }
            for (int step = 0; step < 30; step++)
            {
                for (int k = 0; k < 2; k++)
                {
                    int i = random.Next(40), roll = random.Next(100);
                    string id = "n" + i, name = i < nicknames.Length ? nicknames[i] : nicknames[i % nicknames.Length] + i;
                    _runner.Fake.Push(roll < 60 ? LiveEvent.Gift(id, name, "Gül", 1, 1 + random.Next(5))
                        : roll < 82 ? LiveEvent.Gift(id, name, "5 jeton", 5, 1)
                        : LiveEvent.Gift(id, name, roll < 96 ? "20 jeton" : "100 jeton", roll < 96 ? 20 : 100, 1));
                }
                yield return Wait(1f);
            }
            yield return CaptureStyles("names-crowd");

            for (int i = 0; i < 40; i++)
                _runner.Fake.Push(LiveEvent.Gift("n" + i, i < nicknames.Length ? nicknames[i] : nicknames[i % nicknames.Length] + i, "Gül", 1, 5));
            yield return Wait(5f);
            yield return CaptureStyles("names-packed");

            for (int i = 0; i < 40; i++)
                _runner.Fake.Push(LiveEvent.Gift("n" + i, i < nicknames.Length ? nicknames[i] : nicknames[i % nicknames.Length] + i, "Gül", 1, 20));
            for (int i = 0; i < 20 && _runner.Match.Battle.Units.Count < 230; i++) yield return Wait(1f);
            yield return CaptureStyles("names-full");
        }

        // A busy stream: 200 events a second from 400 viewers. Always the same events, so pictures from two versions can be compared.
        [UnityTest, Timeout(300000)]
        public IEnumerator CrowdAt200EventsASecond()
        {
            string[] nicknames = { "Ayşe", "mehmet_34", "Zeynep K.", "ali.can", "Elifnur", "burak61", "Deniz", "Kralex", "Hüseyin Abi", "gamzeli", "Efe", "Sude Naz" };
            _runner.SelectTheme(_runner.Themes.First(t => t.name == "Island"));
            _runner.Match.Battle.GiveUp(Team.Red);
            yield return UntilNextRound(null);
            Theme theme = _runner.Theme;
            Assert.AreEqual("Island", theme.name);
            var random = new System.Random(9);
            for (int tenth = 0; tenth < 120; tenth++)
            {
                for (int k = 0; k < 20; k++)
                {
                    int i = random.Next(400), roll = random.Next(100);
                    string id = "v" + i, name = nicknames[i % nicknames.Length] + i;
                    if (roll < 40) _runner.Fake.Push(LiveEvent.Chat(id, name, (i % 2 == 0 ? theme.bottom : theme.top).words[0]));
                    else if (roll < 70) _runner.Fake.Push(LiveEvent.Like(id, name, 15));
                    else _runner.Fake.Push(LiveEvent.Gift(id, name, "Hediye", roll < 90 ? 1 : roll < 96 ? 5 : roll < 99 ? 20 : 100, 1));
                }
                yield return Wait(0.1f);
                if (tenth != 39 && tenth != 119) continue;
                _runner.Speed = 0f;
                yield return null;
                yield return null;
                Debug.Log($"crowd-200 at {(tenth + 1) / 10} s: {_runner.Match.Battle.Units.Count} units, {_runner.Names.Count} labels, {_runner.Names.Overlapping} overlapping");
                yield return Capture(tenth == 39 ? "crowd-200-early" : "crowd-200-full");
                _runner.Speed = 1f;
            }
        }

        private IEnumerator CaptureStyles(string prefix)
        {
            _runner.Speed = 0f;
            yield return null;
            Debug.Log($"{prefix}: {_runner.Match.Battle.Units.Count} units");
            foreach (NameStyle style in System.Enum.GetValues(typeof(NameStyle)))
            {
                _runner.Names.Style = style;
                yield return null;
                yield return null;
                Debug.Log($"{prefix} {style}: {_runner.Names.Count} labels, {_runner.Names.Overlapping} overlapping");
                yield return Capture(prefix + "-" + (int)style + "-" + style);
            }
            _runner.Names.Style = NameStyle.Grouped;
            _runner.Speed = 1f;
        }

        private bool InStand() => _runner.Match.Battle.InLastStand(Team.Blue) || _runner.Match.Battle.InLastStand(Team.Red);

        private IEnumerator Wait(float gameSeconds)
        {
            _runner.Speed = 4f;
            float end = _runner.Match.Battle.TimeLeft - gameSeconds;
            while (_runner.Match.Battle.TimeLeft > end && !_runner.Match.InIntermission) yield return null;
            _runner.Speed = 1f;
            yield return null;
        }

        // In batch mode the camera draws only here. The first frame after a gap misses fallback-font glyphs
        // (measured: 40 of 40 consecutive frames are complete), so draw one frame to warm up.
        private static IEnumerator Capture(string name)
        {
            Camera camera = Camera.main;
            var target = new RenderTexture(1080, 1920, 24);
            RenderTexture old = RenderTexture.active;
            camera.targetTexture = target;
            camera.orthographicSize = 9.6f;
            camera.Render();
            yield return null;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
            image.Apply();
            camera.targetTexture = null;
            RenderTexture.active = old;
            Directory.CreateDirectory("Screenshots");
            File.WriteAllBytes("Screenshots/" + name + ".png", image.EncodeToPNG());
            Object.Destroy(image);
            target.Release();
        }
    }
}
