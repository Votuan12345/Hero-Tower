using HeroTower.Relic;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Relic
{
    public class NodeRelicTests
    {
        private static KillContext Kill(int r) => new KillContext(null, r, EnemyEnergyTier.I, 0, KillSource.Combat);
        private static T So<T>() where T : RelicDataSO => ScriptableObject.CreateInstance<T>();
        private static ItemContext Weapon() => new ItemContext(null, true, false, 0);
        private static ItemContext Plain(bool negative = false) => new ItemContext(null, false, negative, 0);
        private static NodeContext Node(string id) => new NodeContext(id, 0);

        private static RelicRunState With(params RelicDataSO[] data)
        {
            var s = new RelicRunState(10, 5);
            foreach (var d in data) s.TryAdd(d.CreateRuntime());
            return s;
        }

        [Test]
        public void WeaponUpgrade_FirstWeaponPerPhase_MapAndRewardRoom()
        {
            var s = With(So<WeaponUpgradeRelicSO>());
            Assert.AreEqual(20, s.PreviewItemValue(PowerValue.Additive(20), Plain()).Delta);
            Assert.AreEqual(40, s.PreviewItemValue(PowerValue.Additive(20), Weapon()).Delta);
            Assert.AreEqual(40, s.PreviewRewardRoomPower(PowerValue.Additive(20), new RewardRoomContext(null, true, 0)).Delta);

            s.CommitWeaponReceived(new WeaponContext(null, WeaponSource.RewardRoom));
            Assert.AreEqual(20, s.PreviewItemValue(PowerValue.Additive(20), Weapon()).Delta);

            s.NotifyPhaseEntered(1);
            Assert.AreEqual(40, s.PreviewItemValue(PowerValue.Additive(20), Weapon()).Delta);
        }

        [Test]
        public void LuckyStep_FifthPowerNode_Doubles_CountsKillsAndNodes()
        {
            var s = With(So<LuckyStepRelicSO>());
            s.CommitKill(Kill(10)); s.CommitNodePowerEffect(Node("a"));
            s.CommitKill(Kill(10)); s.CommitNodePowerEffect(Node("b"));

            Assert.AreEqual(20, s.PreviewKillReward(10, Kill(10)));
            Assert.AreEqual(-20, s.PreviewItemValue(PowerValue.Additive(-10), Plain(true)).Delta);
            Assert.AreEqual(4f, s.PreviewItemValue(PowerValue.Multiplier(2f), Plain()).Factor, 1e-4f);
            Assert.AreEqual(20, s.PreviewRewardRoomPower(PowerValue.Additive(10), default).Delta);

            s.CommitNodePowerEffect(Node("e"));
            Assert.AreEqual(10, s.PreviewKillReward(10, Kill(10)), "reset sau node thứ 5");
        }

        [Test]
        public void LuckyStep_FifthNode_DoublesEveryValueOfThatNode()
        {
            var s = With(So<LuckyStepRelicSO>());
            for (int i = 0; i < 4; i++) s.CommitNodePowerEffect(Node("n" + i));
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(30, s.PreviewItemValue(PowerValue.Additive(15), Plain()).Delta, "mọi item của node thứ 5");
        }

        [Test]
        public void LuckyStep_ZeroRewardKill_DoesNotCount()
        {
            var s = With(So<LuckyStepRelicSO>());
            for (int i = 0; i < 4; i++)
                s.CommitKill(new KillContext(null, 0, EnemyEnergyTier.I, 0, KillSource.Ambush));
            Assert.AreEqual(10, s.PreviewKillReward(10, Kill(10)));
        }

        [Test]
        public void WeaponUpgrade_ThenLuckyStep_Stack()
        {
            var s = With(So<WeaponUpgradeRelicSO>(), So<LuckyStepRelicSO>());
            for (int i = 0; i < 4; i++) s.CommitNodePowerEffect(Node("n" + i));
            Assert.AreEqual(200, s.PreviewItemValue(PowerValue.Additive(50), Weapon()).Delta);
        }

        [Test]
        public void BoomMaster_FlipsDamageSign()
        {
            Assert.AreEqual(30, With(So<BoomMasterRelicSO>()).PreviewBombDelta(-30));
            Assert.AreEqual(-30, new RelicRunState(10, 5).PreviewBombDelta(-30));
        }
    }
}
