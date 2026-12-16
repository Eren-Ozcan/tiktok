using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MaviKirmizi
{
    /// <summary>
    /// Measures frame time in a build with a full stage, then quits. Only runs with "-measure report.txt" on the command line.
    /// </summary>
    public sealed class FrameProbe : MonoBehaviour
    {
        private const float SecondsPerPass = 7f;
        private BattleRunner _runner;
        private string _path;
        private readonly System.Random _random = new System.Random(7);
        private float _eventsPerSecond, _due;

        public static bool StartIfRequested(BattleRunner runner)
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-measure");
            if (at < 0 || at + 1 >= args.Length) return false;
            var probe = runner.gameObject.AddComponent<FrameProbe>();
            probe._runner = runner;
            probe._path = Path.GetFullPath(args[at + 1]);
            return true;
        }

        private IEnumerator Start()
        {
            // The same load as PerformanceTests: 120 viewers whose gifts keep both sides at the cap.
            for (int i = 0; i < 120; i++)
            {
                string id = "p" + i, viewer = "izleyici" + i;
                _runner.Fake.Push(LiveEvent.Chat(id, viewer, i % 2 == 0 ? "mavi" : "kırmızı"));
                _runner.Fake.Push(LiveEvent.Gift(id, viewer, "Gül", 1, 400));
                _runner.Fake.Push(LiveEvent.Gift(id, viewer, "5 jeton", 5, 100));
            }
            float deadline = Time.realtimeSinceStartup + 30f;
            while (_runner.Match.Battle.Units.Count < 236 && Time.realtimeSinceStartup < deadline) yield return null;

            var lines = new List<string>
            {
                $"{SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, {SystemInfo.processorType}",
                $"window {Screen.width}x{Screen.height}, display {Screen.currentResolution.width}x{Screen.currentResolution.height} at {Screen.currentResolution.refreshRateRatio.value:0} Hz, debug build {Debug.isDebugBuild}, names {_runner.Names.Style}"
            };
            // The window may not fit the display, so the stage is drawn at stream size whatever the window shows.
            var target = new RenderTexture((int)Stage.Width, (int)Stage.Height, 24);
            Camera.main.targetTexture = target;
            int cap = Application.targetFrameRate;
            // In turns, so other programs disturb both alike.
            for (int i = 0; i < 6; i++)
            {
                _runner.Effects.Enabled = i % 2 == 0;
                yield return Measure(_runner.Effects.Enabled ? "no limit, effects on" : "no limit, effects off", -1, lines);
            }
            _runner.Effects.Enabled = true;
            yield return Measure("as shipped", cap, lines);
            // A stream far busier than expected: likes, chat and gifts from thousands of viewers, then a wave all at once.
            _eventsPerSecond = 200f;
            yield return Measure("200 events/s from 5000 viewers", cap, lines);
            _eventsPerSecond = 1000f;
            yield return Measure("1000 events/s from 5000 viewers", cap, lines);
            _eventsPerSecond = 0f;
            Application.targetFrameRate = -1;
            yield return new WaitForSecondsRealtime(1f);
            for (int i = 0; i < 5000; i++) PushInvented();
            float longest = 0f;
            for (int i = 0; i < 30; i++)
            {
                yield return null;
                longest = Mathf.Max(longest, Time.unscaledDeltaTime * 1000f);
            }
            lines.Add($"5000 events at once: longest frame {longest:0.0} ms, waiting units {_runner.Match.Waiting(Team.Blue) + _runner.Match.Waiting(Team.Red)}, managed memory {GC.GetTotalMemory(true) / 1048576f:0} MB");
            yield return new WaitForEndOfFrame();
            RenderTexture.active = target;
            var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            File.WriteAllBytes(Path.ChangeExtension(_path, ".png"), picture.EncodeToPNG());
            File.WriteAllLines(_path, lines);
            Application.Quit();
        }

        private void Update()
        {
            _due += _eventsPerSecond * Mathf.Min(0.1f, Time.unscaledDeltaTime);
            for (; _due >= 1f; _due--) PushInvented();
        }

        private void PushInvented()
        {
            int i = _random.Next(5000), roll = _random.Next(1000);
            string id = "v" + i, viewer = "izleyici" + i;
            Theme theme = _runner.Theme;
            _runner.Fake.Push(roll < 450 ? LiveEvent.Like(id, viewer, 1 + _random.Next(15))
                : roll < 850 ? LiveEvent.Chat(id, viewer, roll % 3 == 0 ? "selam" : (roll % 2 == 0 ? theme.bottom : theme.top).words[0])
                : roll < 960 ? LiveEvent.Gift(id, viewer, "Gül", 1, 1 + _random.Next(5))
                : roll < 985 ? LiveEvent.Gift(id, viewer, "5 jeton", 5, 1)
                : LiveEvent.Gift(id, viewer, roll < 997 ? "20 jeton" : "100 jeton", roll < 997 ? 20 : 100, 1));
        }

        private IEnumerator Measure(string label, int limit, List<string> lines)
        {
            Application.targetFrameRate = limit;
            yield return new WaitForSecondsRealtime(1f);
            var ms = new List<float>(20000);
            int min = int.MaxValue, max = 0, collections = GC.CollectionCount(0);
            float end = Time.realtimeSinceStartup + SecondsPerPass;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
                ms.Add(Time.unscaledDeltaTime * 1000f);
                int units = _runner.Match.Battle.Units.Count;
                min = Mathf.Min(min, units);
                max = Mathf.Max(max, units);
            }
            collections = GC.CollectionCount(0) - collections;
            float average = ms.Average();
            int over = ms.Count(x => x > 16.7f), dropped = ms.Count(x => x > 25f); // over 25 ms a 60 FPS stream misses a frame
            ms.Sort();
            float P(float p) => ms[(int)((ms.Count - 1) * p)];
            lines.Add($"{label} (limit {limit}, drawn at 1080x1920): units {min}-{max}, {ms.Count} frames, {1000f / average:0} FPS average, ms median {P(.5f):0.0} p95 {P(.95f):0.0} p99 {P(.99f):0.0} max {P(1f):0.0}, over 16.7 ms {over}, over 25 ms {dropped}, collections {collections}");
        }
    }
}
