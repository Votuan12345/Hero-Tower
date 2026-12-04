using System.Collections.Generic;
using HeroTower.Shop;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Data
{
    public class HeroShopTests
    {
        private HeroShopConfigSO _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<HeroShopConfigSO>();
            _config.entries = new List<HeroShopEntry>
            {
                new() { heroId = "coinhero", kind = PetPriceKind.Coin, coinPrice = 5000, productId = "shared_id" },
                new() { heroId = "chrono", kind = PetPriceKind.Iap, productId = "hero_chrono", fallbackPrice = "$1.99" },
                new() { heroId = "noid", kind = PetPriceKind.Iap, productId = "", fallbackPrice = "$0.99" },
            };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void TryGetByHeroId_FindsEntry()
        {
            Assert.IsTrue(_config.TryGetByHeroId("chrono", out var entry));
            Assert.AreEqual("$1.99", entry.fallbackPrice);
            Assert.IsFalse(_config.TryGetByHeroId("missing", out _));
            Assert.IsFalse(_config.TryGetByHeroId(null, out _));
        }

        [Test]
        public void TryGetIapByProductId_OnlyIapEntries()
        {
            Assert.IsTrue(_config.TryGetIapByProductId("hero_chrono", out var entry));
            Assert.AreEqual("chrono", entry.heroId);
            Assert.IsFalse(_config.TryGetIapByProductId("shared_id", out _));
        }

        [Test]
        public void TryGetIapByProductId_EmptyId_False()
        {
            Assert.IsFalse(_config.TryGetIapByProductId("", out _));
            Assert.IsFalse(_config.TryGetIapByProductId(null, out _));
        }

        [Test]
        public void CanBuyWithCoins_Cases()
        {
            _config.TryGetByHeroId("coinhero", out var coin);
            _config.TryGetByHeroId("chrono", out var iap);

            Assert.IsTrue(HeroShopLogic.CanBuyWithCoins(coin, owned: false, currency: 5000));
            Assert.IsFalse(HeroShopLogic.CanBuyWithCoins(coin, owned: false, currency: 4999));
            Assert.IsFalse(HeroShopLogic.CanBuyWithCoins(coin, owned: true, currency: 99999));
            Assert.IsFalse(HeroShopLogic.CanBuyWithCoins(iap, owned: false, currency: 99999));
            Assert.IsFalse(HeroShopLogic.CanBuyWithCoins(null, owned: false, currency: 99999));
        }
    }
}
