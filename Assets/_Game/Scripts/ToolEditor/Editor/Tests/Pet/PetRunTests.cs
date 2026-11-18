using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Pet;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Pet
{
    public class PetRunTests
    {
        private class FakePetSO : PetDataSO
        {
            public override PetTalent CreateTalent() => new FakeTalent(this);
        }

        private class FakeTalent : PetTalent, IPetEnterTalent, IPetKillRewardBonus, IPetDeathGuard,
            IPetSneakShotGuard, IPetTrapShooter, IPetAmbushGuard
        {
            private bool _guardUsed;

            public FakeTalent(PetDataSO data) : base(data) { }

            public bool RunsEveryPhase { get; set; }
            public int BonusPerKill { get; set; } = 1;
            public bool CanGuard => !_guardUsed;
            public void Consume() => _guardUsed = true;
            public override void BeginRun() => _guardUsed = false;

            public UniTask RunAsync(PetEnterContext ctx, IPetActor actor, CancellationToken ct) => UniTask.CompletedTask;
        }

        private FakePetSO _so;

        [SetUp]
        public void SetUp() => _so = ScriptableObject.CreateInstance<FakePetSO>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_so);

        private FakeTalent NewTalent(bool everyPhase = false) => new(_so) { RunsEveryPhase = everyPhase };

        private static void AssertAllOff(PetRun run)
        {
            Assert.AreEqual(0, run.KillRewardBonus(3));
            Assert.IsFalse(run.BlocksSneakShot);
            Assert.IsFalse(run.ShootsTraps);
            Assert.IsFalse(run.GuardsAmbush);
            Assert.IsFalse(run.TryConsumeDeathGuard());
            Assert.IsNull(run.GetEnterTalent(true));
            Assert.IsNull(run.GetEnterTalent(false));
        }

        [Test]
        public void None_AllHooksOff() => AssertAllOff(PetRun.None);

        [Test]
        public void TalentsDisabled_AllHooksOff() => AssertAllOff(new PetRun(NewTalent(true), false));

        [Test]
        public void TalentsEnabled_PassiveHooksOn()
        {
            var run = new PetRun(NewTalent(), true);

            Assert.IsTrue(run.BlocksSneakShot);
            Assert.IsTrue(run.ShootsTraps);
            Assert.IsTrue(run.GuardsAmbush);
        }

        [Test]
        public void KillBonus_MultipliesByCount()
        {
            var run = new PetRun(NewTalent(), true);

            Assert.AreEqual(3, run.KillRewardBonus(3));
            Assert.AreEqual(0, run.KillRewardBonus(0));
        }

        [Test]
        public void NoPet_KillBonusZero() => Assert.AreEqual(0, PetRun.None.KillRewardBonus(1));

        [Test]
        public void KnightSlime_BonusOnePerKill()
        {
            var so = ScriptableObject.CreateInstance<KnightSlimePetSO>();
            try
            {
                var run = new PetRun(so.CreateTalent(), true);

                Assert.AreEqual(1, run.KillRewardBonus(1));
                Assert.AreEqual(2, run.KillRewardBonus(2));
            }
            finally
            {
                Object.DestroyImmediate(so);
            }
        }

        [Test]
        public void DeathGuard_OncePerRun()
        {
            var run = new PetRun(NewTalent(), true);

            Assert.IsTrue(run.TryConsumeDeathGuard());
            Assert.IsFalse(run.TryConsumeDeathGuard());
        }

        [Test]
        public void BeginRun_ResetsDeathGuard()
        {
            var talent = NewTalent();
            new PetRun(talent, true).TryConsumeDeathGuard();

            var next = new PetRun(talent, true);

            Assert.IsTrue(next.TryConsumeDeathGuard());
        }

        [Test]
        public void NewPhase_DoesNotResetDeathGuard()
        {
            var run = new PetRun(NewTalent(true), true);
            run.TryConsumeDeathGuard();

            run.GetEnterTalent(false);

            Assert.IsFalse(run.TryConsumeDeathGuard());
        }

        [Test]
        public void EnterTalent_FirstPhaseOnly()
        {
            var run = new PetRun(NewTalent(everyPhase: false), true);

            Assert.IsNotNull(run.GetEnterTalent(true));
            Assert.IsNull(run.GetEnterTalent(false));
        }

        [Test]
        public void EnterTalent_EveryPhase()
        {
            var run = new PetRun(NewTalent(everyPhase: true), true);

            Assert.IsNotNull(run.GetEnterTalent(true));
            Assert.IsNotNull(run.GetEnterTalent(false));
        }
    }
}
