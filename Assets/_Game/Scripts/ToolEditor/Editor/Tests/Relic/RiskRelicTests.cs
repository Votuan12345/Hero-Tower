using HeroTower.Relic;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Relic
{
    public class RiskRelicTests
    {
        private static T So<T>() where T : RelicDataSO => ScriptableObject.CreateInstance<T>();

        private static (RelicRunState s, ForbiddenPowerRelic r) Forbidden(int power, out int borrowed)
        {
            var s = new RelicRunState(10, 5);
            var r = (ForbiddenPowerRelic)So<ForbiddenPowerRelicSO>().CreateRuntime();
            s.TryAdd(r);
            borrowed = r.Apply(new RelicActionContext(power)).Delta;
            return (s, r);
        }

        private static void Interact(RelicRunState s, string id, int phase = 0) =>
            s.CommitNodeInteracted(new NodeContext(id, phase));

        [Test]
        public void Forbidden_Borrows_CountsDistinctNodes_RepaysAtIdle()
        {
            var (s, r) = Forbidden(100, out int borrowed);
            Assert.AreEqual(100, borrowed);
            Assert.IsTrue(r.IsCountdownActive);

            Interact(s, "a"); Interact(s, "a"); Interact(s, "b");
            Assert.AreEqual(3, r.CountdownRemaining);
            Assert.AreEqual(0, s.NotifyIdleSettled(200), "chưa đủ 5 node");

            Interact(s, "c"); Interact(s, "d"); Interact(s, "e");
            Assert.AreEqual(0, r.CountdownRemaining);
            Assert.AreEqual(-300, s.NotifyIdleSettled(450)); // P = 450 − 100×3 = 150
            Assert.IsFalse(r.IsCountdownActive);
            Assert.AreEqual(0, s.NotifyIdleSettled(150), "chỉ trả 1 lần");
        }

        [Test]
        public void Forbidden_DebtNeverDropsBelowOne()
        {
            var (s, _) = Forbidden(100, out _);
            foreach (var id in new[] { "a", "b", "c", "d", "e" }) Interact(s, id);
            Assert.AreEqual(-79, s.NotifyIdleSettled(80)); // còn 1
        }

        [Test]
        public void Forbidden_SameNodeIdDifferentPhase_CountsTwice()
        {
            var (s, r) = Forbidden(10, out _);
            Interact(s, "n1", 0); Interact(s, "n1", 1);
            Assert.AreEqual(3, r.CountdownRemaining);
        }

        [Test]
        public void Forbidden_RevivedAfterFifthNode_ResetsWithoutDebt()
        {
            var (s, r) = Forbidden(10, out _);
            foreach (var id in new[] { "a", "b", "c", "d", "e" }) Interact(s, id);
            s.NotifyRevived();
            Assert.AreEqual(5, r.CountdownRemaining);
            Assert.AreEqual(0, s.NotifyIdleSettled(20));

            Interact(s, "a");
            Assert.AreEqual(4, r.CountdownRemaining, "node đã đếm trước revive được đếm lại");
        }

        [TestCase(100, -20)] [TestCase(1, 0)] [TestCase(237, -47)]
        public void PowerSacrifice_Apply_Cost(int p, int delta)
        {
            var r = (IRelicInstantEffect)So<PowerSacrificeRelicSO>().CreateRuntime();
            Assert.AreEqual(delta, r.Apply(new RelicActionContext(p)).Delta);
        }

        [TestCase(31, 16)] [TestCase(1, 1)] [TestCase(9, 5)]
        public void PowerSacrifice_EnemyPower_HalvedMinOne(int before, int after) =>
            Assert.AreEqual(after, ((IRelicEnemyPowerEffect)So<PowerSacrificeRelicSO>().CreateRuntime()).ModifyEnemyPower(before));

        [Test]
        public void PowerSacrifice_IsNotCharged()
        {
            var s = new RelicRunState(10, 5);
            var r = So<PowerSacrificeRelicSO>().CreateRuntime();
            s.TryAdd(r);
            Assert.IsNotInstanceOf<IRelicChargedAction>(r);
            Assert.IsNull(s.FindPendingCharged());
        }

        [Test]
        public void LastResort_HalfCost_Kills_ChargeConsumedOnce()
        {
            var r = (IRelicChargedAction)So<LastResortRelicSO>().CreateRuntime();
            Assert.AreEqual(1, r.Charges);

            var o = r.Resolve(101, 50);
            Assert.AreEqual(51, o.PlayerCost);
            Assert.IsTrue(o.KillsTarget);
            Assert.AreEqual(1, r.Charges, "Resolve thuần");

            r.ConsumeCharge();
            Assert.AreEqual(0, r.Charges);
        }

        // Clamp Power ≥ 1 sau cost nằm ở RelicManager.RunLastResortAsync (quyết định P1).
        [Test]
        public void LastResort_PowerOne_CostOne() =>
            Assert.AreEqual(1, ((IRelicChargedAction)So<LastResortRelicSO>().CreateRuntime()).Resolve(1, 5).PlayerCost);
    }
}
