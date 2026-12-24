using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace MaviKirmizi.Tests
{
    /// <summary>
    /// Frame cost with a full stage. Batch mode draws nothing by itself, so each frame is rendered here at full size and
    /// read back, which makes the processor wait for the graphics card. The editor is slower than a build, so a build should do better.
    /// </summary>
    public class PerformanceTests
    {
        [UnityTest, Timeout(120000)]
        public IEnumerator FullStageStaysUnder60FpsBudget([Values] NameStyle style)
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            var runner = Object.FindFirstObjectByType<BattleRunner>();
            runner.Names.Style = style;
            Camera camera = Camera.main;
            var target = new RenderTexture(1080, 1920, 24);
            var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);

            // 60 viewers per side with mixed gifts keep both sides at the cap for the whole measurement.
            for (int i = 0; i < 120; i++)
            {
                string id = "p" + i, name = "izleyici" + i;
                runner.Fake.Push(LiveEvent.Chat(id, name, i % 2 == 0 ? "mavi" : "kırmızı"));
                runner.Fake.Push(LiveEvent.Gift(id, name, "Gül", 1, 400));
                runner.Fake.Push(LiveEvent.Gift(id, name, "5 jeton", 5, 100));
            }
            float deadline = Time.realtimeSinceStartup + 30f;
            while (runner.Match.Battle.Units.Count < 236 && Time.realtimeSinceStartup < deadline) yield return null;

            var total = new List<double>();
            var render = new List<double>();
            var units = new List<int>();
            var overlaps = new List<double>();
            var watch = new Stopwatch();
            var drawCalls = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
            var setPasses = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "SetPass Calls Count");
            var scripts = new List<double>();
            int gc = System.GC.CollectionCount(0);
            for (int i = 0; i < 660; i++)
            {
                yield return null;
                double frame = watch.Elapsed.TotalMilliseconds; // since the previous readback: scripts of this frame
                watch.Restart();
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                RenderTexture.active = null;
                camera.targetTexture = null;
                double drawn = watch.Elapsed.TotalMilliseconds;
                watch.Restart();
                if (i < 60) continue; // warm-up
                render.Add(drawn);
                scripts.Add(frame);
                total.Add(frame + drawn);
                units.Add(runner.Match.Battle.Units.Count);
                overlaps.Add(runner.Names.Overlapping);
            }
            target.Release();
            long drawCallCount = drawCalls.LastValue, setPassCount = setPasses.LastValue; // a disposed recorder cannot be read
            drawCalls.Dispose();
            setPasses.Dispose();

            double P(List<double> l, double p) => l.OrderBy(x => x).ElementAt((int)(l.Count * p));
            string report = $"PERF {style} units {units.Min()}-{units.Max()} | frame ms median {P(total, .5):0.0} p95 {P(total, .95):0.0} p99 {P(total, .99):0.0} max {total.Max():0.0} | drawing median {P(render, .5):0.0}, rest {P(scripts, .5):0.0} | draw calls {drawCallCount}, set passes {setPassCount} | over 16.7 ms: {total.Count(x => x > 16.7)}/{total.Count} | labels {runner.Names.Count}, overlapping {P(overlaps, .5)} | collections {System.GC.CollectionCount(0) - gc}";
            Debug.Log(report);
            TestContext.WriteLine("average " + report);
            Assert.Greater(units.Min(), 200);
            foreach (Unit u in runner.Match.Battle.Units)
                if (u.Owner != null) Assert.IsTrue(runner.Names.Shows(u.Owner), u.Owner + " has no name on screen");
            Assert.Less(P(total, .95), 16.7);
        }
    }
}
