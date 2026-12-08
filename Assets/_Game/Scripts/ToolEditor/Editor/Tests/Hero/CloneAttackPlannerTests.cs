using System.Collections.Generic;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Hero;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Hero
{
    public class CloneAttackPlannerTests
    {
        private readonly List<Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private static readonly Dictionary<string, float> Durations = new()
        {
            { "s1", 1f },
            { "s2", 2f },
        };

        private static float Duration(string anim) => Durations.TryGetValue(anim, out var d) ? d : -1f;

        private static AttackHitEvent Hit(float delay, bool hurt = true) =>
            new() { delay = delay, playTargetHurt = hurt, feelType = CombatFeelSequenceType.Combo };

        private WeaponDataSO Weapon(params WeaponAttackStep[] steps)
        {
            var w = ScriptableObject.CreateInstance<WeaponDataSO>();
            _created.Add(w);
            w.attackB = new WeaponAttackSequence { steps = new List<WeaponAttackStep>(steps) };
            return w;
        }

        private static WeaponAttackStep Step(string anim, params AttackHitEvent[] hits) =>
            new() { animationName = anim, hitEvents = new List<AttackHitEvent>(hits) };

        private CloneAttackConfigSO Config(float animSpeed, params CloneAttackEntry[] entries)
        {
            var c = ScriptableObject.CreateInstance<CloneAttackConfigSO>();
            _created.Add(c);
            c.animSpeed = animSpeed;
            c.clones = new List<CloneAttackEntry>(entries);
            return c;
        }

        private static CloneAttackEntry Entry(WeaponDataSO w, CloneHitMode mode = CloneHitMode.MainOnly, float appear = 0.6f) =>
            new() { attackWeapon = w, attackVariant = AttackVariant.B, appearDelay = appear, hitMode = mode };

        private WeaponDataSO TwoStepWeapon() =>
            Weapon(Step("s1", Hit(0.5f)), Step("s2", Hit(1.5f), Hit(1.9f, hurt: false)));

        [Test]
        public void Build_MainOnly_PicksLatestHurtHitAcrossSteps()
        {
            var plans = CloneAttackPlanner.Build(Config(1f, Entry(TwoStepWeapon())), Duration);

            Assert.AreEqual(1, plans.Count);
            Assert.AreEqual(1, plans[0].Hits.Count);
            Assert.AreEqual(3.1f, plans[0].Hits[0].delay, 1e-4f);
            Assert.AreEqual(0.6f, plans[0].AppearTime, 1e-4f);
            Assert.AreEqual(2, plans[0].Steps.Count);
            Assert.AreEqual(1.6f, plans[0].Steps[1].StartTime, 1e-4f);
            Assert.AreEqual(3.6f, plans[0].EndTime, 1e-4f);
        }

        [Test]
        public void Build_All_TakesEveryHurtHit()
        {
            var plans = CloneAttackPlanner.Build(Config(1f, Entry(TwoStepWeapon(), CloneHitMode.All)), Duration);
            Assert.AreEqual(2, plans[0].Hits.Count);
            Assert.AreEqual(1.1f, plans[0].Hits[0].delay, 1e-4f);
        }

        [Test]
        public void Build_None_NoHits()
        {
            var plans = CloneAttackPlanner.Build(Config(1f, Entry(TwoStepWeapon(), CloneHitMode.None)), Duration);
            Assert.AreEqual(0, plans[0].Hits.Count);
        }

        [Test]
        public void Build_AnimSpeed2_HalvesOffsets()
        {
            var plans = CloneAttackPlanner.Build(Config(2f, Entry(TwoStepWeapon())), Duration);
            Assert.AreEqual(0.6f + 2.5f / 2f, plans[0].Hits[0].delay, 1e-4f);
            Assert.AreEqual(0.6f + 3f / 2f, plans[0].EndTime, 1e-4f);
        }

        [Test]
        public void Build_OverrideFeel_CopiesAndLeavesSourceUntouched()
        {
            var weapon = TwoStepWeapon();
            var source = weapon.attackB.steps[1].hitEvents[0];
            var entry = Entry(weapon);
            entry.overrideFeel = true;
            entry.feelType = CombatFeelSequenceType.HeavySlam;

            var plans = CloneAttackPlanner.Build(Config(1f, entry), Duration);

            Assert.AreNotSame(source, plans[0].Hits[0]);
            Assert.AreEqual(CombatFeelSequenceType.HeavySlam, plans[0].Hits[0].feelType);
            Assert.AreEqual(CombatFeelSequenceType.Combo, source.feelType);
            Assert.AreEqual(1.5f, source.delay, 1e-4f);
        }

        [Test]
        public void Build_MissingAnim_SkipsStepAndItsHits()
        {
            var weapon = Weapon(Step("s1", Hit(0.5f)), Step("missing", Hit(0.2f)));
            var plans = CloneAttackPlanner.Build(Config(1f, Entry(weapon)), Duration);

            Assert.AreEqual(1, plans[0].Steps.Count);
            Assert.AreEqual(1, plans[0].Hits.Count);
            Assert.AreEqual(1.1f, plans[0].Hits[0].delay, 1e-4f);
        }

        [Test]
        public void Build_NullConfigOrWeapon_Empty()
        {
            Assert.AreEqual(0, CloneAttackPlanner.Build(null, Duration).Count);
            Assert.AreEqual(0, CloneAttackPlanner.Build(Config(1f, Entry(null)), Duration).Count);
        }

        [Test]
        public void CountHits_SumsPlans()
        {
            var w = TwoStepWeapon();
            var plans = CloneAttackPlanner.Build(
                Config(1f, Entry(w), Entry(w, CloneHitMode.All), Entry(w, CloneHitMode.None)), Duration);
            Assert.AreEqual(3, CloneAttackPlanner.CountHits(plans));
        }
    }
}
