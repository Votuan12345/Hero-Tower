using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Player;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Combat
{
    public class BowShotPlannerTests
    {
        private static readonly WeaponAttackSequence ProjectileSequence = new() { usesProjectileFlightTiming = true };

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
            var sequence = new WeaponAttackSequence { usesProjectileFlightTiming = true, steps = new List<WeaponAttackStep> { step } };
            return BowShotPlanner.BuildStepPlans(null, sequence, AttackVariant.A,
                new[] { Vector3.right }, Vector3.zero, _ => releases);
        }

        [Test]
        public void CountStepHitSignals_BurstWithFinal()
        {
            var step = BurstStep(true, Hit(BowShotMode.ConvergingVolley, 3), Hit(BowShotMode.Single));
            Assert.AreEqual(13, BowShotPlanner.CountStepHitSignals(step, ProjectileSequence, 5));
        }

        [Test]
        public void CountStepHitSignals_NoFinal()
        {
            Assert.AreEqual(1, BowShotPlanner.CountStepHitSignals(BurstStep(false, Hit(BowShotMode.Single)), ProjectileSequence, 1));
            Assert.AreEqual(12, BowShotPlanner.CountStepHitSignals(BurstStep(false, Hit(BowShotMode.ConvergingVolley, 3)), ProjectileSequence, 4));
        }

        [Test]
        public void CountStepHitSignals_SingleReleaseWithFinal_CountsFinalOnly()
        {
            var step = BurstStep(true, Hit(BowShotMode.ConvergingVolley, 3), Hit(BowShotMode.Single));
            Assert.AreEqual(1, BowShotPlanner.CountStepHitSignals(step, ProjectileSequence, 1));
        }

        [Test]
        public void CountStepHitSignals_ZeroRelease_ReturnsZero()
        {
            var step = BurstStep(true, Hit(BowShotMode.ConvergingVolley, 3), Hit(BowShotMode.Single));
            Assert.AreEqual(0, BowShotPlanner.CountStepHitSignals(step, ProjectileSequence, 0));
        }

        [Test]
        public void CountStepHitSignals_DelayTimedStep_UsesHitEvents()
        {
            var step = new WeaponAttackStep
            {
                overrideProjectileFlightTiming = true,
                projectileFlightTiming = false,
                hitEvents = new List<AttackHitEvent>()
            };
            for (var i = 0; i < 5; i++)
                step.hitEvents.Add(Hit(BowShotMode.Single));

            Assert.AreEqual(5, BowShotPlanner.CountStepHitSignals(step, ProjectileSequence, 8));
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

            Assert.AreEqual(15, BowShotPlanner.CountStepHitSignals(step, ProjectileSequence, 5));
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
