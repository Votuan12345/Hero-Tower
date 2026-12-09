using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Player;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Combat
{
    public class BowShotPlannerTests
    {
        private static AttackHitEvent Hit(BowShotMode mode, int count = 3) =>
            new() { shotMode = mode, multiShotCount = count, playTargetHurt = true };

        private static WeaponAttackStep BurstStep(bool hasFinal, AttackHitEvent normal, AttackHitEvent final = null) =>
            new()
            {
                animationName = "bow_attacks_3",
                hitEvents = new List<AttackHitEvent> { normal },
                hasFinalShot = hasFinal,
                finalShotHit = final
            };

        private static IReadOnlyList<BowStepShotPlan> Plans(WeaponAttackStep step, int releases)
        {
            var sequence = new WeaponAttackSequence { steps = new List<WeaponAttackStep> { step } };
            return BowShotPlanner.BuildStepPlans(null, sequence, AttackVariant.A,
                new[] { Vector3.right }, Vector3.zero, _ => releases);
        }

        [Test]
        public void CountStepHitSignals_BurstWithFinal()
        {
            var step = BurstStep(true, Hit(BowShotMode.ConvergingVolley, 3), Hit(BowShotMode.Single));
            Assert.AreEqual(13, BowShotPlanner.CountStepHitSignals(step, 5));
        }

        [Test]
        public void CountStepHitSignals_NoFinal()
        {
            Assert.AreEqual(1, BowShotPlanner.CountStepHitSignals(BurstStep(false, Hit(BowShotMode.Single)), 1));
            Assert.AreEqual(12, BowShotPlanner.CountStepHitSignals(BurstStep(false, Hit(BowShotMode.ConvergingVolley, 3)), 4));
        }

        [Test]
        public void CountStepHitSignals_SingleReleaseWithFinal_CountsFinalOnly()
        {
            var step = BurstStep(true, Hit(BowShotMode.ConvergingVolley, 3), Hit(BowShotMode.Single));
            Assert.AreEqual(1, BowShotPlanner.CountStepHitSignals(step, 1));
        }

        [Test]
        public void CountStepHitSignals_ZeroRelease_ReturnsZero()
        {
            var step = BurstStep(true, Hit(BowShotMode.ConvergingVolley, 3), Hit(BowShotMode.Single));
            Assert.AreEqual(0, BowShotPlanner.CountStepHitSignals(step, 0));
        }

        [Test]
        public void CountStepHitSignals_DelayTimedStep_UsesHitEvents()
        {
            var step = new WeaponAttackStep
            {
                delivery = BowStepDelivery.WorldTarget,
                hitEvents = new List<AttackHitEvent>()
            };
            for (var i = 0; i < 5; i++)
                step.hitEvents.Add(Hit(BowShotMode.Single));

            Assert.AreEqual(5, BowShotPlanner.CountStepHitSignals(step, 8));
        }

        [Test]
        public void Delivery_DefaultsToArrow()
        {
            Assert.AreEqual(BowStepDelivery.Arrow, new WeaponAttackStep().delivery);
            Assert.IsTrue(BowShotPlanner.ResolveUsesProjectileFlightTiming(new WeaponAttackStep()));
        }

        [Test]
        public void WorldTarget_DoesNotUseProjectileFlightTiming()
        {
            var step = new WeaponAttackStep { delivery = BowStepDelivery.WorldTarget };
            Assert.IsFalse(BowShotPlanner.ResolveUsesProjectileFlightTiming(step));
        }

        [Test]
        public void CastProjectile_ReleasesOnce_EvenWithoutAnimEvents()
        {
            var step = BurstStep(false, Hit(BowShotMode.Single));
            step.delivery = BowStepDelivery.CastProjectile;
            step.releaseDelay = 0.45f;

            Assert.AreEqual(1, BowShotPlanner.CountStepHitSignals(step, 0));
            var plan = Plans(step, 0)[0];
            Assert.AreEqual(1, plan.ReleaseCount);
            Assert.IsTrue(plan.UsesProjectileFlightTiming);
            Assert.AreEqual(BowStepDelivery.CastProjectile, plan.Delivery);
            Assert.AreEqual(0.45f, plan.ReleaseDelay, 1e-5f);
        }

        [Test]
        public void CastProjectile_IgnoresAnimReleaseEvents()
        {
            var step = BurstStep(false, Hit(BowShotMode.Single));
            step.delivery = BowStepDelivery.CastProjectile;

            Assert.AreEqual(1, BowShotPlanner.ResolveReleaseCount(step, 3));
            Assert.AreEqual(1, BowShotPlanner.CountStepHitSignals(step, 3));
            Assert.AreEqual(3, BowShotPlanner.ResolveReleaseCount(BurstStep(false, Hit(BowShotMode.Single)), 3));
        }

        [Test]
        public void CastProjectile_GroupPerEnemy_OneShotPerEnemy_OneHitSignal()
        {
            var step = BurstStep(false, Hit(BowShotMode.GroupPerEnemy));
            step.delivery = BowStepDelivery.CastProjectile;
            var sequence = new WeaponAttackSequence { steps = new List<WeaponAttackStep> { step } };
            var plan = BowShotPlanner.BuildStepPlans(null, sequence, AttackVariant.B,
                new[] { Vector3.right, Vector3.right * 2f }, Vector3.zero, _ => 0)[0];

            Assert.AreEqual(2, plan.Shots.Count);
            Assert.AreEqual(1, BowShotPlanner.CountStepHitSignals(step, 0));
        }

        [Test]
        public void ResolveFinal_NullHit_NoFinal()
        {
            var plan = Plans(BurstStep(true, Hit(BowShotMode.Single), null), 5)[0];
            Assert.IsNull(plan.FinalHitEvent);
            Assert.IsFalse(plan.IsFinalRelease(4));
        }

        [Test]
        public void FinalShotNotHurting_TreatedAsNoFinal()
        {
            var final = Hit(BowShotMode.Single);
            final.playTargetHurt = false;
            var step = BurstStep(true, Hit(BowShotMode.ConvergingVolley, 3), final);

            Assert.AreEqual(15, BowShotPlanner.CountStepHitSignals(step, 5));
            Assert.IsNull(Plans(step, 5)[0].FinalHitEvent);
        }

        [Test]
        public void BuildStepPlans_FinalPlan()
        {
            var plan = Plans(BurstStep(true, Hit(BowShotMode.ConvergingVolley, 3), Hit(BowShotMode.Single)), 5)[0];
            Assert.AreEqual(5, plan.ReleaseCount);
            Assert.IsTrue(plan.IsFinalRelease(4));
            Assert.IsFalse(plan.IsFinalRelease(3));
            Assert.AreEqual(1, plan.FinalShots.Count);
            Assert.AreEqual(3, plan.Shots.Count);
        }
    }
}
