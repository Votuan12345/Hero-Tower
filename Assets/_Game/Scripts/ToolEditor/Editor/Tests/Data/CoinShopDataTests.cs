using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Data
{
    public class CoinShopDataTests
    {
        [Test]
        public void PlayerData_FromJsonWithoutField_RecordNotNull()
        {
            var d = JsonUtility.FromJson<PlayerData>("{\"currency\":5}");

            Assert.IsNotNull(d.RewardedCoinPack);
            Assert.AreEqual(5, d.Currency);
        }
    }
}
