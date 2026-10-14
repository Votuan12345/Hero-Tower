using HeroTower.Relic;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Relic
{
    public class SampleRelicTests
    {
        private static KillContext Kill(int r) => new KillContext(null, r, EnemyEnergyTier.I, 0, KillSource.Combat);
        private static T So<T>() where T : RelicDataSO => ScriptableObject.CreateInstance<T>();

        private static RelicRunState With(params RelicDataSO[] data)
        {
            var s = new RelicRunState(10, 5);
            foreach (var d in data) s.TryAdd(d.CreateRuntime());
            return s;
        }

        [TestCase(100, 150)]
        [TestCase(237, 356)]
        public void PowerBoost_Applies150Percent(int power, int expected)
        {
            var fx = (IRelicInstantEffect)So<PowerBoostRelicSO>().CreateRuntime();
            Assert.AreEqual(expected, fx.Apply(new RelicActionContext(power)).Delta);
        }

        [Test]
        public void KillCombo_FourthKillDoubles_ThenResets()
        {
            var s = With(So<KillComboRelicSO>());
            int[] expected = { 10, 10, 10, 20, 10, 10, 10, 20 };
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], s.PreviewKillReward(10, Kill(10)), $"kill {i + 1}");
                Assert.AreEqual(expected[i], s.PreviewKillReward(10, Kill(10)), "preview idempotent");
                s.CommitKill(Kill(10));
            }
        }

        [Test]
        public void ItemAmplifier_ScalesAdditiveKeepSign_AndFactor()
        {
            var s = With(So<ItemAmplifierRelicSO>());
            var ctx = new ItemContext(null, false, false, 0);
            Assert.AreEqual(30, s.PreviewItemValue(PowerValue.Additive(20), ctx).Delta);
            Assert.AreEqual(-30, s.PreviewItemValue(PowerValue.Additive(-20), ctx).Delta);
            Assert.AreEqual(3f, s.PreviewItemValue(PowerValue.Multiplier(2f), ctx).Factor, 1e-4f);
        }

        [Test]
        public void ZeroRewardKill_DoesNotAdvanceComboOrConsumeChain()
        {
            var s = With(So<KillComboRelicSO>(), So<WeaponChainRelicSO>());
            var ambush = new KillContext(null, 0, EnemyEnergyTier.I, 0, KillSource.Ambush);
            for (int i = 0; i < 3; i++) s.CommitKill(Kill(10));
            s.CommitWeaponReceived(new WeaponContext(null, WeaponSource.Map));
            s.CommitKill(ambush);
            Assert.AreEqual(30, s.PreviewKillReward(10, Kill(10)), "kill có điểm kế tiếp: combo x2 rồi chain x1.5");
        }

        [Test]
        public void TryAdd_RejectsDuplicateRelicId()
        {
            var so = So<PowerBoostRelicSO>(); so.relicId = "dup";
            var s = new RelicRunState(10, 5);
            Assert.IsTrue(s.TryAdd(so.CreateRuntime()));
            Assert.IsFalse(s.TryAdd(so.CreateRuntime()));
        }

        [Test]
        public void WeaponChain_NextKillAfterWeapon_OnlyOnce()
        {
            var s = With(So<WeaponChainRelicSO>());
            var w = new WeaponContext(null, WeaponSource.Map);
            Assert.AreEqual(125, s.PreviewKillReward(125, Kill(125)));
            s.CommitWeaponReceived(w); s.CommitWeaponReceived(w);
            Assert.AreEqual(188, s.PreviewKillReward(125, Kill(125)));
            s.CommitKill(Kill(125));
            Assert.AreEqual(125, s.PreviewKillReward(125, Kill(125)));
        }
    }
}
