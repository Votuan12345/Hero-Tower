using HeroTower.Relic;
using NUnit.Framework;

namespace HeroTower.Tests.Relic
{
    public class RelicFrameworkPhase3Tests
    {
        private class RoomMul : RelicRuntime, IRewardRoomPowerModifier
        {
            private readonly float _k;
            public RoomMul(float k) : base(null) { _k = k; }
            public PowerValue ModifyRewardRoomPower(PowerValue v, in RewardRoomContext c) => v.Scale(_k);
        }

        private class BombFlip : RelicRuntime, IBombValueModifier
        {
            public BombFlip() : base(null) { }
            public int ModifyBombDelta(int delta) => delta < 0 ? -delta : delta;
        }

        private class AllListener : RelicRuntime, IOnItemApplied, IOnNodePowerEffect, IOnNodeInteracted, IOnRevived
        {
            public int Calls;
            public AllListener() : base(null) { }
            public void OnItemApplied(in ItemAppliedContext c) => Calls++;
            public void OnNodePowerEffect(in NodeContext c) => Calls++;
            public void OnNodeInteracted(in NodeContext c) => Calls++;
            public void OnRevived() => Calls++;
        }

        private class IdleHalve : RelicRuntime, IOnIdleSettled
        {
            public IdleHalve() : base(null) { }
            public RelicPowerChange OnIdleSettled(in RelicActionContext c) => new(-(c.CurrentPower / 2));
        }

        private class Charged : RelicRuntime, IRelicChargedAction
        {
            public Charged() : base(null) { }
            public int Charges { get; private set; } = 1;
            public ChargedOutcome Resolve(int playerPower, int targetPower) => default;
            public void ConsumeCharge() => Charges = 0;
        }

        [Test]
        public void RewardRoomAndBombModifiers_RunInAcquisitionOrder()
        {
            var s = new RelicRunState(10, 5);
            s.TryAdd(new RoomMul(2f)); s.TryAdd(new RoomMul(1.5f)); s.TryAdd(new BombFlip());
            var ctx = new RewardRoomContext(null, false, 0);
            Assert.AreEqual(30, s.PreviewRewardRoomPower(PowerValue.Additive(10), ctx).Delta);
            Assert.AreEqual(3f, s.PreviewRewardRoomPower(PowerValue.Multiplier(1f), ctx).Factor, 1e-4f);
            Assert.AreEqual(25, s.PreviewBombDelta(-25));
        }

        [Test]
        public void NoRelics_PreviewsReturnBaseValue()
        {
            var s = new RelicRunState(10, 5);
            Assert.AreEqual(7, s.PreviewRewardRoomPower(PowerValue.Additive(7), default).Delta);
            Assert.AreEqual(-9, s.PreviewBombDelta(-9));
            Assert.AreEqual(0, s.NotifyIdleSettled(100));
            Assert.IsNull(s.FindPendingCharged());
            Assert.IsNull(s.FindActiveCountdown());
        }

        [Test]
        public void Commits_DispatchToListeners_AndResetClears()
        {
            var s = new RelicRunState(10, 5); var l = new AllListener(); s.TryAdd(l);
            s.CommitItemApplied(new ItemAppliedContext(null, -5, true));
            s.CommitNodePowerEffect(new NodeContext("A", 0));
            s.CommitNodeInteracted(new NodeContext("A", 0));
            s.NotifyRevived();
            Assert.AreEqual(4, l.Calls);
            s.Reset(); s.NotifyRevived();
            Assert.AreEqual(4, l.Calls);
        }

        [Test]
        public void IdleSettled_ChainsPowerBetweenRelics()
        {
            var s = new RelicRunState(10, 5);
            s.TryAdd(new IdleHalve()); s.TryAdd(new IdleHalve());
            Assert.AreEqual(-75, s.NotifyIdleSettled(100)); // 100 → 50 → 25
        }

        [Test]
        public void FindPendingCharged_SkipsSpentCharges()
        {
            var s = new RelicRunState(10, 5); var a = new Charged(); var b = new Charged();
            s.TryAdd(a); s.TryAdd(b);
            Assert.AreSame(a, s.FindPendingCharged());
            a.ConsumeCharge();
            Assert.AreSame(b, s.FindPendingCharged());
        }

        [Test]
        public void NodeContext_KeyIncludesPhase() =>
            Assert.AreNotEqual(new NodeContext("N1", 0).Key, new NodeContext("N1", 1).Key);
    }
}
