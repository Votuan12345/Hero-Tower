using HeroTower.Relic;
using HeroTower.Shared;
using NUnit.Framework;

namespace HeroTower.Tests.Relic
{
    public class RelicRunStatePipelineTests
    {
        private class MulRelic : RelicRuntime, IKillRewardModifier
        {
            private readonly float _k;
            public MulRelic(float k) : base(null) { _k = k; }
            public int ModifyKillReward(int v, in KillContext c) => RelicMath.Scale(v, _k);
        }

        private class AddRelic : RelicRuntime, IKillRewardModifier
        {
            private readonly int _a;
            public AddRelic(int a) : base(null) { _a = a; }
            public int ModifyKillReward(int v, in KillContext c) => v + _a;
        }

        private class CountingListener : RelicRuntime, IOnEnemyKilled, IOnPhaseEntered
        {
            public int Kills, Phases;
            public CountingListener() : base(null) { }
            public void OnEnemyKilled(in KillContext c) => Kills++;
            public void OnPhaseEntered(int p) => Phases++;
        }

        private static KillContext Kill(int reward) =>
            new KillContext(null, reward, EnemyEnergyTier.I, 0, KillSource.Combat);

        [Test]
        public void Pipeline_RunsInAcquisitionOrder()
        {
            var a = new RelicRunState(10, 5); a.TryAdd(new MulRelic(2f)); a.TryAdd(new AddRelic(10));
            var b = new RelicRunState(10, 5); b.TryAdd(new AddRelic(10)); b.TryAdd(new MulRelic(2f));
            Assert.AreEqual(20, a.PreviewKillReward(5, Kill(5)));
            Assert.AreEqual(30, b.PreviewKillReward(5, Kill(5)));
        }

        [Test]
        public void Pipeline_RoundsEachStep_GdExample()
        {
            var s = new RelicRunState(10, 5); s.TryAdd(new MulRelic(2f)); s.TryAdd(new MulRelic(1.5f));
            Assert.AreEqual(375, s.PreviewKillReward(125, Kill(125)));
        }

        [Test]
        public void NoRelic_ReturnsBase() => Assert.AreEqual(7, new RelicRunState(10, 5).PreviewKillReward(7, Kill(7)));

        [Test]
        public void CommitAndPhase_DispatchToListeners_PreviewDoesNot()
        {
            var s = new RelicRunState(10, 5); var l = new CountingListener(); s.TryAdd(l);
            s.PreviewKillReward(5, Kill(5)); s.PreviewKillReward(5, Kill(5));
            Assert.AreEqual(0, l.Kills);
            s.CommitKill(Kill(5)); s.NotifyPhaseEntered(0);
            Assert.AreEqual(1, l.Kills); Assert.AreEqual(1, l.Phases);
        }

        [Test]
        public void TryAdd_RejectsBeyondMaxRelics_AndNull()
        {
            var s = new RelicRunState(10, 2);
            Assert.IsTrue(s.TryAdd(new AddRelic(1))); Assert.IsTrue(s.TryAdd(new AddRelic(2)));
            Assert.IsFalse(s.TryAdd(new AddRelic(3))); Assert.IsFalse(s.TryAdd(null));
            Assert.AreEqual(2, s.OwnedCount);
        }

        [Test]
        public void ZeroRewardKill_SkipsModifiersAndListeners()
        {
            var s = new RelicRunState(10, 5); var l = new CountingListener();
            s.TryAdd(new AddRelic(10)); s.TryAdd(l);
            var ambush = new KillContext(null, 0, EnemyEnergyTier.II, 0, KillSource.Ambush);
            Assert.AreEqual(0, s.PreviewKillReward(0, ambush));
            s.CommitKill(ambush);
            Assert.AreEqual(0, l.Kills);
        }

        [Test]
        public void Reset_ClearsOwned()
        {
            var s = new RelicRunState(10, 5); s.TryAdd(new AddRelic(1)); s.Reset();
            Assert.AreEqual(0, s.OwnedCount); Assert.AreEqual(3, s.PreviewKillReward(3, Kill(3)));
        }
    }
}
