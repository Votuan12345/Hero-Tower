using System;
using System.Collections.Generic;
using System.Linq;
using HeroTower.Pet;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HeroTower.Tests.Pet
{
    public class PetTalentTests
    {
        private readonly List<Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private T So<T>() where T : PetDataSO
        {
            var so = ScriptableObject.CreateInstance<T>();
            _created.Add(so);
            return so;
        }

        [Test]
        public void Pick_ReturnsNearestByStraightDistance()
        {
            var positions = new[] { new Vector2(5, 0), new Vector2(1, 1), new Vector2(0, 3), new Vector2(2, 0) };

            var picked = MiniReaperTargeting.Pick(positions, Vector2.zero, 3, new System.Random(1));

            CollectionAssert.AreEquivalent(new[] { 1, 3, 2 }, picked);
        }

        [Test]
        public void Pick_FewerThanCount_ReturnsAll()
        {
            var positions = new[] { new Vector2(5, 0), new Vector2(1, 1) };

            var picked = MiniReaperTargeting.Pick(positions, Vector2.zero, 3, new System.Random(1));

            CollectionAssert.AreEquivalent(new[] { 0, 1 }, picked);
        }

        [Test]
        public void Pick_Empty_ReturnsEmpty()
        {
            var picked = MiniReaperTargeting.Pick(Array.Empty<Vector2>(), Vector2.zero, 3, new System.Random(1));

            Assert.AreEqual(0, picked.Count);
        }

        [Test]
        public void Pick_TieUsesRng()
        {
            var positions = new[] { new Vector2(1, 0), new Vector2(-1, 0) };
            var seen = new HashSet<int>();

            for (int seed = 0; seed < 20; seed++)
            {
                var picked = MiniReaperTargeting.Pick(positions, Vector2.zero, 1, new System.Random(seed));
                Assert.AreEqual(1, picked.Count);
                seen.Add(picked[0]);
            }

            CollectionAssert.AreEquivalent(new[] { 0, 1 }, seen);
        }

        [Test]
        public void Dragon_RingHitFraction_ByDistance()
        {
            Assert.AreEqual(0f, DragonMath.RingHitFraction(Vector2.zero, Vector2.zero, 10f), 1e-5f);
            Assert.AreEqual(0.5f, DragonMath.RingHitFraction(new Vector2(3f, 4f), Vector2.zero, 10f), 1e-5f);
            Assert.AreEqual(0.5f, DragonMath.RingHitFraction(new Vector2(-5f, 0f), Vector2.zero, 10f), 1e-5f);
            Assert.AreEqual(1f, DragonMath.RingHitFraction(new Vector2(15f, 0f), Vector2.zero, 10f), 1e-5f);
            Assert.AreEqual(0f, DragonMath.RingHitFraction(new Vector2(3f, 3f), Vector2.zero, 0f), 1e-5f);
        }

        [Test]
        public void Dragon_PulseAlpha_FadesAfterStart()
        {
            Assert.AreEqual(1f, DragonMath.PulseAlpha(0.3f, 0.5f), 1e-5f);
            Assert.AreEqual(1f, DragonMath.PulseAlpha(0.5f, 0.5f), 1e-5f);
            Assert.AreEqual(0.5f, DragonMath.PulseAlpha(0.75f, 0.5f), 1e-5f);
            Assert.AreEqual(0f, DragonMath.PulseAlpha(1f, 0.5f), 1e-5f);
            Assert.AreEqual(0f, DragonMath.PulseAlpha(1f, 1f), 1e-5f);
        }

        [Test]
        public void Dragon_FarthestIndex()
        {
            var points = new List<Vector2> { new(1f, 0f), new(-6f, 2f), new(4f, 0f) };
            Assert.AreEqual(1, DragonMath.FarthestIndex(points, Vector2.zero));
            Assert.AreEqual(-1, DragonMath.FarthestIndex(new List<Vector2>(), Vector2.zero));
        }

        [Test]
        public void Dragon_StandPoint_MirrorsWithFacing()
        {
            var hero = new Vector3(2f, 1f, 0f);
            Assert.AreEqual(new Vector3(3.5f, 3f, 0f), DragonMath.StandPoint(hero, true, new Vector2(1.5f, 2f)));
            Assert.AreEqual(new Vector3(0.5f, 3f, 0f), DragonMath.StandPoint(hero, false, new Vector2(1.5f, 2f)));
        }

        [Test]
        public void Knight_BonusPerKill_FromAsset()
        {
            var talent = So<KnightSlimePetSO>().CreateTalent() as IPetKillRewardBonus;

            Assert.IsNotNull(talent);
            Assert.AreEqual(1, talent.BonusPerKill);
        }

        [Test]
        public void Phoenix_OnceThenResetOnBeginRun()
        {
            var talent = So<RedPhoenixPetSO>().CreateTalent();
            var guard = (IPetDeathGuard)talent;

            Assert.IsTrue(guard.CanGuard);
            guard.Consume();
            Assert.IsFalse(guard.CanGuard);

            talent.BeginRun();
            Assert.IsTrue(guard.CanGuard);
        }

        [Test]
        public void Phoenix_HasReviveShow_OnlyWhenTalentsEnabled()
        {
            var so = So<RedPhoenixPetSO>();
            Assert.IsNotNull(new PetRun(so.CreateTalent(), true).GetReviveShow());
            Assert.IsNull(new PetRun(so.CreateTalent(), false).GetReviveShow());
        }

        [Test]
        public void Phoenix_LiftRisesThenDrops()
        {
            Assert.AreEqual(0f, PhoenixMath.LiftAt(0f, 2f), 1e-5f);
            Assert.AreEqual(2f, PhoenixMath.LiftAt(1f, 2f), 1e-5f);
            Assert.Greater(PhoenixMath.LiftAt(0.5f, 2f), 1f);
            Assert.AreEqual(2f, PhoenixMath.DropAt(0f, 2f), 1e-5f);
            Assert.AreEqual(0f, PhoenixMath.DropAt(1f, 2f), 1e-5f);
            Assert.Greater(PhoenixMath.DropAt(0.5f, 2f), 1f);
            Assert.AreEqual(2f, PhoenixMath.LiftAt(3f, 2f), 1e-5f);
        }

        [Test]
        public void Frost_FirstPhaseOnly_ReaperAndDragon_EveryPhase()
        {
            Assert.IsFalse(((IPetEnterTalent)So<FrostFoxPetSO>().CreateTalent()).RunsEveryPhase);
            Assert.IsTrue(((IPetEnterTalent)So<MiniReaperPetSO>().CreateTalent()).RunsEveryPhase);
            Assert.IsTrue(((IPetEnterTalent)So<DominanceDragonPetSO>().CreateTalent()).RunsEveryPhase);
        }

        [Test]
        public void EachSO_CreatesTalentWithExpectedHook()
        {
            Assert.IsInstanceOf<IPetKillRewardBonus>(So<KnightSlimePetSO>().CreateTalent());
            Assert.IsInstanceOf<IPetDeathGuard>(So<RedPhoenixPetSO>().CreateTalent());
            Assert.IsInstanceOf<IPetEnterTalent>(So<FrostFoxPetSO>().CreateTalent());
            Assert.IsInstanceOf<IPetEnterTalent>(So<MiniReaperPetSO>().CreateTalent());
            Assert.IsInstanceOf<IPetSneakShotGuard>(So<MushroomBuddyPetSO>().CreateTalent());
            Assert.IsInstanceOf<IPetEnterTalent>(So<DominanceDragonPetSO>().CreateTalent());
            Assert.IsInstanceOf<IPetTrapShooter>(So<IceScorpionPetSO>().CreateTalent());
            Assert.IsInstanceOf<IPetAmbushGuard>(So<LuckyCatPetSO>().CreateTalent());
        }

        [Test]
        public void EachSO_TalentKeepsData()
        {
            var so = So<FrostFoxPetSO>();

            Assert.AreSame(so, so.CreateTalent().Data);
        }

        [Test]
        public void FrostShieldScale_StartsAtStartScale() =>
            Assert.AreEqual(0.3f, FrostShieldScale.Evaluate(0f, 0.85f, 0.3f), 1e-4f);

        [Test]
        public void FrostShieldScale_Midway() =>
            Assert.AreEqual(0.65f, FrostShieldScale.Evaluate(0.425f, 0.85f, 0.3f), 1e-4f);

        [Test]
        public void FrostShieldScale_ClampsAtOne() =>
            Assert.AreEqual(1f, FrostShieldScale.Evaluate(2f, 0.85f, 0.3f), 1e-4f);

        [Test]
        public void FrostShieldCollapse_StartsFull() =>
            Assert.AreEqual(1f, FrostShieldScale.Collapse(0f, 0.25f), 1e-4f);

        [Test]
        public void FrostShieldCollapse_EaseIn_Midway() =>
            Assert.AreEqual(0.75f, FrostShieldScale.Collapse(0.125f, 0.25f), 1e-4f);

        [Test]
        public void FrostShieldCollapse_EndsAtZero() =>
            Assert.AreEqual(0f, FrostShieldScale.Collapse(1f, 0.25f), 1e-4f);

        [Test]
        public void FrostShieldCollapse_ZeroDuration_IsZero() =>
            Assert.AreEqual(0f, FrostShieldScale.Collapse(0f, 0f), 1e-4f);

        [Test]
        public void FrostShieldScale_ZeroDuration_IsOne() =>
            Assert.AreEqual(1f, FrostShieldScale.Evaluate(0f, 0f, 0.3f), 1e-4f);
    }
}
