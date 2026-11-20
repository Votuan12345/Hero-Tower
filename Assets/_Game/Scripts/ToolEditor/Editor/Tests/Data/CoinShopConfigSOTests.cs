using System.Collections.Generic;
using HeroTower.Shop;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Data
{
    public class CoinShopConfigSOTests
    {
        private CoinShopConfigSO _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<CoinShopConfigSO>();
            _config.packs = new List<CoinPackEntry>
            {
                new() { packId = "remove_ads", kind = CoinPackKind.RemoveAds, productId = "shared_id" },
                new() { packId = "free", kind = CoinPackKind.RewardedAd, productId = "free_id", coinAmount = 1000 },
                new() { packId = "coin_1", kind = CoinPackKind.Iap, productId = "coin_1_id", coinAmount = 20000 },
                new() { packId = "free_2", kind = CoinPackKind.RewardedAd, coinAmount = 5 },
            };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void TryGetIapPack_FindsIap()
        {
            Assert.IsTrue(_config.TryGetIapPack("coin_1_id", out var pack));
            Assert.AreEqual(20000, pack.coinAmount);
        }

        [Test]
        public void TryGetIapPack_IgnoresRemoveAdsAndRewarded()
        {
            Assert.IsFalse(_config.TryGetIapPack("shared_id", out _));
            Assert.IsFalse(_config.TryGetIapPack("free_id", out _));
        }

        [Test]
        public void TryGetIapPack_UnknownId_False()
        {
            Assert.IsFalse(_config.TryGetIapPack("nope", out var pack));
            Assert.IsNull(pack);
        }

        [Test]
        public void RewardedPack_ReturnsFirstRewarded_OrNull()
        {
            Assert.AreEqual("free", _config.RewardedPack.packId);

            _config.packs = new List<CoinPackEntry>();
            Assert.IsNull(_config.RewardedPack);
        }
    }
}
