using HeroTower.Relic;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Relic
{
    // {N} trong mô tả = số đếm live (Power Growth / Power Master / Forbidden Power).
    public class RelicDescriptionCounterTests
    {
        private static KillContext Kill(int r) => new KillContext(null, r, EnemyEnergyTier.I, 0, KillSource.Combat);

        private static T So<T>(string description = null) where T : RelicDataSO
        {
            var so = ScriptableObject.CreateInstance<T>();
            so.description = description;
            return so;
        }

        private static int Counter(RelicRuntime r) => ((IRelicDescriptionCounter)r).DescriptionCounter;

        [Test]
        public void ApplyCounter_ReplacesN_OrKeepsTextWhenNoCounter()
        {
            Assert.AreEqual("Next 4 kills", RelicDataSO.ApplyCounter("Next {N} kills", 4));
            Assert.AreEqual("Next {N} kills", RelicDataSO.ApplyCounter("Next {N} kills", -1));
            Assert.IsNull(RelicDataSO.ApplyCounter(null, 3));
        }

        [Test]
        public void CardAndBookDescription_UseInitialCounter()
        {
            Assert.AreEqual("Next 5 kills", So<PowerGrowthRelicSO>("Next {N} kills").FormatCardDescription(100));
            Assert.AreEqual("First 3 kills", So<PowerMasterRelicSO>("First {N} kills").FormatBookDescription());
            Assert.AreEqual("Double (+100). Repay after 5 node.",
                So<ForbiddenPowerRelicSO>("Double (+{X}). Repay after {N} node.").FormatCardDescription(100));
            Assert.AreEqual(-1, So<PowerBoostRelicSO>().InitialCounter);
        }

        [Test]
        public void PowerGrowth_CountsDownKills_StopsAtZero()
        {
            var s = new RelicRunState(10, 5);
            var r = So<PowerGrowthRelicSO>().CreateRuntime();
            s.TryAdd(r);
            Assert.AreEqual(5, Counter(r));

            s.CommitKill(Kill(10)); s.CommitKill(Kill(10));
            Assert.AreEqual(3, Counter(r));

            for (int i = 0; i < 5; i++) s.CommitKill(Kill(10));
            Assert.AreEqual(0, Counter(r));
        }

        [Test]
        public void PowerMaster_CountsDownPerPhase_ResetsOnPhase()
        {
            var s = new RelicRunState(10, 5);
            var r = So<PowerMasterRelicSO>().CreateRuntime();
            s.TryAdd(r);
            Assert.AreEqual(3, Counter(r));

            for (int i = 0; i < 4; i++) s.CommitKill(Kill(10));
            Assert.AreEqual(0, Counter(r));

            s.NotifyPhaseEntered(1);
            Assert.AreEqual(3, Counter(r));
        }

        [Test]
        public void ForbiddenPower_CountsRemainingNodes_ZeroAfterRepay()
        {
            var s = new RelicRunState(10, 5);
            var r = (ForbiddenPowerRelic)So<ForbiddenPowerRelicSO>().CreateRuntime();
            s.TryAdd(r);
            r.Apply(new RelicActionContext(100));
            Assert.AreEqual(5, Counter(r));

            foreach (var id in new[] { "a", "b" }) s.CommitNodeInteracted(new NodeContext(id, 0));
            Assert.AreEqual(3, Counter(r));

            foreach (var id in new[] { "c", "d", "e" }) s.CommitNodeInteracted(new NodeContext(id, 0));
            s.NotifyIdleSettled(500);
            Assert.AreEqual(0, Counter(r));
        }
    }
}
