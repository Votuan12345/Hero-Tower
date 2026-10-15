using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Relic
{
    public class RelicSaveTests
    {
        [Test]
        public void Discover_FirstTimeTrue_ThenFalse()
        {
            var d = new RelicSaveData();
            Assert.IsTrue(d.Discover("power_boost", 4, 1)); Assert.IsFalse(d.Discover("power_boost", 9, 2));
            Assert.IsTrue(d.IsDiscovered("power_boost")); Assert.AreEqual(1, d.DiscoveredCount);
        }

        [Test]
        public void Discover_KeepsFirstLevelAndPhase_Unseen()
        {
            var d = new RelicSaveData();
            d.Discover("a", 4, 1); d.Discover("a", 9, 2);
            var r = d.GetRecord("a");
            Assert.AreEqual(4, r.levelId); Assert.AreEqual(1, r.phaseIndex); Assert.IsFalse(r.isSeen);
            Assert.IsTrue(d.HasUnseen);
        }

        [Test]
        public void MarkSeen_ClearsUnseen_OnlyOnce()
        {
            var d = new RelicSaveData();
            Assert.IsFalse(d.MarkSeen("a"));
            d.Discover("a", 0, 0);
            Assert.IsTrue(d.MarkSeen("a")); Assert.IsFalse(d.MarkSeen("a"));
            Assert.IsFalse(d.HasUnseen);
        }

        [Test]
        public void EmptyJson_DoesNotThrow()
        {
            var d = JsonUtility.FromJson<RelicSaveData>("{}");
            Assert.IsFalse(d.IsDiscovered("x")); Assert.IsTrue(d.Discover("x", 0, 0));
        }

        [Test]
        public void RoundTrip_KeepsRecords()
        {
            var d = new RelicSaveData(); d.Discover("a", 7, 2); d.MarkSeen("a");
            var back = JsonUtility.FromJson<RelicSaveData>(JsonUtility.ToJson(d));
            var r = back.GetRecord("a");
            Assert.AreEqual(7, r.levelId); Assert.AreEqual(2, r.phaseIndex); Assert.IsTrue(r.isSeen);
        }
    }
}
