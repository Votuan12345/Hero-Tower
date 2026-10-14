using System.Collections.Generic;
using System.Linq;
using HeroTower.Relic;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Relic
{
    public class RelicDatabaseTests
    {
        [TestCase(EnemyEnergyTier.I, 1)]
        [TestCase(EnemyEnergyTier.II, 2)]
        [TestCase(EnemyEnergyTier.III, 3)]
        [TestCase(EnemyEnergyTier.IV, 4)]
        public void GetEnergyForTier_DefaultTable(EnemyEnergyTier tier, int expected)
        {
            var db = ScriptableObject.CreateInstance<RelicDatabaseSO>();
            Assert.AreEqual(expected, db.GetEnergyForTier(tier));
        }

        [Test]
        public void Defaults_MatchSpec()
        {
            var db = ScriptableObject.CreateInstance<RelicDatabaseSO>();
            Assert.AreEqual(10, db.MaxEnergy);
            Assert.AreEqual(5, db.MaxRelics);
            Assert.AreEqual(200, db.RerollCoinCost);
            Assert.AreEqual(2, db.MaxAdRerollsPerRun);
            Assert.AreEqual(CoinFallbackAdMode.ReplacesCoinSlot, db.CoinFallbackAdMode);
        }
    }

    public class RelicEligibilityTests
    {
        private static RelicDataSO R(string id, RelicMechanic m)
        {
            var so = ScriptableObject.CreateInstance<PowerBoostRelicSO>();
            so.relicId = id; so.requiredMechanic = m;
            return so;
        }

        [Test]
        public void Collect_RemovesOwned_AndMissingMechanic()
        {
            var all = new List<RelicDataSO> { R("a", RelicMechanic.None), R("b", RelicMechanic.Weapon), R("c", RelicMechanic.Enemy) };
            var run = new RelicRunState(10, 5); run.TryAdd(all[0].CreateRuntime());
            var result = new List<RelicDataSO>();
            RelicEligibility.Collect(all, new RelicEligibilityContext(null, run, RelicMechanic.Enemy), result);
            CollectionAssert.AreEqual(new[] { all[2] }, result);
        }

        [Test]
        public void Collect_OverridePoolReplacesBase()
        {
            var all = new List<RelicDataSO> { R("a", 0), R("b", 0) };
            var pool = new List<RelicDataSO> { all[1] };
            var result = new List<RelicDataSO>();
            RelicEligibility.Collect(all, new RelicEligibilityContext(pool, new RelicRunState(10, 5), RelicMechanic.None), result);
            CollectionAssert.AreEqual(new[] { all[1] }, result);
        }
    }

    public class RelicRollerTests
    {
        private static List<RelicDataSO> Many(int n)
        {
            var l = new List<RelicDataSO>();
            for (int i = 0; i < n; i++)
            {
                var so = ScriptableObject.CreateInstance<PowerBoostRelicSO>();
                so.relicId = "r" + i;
                l.Add(so);
            }
            return l;
        }

        [TestCase(2, false, false)]
        [TestCase(3, true, false)]
        [TestCase(4, true, true)]
        public void Thresholds(int eligible, bool popup, bool reroll)
        {
            Assert.AreEqual(popup, RelicRoller.CanOpenPopup(eligible));
            Assert.AreEqual(reroll, RelicRoller.CanReroll(eligible));
        }

        [Test]
        public void Roll_ThreeDistinct()
        {
            var result = new List<RelicDataSO>();
            RelicRoller.Roll(Many(6), null, new System.Random(1), result);
            Assert.AreEqual(3, result.Count); Assert.AreEqual(3, result.Distinct().Count());
        }

        [Test]
        public void Reroll_AlwaysDiffersByAtLeastOne()
        {
            var eligible = Many(4);
            for (int seed = 0; seed < 200; seed++)
            {
                var prev = new List<RelicDataSO>(); RelicRoller.Roll(eligible, null, new System.Random(seed), prev);
                var next = new List<RelicDataSO>(); RelicRoller.Roll(eligible, prev, new System.Random(seed + 1000), next);
                Assert.IsTrue(next.Any(r => !prev.Contains(r)), $"seed {seed}");
            }
        }
    }

    public class RerollBudgetTests
    {
        [Test]
        public void ReplacesCoinSlot_EnoughCoin_CoinThenTwoAds()
        {
            var b = new RerollBudget(200, 2, CoinFallbackAdMode.ReplacesCoinSlot);
            Assert.AreEqual(RerollOption.Coin, b.GetNextOption(500)); b.Consume(RerollOption.Coin);
            Assert.AreEqual(RerollOption.Ad, b.GetNextOption(500)); b.Consume(RerollOption.Ad);
            Assert.AreEqual(RerollOption.Ad, b.GetNextOption(500)); b.Consume(RerollOption.Ad);
            Assert.AreEqual(RerollOption.None, b.GetNextOption(500));
        }

        [Test]
        public void ReplacesCoinSlot_NotEnoughCoin_FallbackAdUsesCoinSlot()
        {
            var b = new RerollBudget(200, 2, CoinFallbackAdMode.ReplacesCoinSlot);
            Assert.AreEqual(RerollOption.CoinFallbackAd, b.GetNextOption(199)); b.Consume(RerollOption.CoinFallbackAd);
            Assert.AreEqual(RerollOption.Ad, b.GetNextOption(999)); b.Consume(RerollOption.Ad);
            Assert.AreEqual(RerollOption.Ad, b.GetNextOption(999)); b.Consume(RerollOption.Ad);
            Assert.AreEqual(RerollOption.None, b.GetNextOption(999));
        }

        [Test]
        public void ConsumesAdSlot_FallbackKeepsCoinSlot()
        {
            var b = new RerollBudget(200, 2, CoinFallbackAdMode.ConsumesAdSlot);
            b.Consume(RerollOption.CoinFallbackAd);
            Assert.AreEqual(RerollOption.Coin, b.GetNextOption(200)); b.Consume(RerollOption.Coin);
            Assert.AreEqual(RerollOption.Ad, b.GetNextOption(0)); b.Consume(RerollOption.Ad);
            Assert.AreEqual(RerollOption.None, b.GetNextOption(0));
        }

        [Test]
        public void Reset_RestoresBudget()
        {
            var b = new RerollBudget(200, 2, CoinFallbackAdMode.ReplacesCoinSlot);
            b.Consume(RerollOption.Coin); b.Consume(RerollOption.Ad); b.Consume(RerollOption.Ad); b.Reset();
            Assert.AreEqual(RerollOption.Coin, b.GetNextOption(200));
        }
    }
}
