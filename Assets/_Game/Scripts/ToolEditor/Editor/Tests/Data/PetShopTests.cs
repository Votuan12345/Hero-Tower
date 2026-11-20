using System.Collections.Generic;
using HeroTower.Shop;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Data
{
    public class PetShopTests
    {
        private PetShopConfigSO _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<PetShopConfigSO>();
            _config.entries = new List<PetShopEntry>
            {
                new() { petId = "slime", kind = PetPriceKind.Coin, coinPrice = 20000, productId = "shared_id" },
                new() { petId = "reaper", kind = PetPriceKind.Iap, productId = "pet_reaper", fallbackPrice = "$4.99" },
            };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void TryGetByPetId_FindsEntry()
        {
            Assert.IsTrue(_config.TryGetByPetId("slime", out var entry));
            Assert.AreEqual(20000, entry.coinPrice);
            Assert.IsFalse(_config.TryGetByPetId("missing", out _));
            Assert.IsFalse(_config.TryGetByPetId(null, out _));
        }

        [Test]
        public void TryGetIapByProductId_OnlyIapEntries()
        {
            Assert.IsTrue(_config.TryGetIapByProductId("pet_reaper", out var entry));
            Assert.AreEqual("reaper", entry.petId);
            Assert.IsFalse(_config.TryGetIapByProductId("shared_id", out _));
            Assert.IsFalse(_config.TryGetIapByProductId("", out _));
        }

        [TestCase(false, false, PetCardState.Buy)]
        [TestCase(true, false, PetCardState.Equip)]
        [TestCase(true, true, PetCardState.Equipped)]
        public void GetCardState(bool owned, bool equipped, PetCardState expected) =>
            Assert.AreEqual(expected, PetShopLogic.GetCardState(owned, equipped));

        [Test]
        public void CanBuyWithCoins_Rules()
        {
            var coin = _config.entries[0];
            var iap = _config.entries[1];

            Assert.IsTrue(PetShopLogic.CanBuyWithCoins(coin, false, 20000));
            Assert.IsFalse(PetShopLogic.CanBuyWithCoins(coin, false, 19999));
            Assert.IsFalse(PetShopLogic.CanBuyWithCoins(coin, true, 99999));
            Assert.IsFalse(PetShopLogic.CanBuyWithCoins(iap, false, 99999));
            Assert.IsFalse(PetShopLogic.CanBuyWithCoins(null, false, 99999));
        }
    }
}
