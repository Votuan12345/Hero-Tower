using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Relic
{
    public class RelicSaveTests
    {
        [Test]
        public void Discover_FirstTimeTrue_ThenFalse()
        {
            var d = new PlayerData();
            Assert.IsTrue(d.DiscoverRelic("power_boost")); Assert.IsFalse(d.DiscoverRelic("power_boost"));
            Assert.IsTrue(d.IsRelicDiscovered("power_boost")); Assert.AreEqual(1, d.DiscoveredRelicCount);
        }

        [Test]
        public void OldSaveWithoutField_DoesNotThrow()
        {
            var d = JsonUtility.FromJson<PlayerData>("{\"currentLevelId\":3}");
            Assert.IsFalse(d.IsRelicDiscovered("x")); Assert.IsTrue(d.DiscoverRelic("x"));
        }

        [Test]
        public void RoundTrip_KeepsIds()
        {
            var d = new PlayerData(); d.DiscoverRelic("a");
            var back = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(d));
            Assert.IsTrue(back.IsRelicDiscovered("a"));
        }
    }
}
