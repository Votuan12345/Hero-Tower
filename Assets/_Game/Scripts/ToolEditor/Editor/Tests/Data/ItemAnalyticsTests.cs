using NUnit.Framework;

namespace HeroTower.Tests.Analytics
{
    public class ItemAnalyticsTests
    {
        [TestCase("Sword II", "sword_ii", "sword", 2)]
        [TestCase("Armor V", "armor_v", "armor", 5)]
        [TestCase("Boom", "boom", "boom", 0)]
        [TestCase("Sword X", "sword_x", "sword", 0)]
        public void TryParse_ValidName(string displayName, string expectedName, string expectedType, int expectedTier)
        {
            Assert.IsTrue(ItemAnalytics.TryParse(displayName, out var name, out var type, out var tier));
            Assert.AreEqual(expectedName, name);
            Assert.AreEqual(expectedType, type);
            Assert.AreEqual(expectedTier, tier);
        }

        [TestCase(null)]
        [TestCase("")]
        public void TryParse_Empty_ReturnsFalse(string displayName)
        {
            Assert.IsFalse(ItemAnalytics.TryParse(displayName, out _, out _, out _));
        }
    }
}
