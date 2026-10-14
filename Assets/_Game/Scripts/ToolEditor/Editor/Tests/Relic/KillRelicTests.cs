using HeroTower.Relic;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Relic
{
    public class KillRelicTests
    {
        private static KillContext Kill(int r) => new KillContext(null, r, EnemyEnergyTier.I, 0, KillSource.Combat);
        private static T So<T>() where T : RelicDataSO => ScriptableObject.CreateInstance<T>();

        private static RelicRunState With(params RelicDataSO[] data)
        {
            var s = new RelicRunState(10, 5);
            foreach (var d in data) s.TryAdd(d.CreateRuntime());
            return s;
        }

        [Test]
        public void PowerGrowth_AddsDoublingBonus_ForFiveKills()
        {
            var s = With(So<PowerGrowthRelicSO>());
            int[] expected = { 20, 30, 50, 90, 170, 10, 10 };
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], s.PreviewKillReward(10, Kill(10)), $"kill {i + 1}");
                s.CommitKill(Kill(10));
            }
        }

        [Test]
        public void PowerMaster_FirstThreeKillsOfPhase_ThenResetsOnPhase()
        {
            var s = With(So<PowerMasterRelicSO>());
            int[] expected = { 110, 120, 130, 100 };
            foreach (var e in expected)
            {
                Assert.AreEqual(e, s.PreviewKillReward(100, Kill(100)));
                s.CommitKill(Kill(100));
            }

            s.NotifyPhaseEntered(1);
            Assert.AreEqual(110, s.PreviewKillReward(100, Kill(100)));
        }

        [Test]
        public void PowerMaster_RoundsHalfUp() =>
            Assert.AreEqual(39, With(So<PowerMasterRelicSO>()).PreviewKillReward(35, Kill(35))); // 35 + Round(3.5)

        [Test]
        public void FirstBlood_DoublesFirstKillEachPhase()
        {
            var s = With(So<FirstBloodRelicSO>());
            Assert.AreEqual(200, s.PreviewKillReward(100, Kill(100)));
            s.CommitKill(Kill(100));
            Assert.AreEqual(100, s.PreviewKillReward(100, Kill(100)));
            s.NotifyPhaseEntered(1);
            Assert.AreEqual(200, s.PreviewKillReward(100, Kill(100)));
        }

        [Test]
        public void FirstBlood_ThenWeaponChain_GddExample()
        {
            var s = With(So<FirstBloodRelicSO>(), So<WeaponChainRelicSO>());
            s.CommitWeaponReceived(new WeaponContext(null, WeaponSource.Map));
            Assert.AreEqual(375, s.PreviewKillReward(125, Kill(125)));
        }

        [Test]
        public void RiskRebound_ArmsOnlyOnRealNegativeItem()
        {
            var s = With(So<RiskReboundRelicSO>());
            s.CommitItemApplied(new ItemAppliedContext(null, 20, false));
            s.CommitItemApplied(new ItemAppliedContext(null, 0, true));
            Assert.AreEqual(50, s.PreviewKillReward(50, Kill(50)));

            s.CommitItemApplied(new ItemAppliedContext(null, -5, true));
            Assert.AreEqual(100, s.PreviewKillReward(50, Kill(50)));

            s.CommitKill(Kill(50));
            Assert.AreEqual(50, s.PreviewKillReward(50, Kill(50)));
        }

        [Test]
        public void ZeroRewardKill_DoesNotConsumeGrowthOrFirstBlood()
        {
            var s = With(So<PowerGrowthRelicSO>(), So<FirstBloodRelicSO>());
            s.CommitKill(new KillContext(null, 0, EnemyEnergyTier.I, 0, KillSource.Ambush));
            Assert.AreEqual(40, s.PreviewKillReward(10, Kill(10))); // (10 + 10) × 2
        }
    }
}
