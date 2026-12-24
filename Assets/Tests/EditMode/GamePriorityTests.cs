using System.Diagnostics;
using NUnit.Framework;
using UnityEditor;

namespace MaviKirmizi.Tests
{
    public class GamePriorityTests
    {
        private ProcessPriorityClass _before;

        [SetUp]
        public void Remember() => _before = Current;

        [TearDown]
        public void Restore() => Current = _before;

        [Test]
        public void RaisesANormalProcess()
        {
            Current = ProcessPriorityClass.Normal;
            Assert.IsTrue(GamePriority.Raise());
            Assert.AreEqual(ProcessPriorityClass.AboveNormal, Current);
        }

        [Test]
        public void KeepsAHigherPriority()
        {
            Current = ProcessPriorityClass.High;
            Assert.IsTrue(GamePriority.Raise());
            Assert.AreEqual(ProcessPriorityClass.High, Current);
        }

        [Test]
        public void IsOnInTheShippedSettingsAndCanBeTurnedOff()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Settings/GameConfig.asset");
            Assert.IsTrue(config.raisePriority);
            Assert.IsTrue(BattleRunner.ShouldRaisePriority(config, false));
            Assert.IsFalse(BattleRunner.ShouldRaisePriority(config, true), "the editor must keep its own priority");
            var off = UnityEngine.ScriptableObject.CreateInstance<GameConfig>();
            off.raisePriority = false;
            Assert.IsFalse(BattleRunner.ShouldRaisePriority(off, false));
            UnityEngine.Object.DestroyImmediate(off);
        }

        private static ProcessPriorityClass Current
        {
            get { using (Process p = Process.GetCurrentProcess()) return p.PriorityClass; }
            set { using (Process p = Process.GetCurrentProcess()) p.PriorityClass = value; }
        }
    }
}
