using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Player;
using NUnit.Framework;

namespace HeroTower.Tests.Combat
{
    public class PlayerAttackPipelineTests
    {
        private static PlayerAttackPipeline NewPipeline() => new(null, null, 0.5f);

        private static AttackHitEvent Hit(bool hurt = true, BowShotMode mode = BowShotMode.Single, int count = 3) =>
            new() { playTargetHurt = hurt, shotMode = mode, multiShotCount = count };

        private static WeaponAttackSequence Sequence(bool projectileTiming, params WeaponAttackStep[] steps) =>
            new() { usesProjectileFlightTiming = projectileTiming, steps = new List<WeaponAttackStep>(steps) };

        private static WeaponAttackStep Step(string anim, params AttackHitEvent[] hits) =>
            new() { animationName = anim, hitEvents = new List<AttackHitEvent>(hits) };

        [Test]
        public void Variant_AlternatesStartingWithA()
        {
            var pipeline = NewPipeline();
            Assert.AreEqual(AttackVariant.A, pipeline.NextVariant(null));
            Assert.AreEqual(AttackVariant.B, pipeline.NextVariant(null));
            Assert.AreEqual(AttackVariant.A, pipeline.NextVariant(null));
        }

        [Test]
        public void Variant_ForcedDoesNotAdvanceCycle()
        {
            var pipeline = NewPipeline();
            pipeline.NextVariant(null);
            Assert.AreEqual(AttackVariant.C, pipeline.NextVariant(AttackVariant.C));
            Assert.AreEqual(AttackVariant.B, pipeline.NextVariant(null));
        }

        [Test]
        public void Variant_PeekDoesNotChangeState()
        {
            var pipeline = NewPipeline();
            Assert.AreEqual(AttackVariant.A, pipeline.PeekNextVariant(null));
            Assert.AreEqual(AttackVariant.A, pipeline.PeekNextVariant(null));
            Assert.AreEqual(AttackVariant.C, pipeline.PeekNextVariant(AttackVariant.C));
        }

        [Test]
        public void Variant_ResetReturnsToA()
        {
            var pipeline = NewPipeline();
            pipeline.NextVariant(null);
            pipeline.ResetVariant();
            Assert.AreEqual(AttackVariant.A, pipeline.NextVariant(null));
        }

        [Test]
        public void CountUpcoming_WithoutSpine_IsOne()
        {
            Assert.AreEqual(1, NewPipeline().CountUpcomingHitEvents(null, null));
        }

        [Test]
        public void CountHitEvents_NullOrEmpty_IsZero()
        {
            Assert.AreEqual(0, PlayerAttackPipeline.CountHitEvents(null, false, _ => 0));
            Assert.AreEqual(0, PlayerAttackPipeline.CountHitEvents(new WeaponAttackSequence { steps = null }, false, _ => 0));
        }

        [Test]
        public void CountHitEvents_Melee_CountsHurtAndNullHits()
        {
            var sequence = Sequence(false,
                Step("attack_a", Hit(), Hit(hurt: false), null),
                Step("attack_b", Hit()));

            Assert.AreEqual(3, PlayerAttackPipeline.CountHitEvents(sequence, false, _ => 0));
        }

        [Test]
        public void CountHitEvents_Melee_ConvergingVolleyCountsShots()
        {
            var sequence = Sequence(false, Step("attack_a", Hit(mode: BowShotMode.ConvergingVolley, count: 4)));
            Assert.AreEqual(4, PlayerAttackPipeline.CountHitEvents(sequence, false, _ => 0));
        }

        [Test]
        public void CountHitEvents_Bow_UsesArrowReleases()
        {
            var sequence = Sequence(true, Step("bow_attacks_3", Hit()), Step("bow_attacks_1", Hit()));
            var releases = new Dictionary<string, int> { ["bow_attacks_3"] = 3, ["bow_attacks_1"] = 1 };

            Assert.AreEqual(4, PlayerAttackPipeline.CountHitEvents(sequence, true, anim => releases[anim]));
        }
    }
}
