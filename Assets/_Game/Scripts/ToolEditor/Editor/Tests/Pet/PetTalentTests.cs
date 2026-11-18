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
        public void ReducePower_FloorsAtOne()
        {
            Assert.AreEqual(1, DragonMath.ReducePower(3, 5));
            Assert.AreEqual(5, DragonMath.ReducePower(10, 5));
            Assert.AreEqual(1, DragonMath.ReducePower(1, 5));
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
    }
}
