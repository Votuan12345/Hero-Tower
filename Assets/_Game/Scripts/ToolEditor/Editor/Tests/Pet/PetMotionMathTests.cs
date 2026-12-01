using HeroTower.Pet;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Pet
{
    public class PetMotionMathTests
    {
        private static readonly float[] Land = { 0.8f };

        [Test]
        public void StepClock_CrossesLanding() => Assert.AreEqual(1, PetStepClock.CountCrossed(0.75f, 0.82f, 0.9f, Land));

        [Test]
        public void StepClock_BeforeLanding_None() => Assert.AreEqual(0, PetStepClock.CountCrossed(0.5f, 0.7f, 0.9f, Land));

        [Test]
        public void StepClock_ExactlyOnPrev_NotCountedAgain() => Assert.AreEqual(0, PetStepClock.CountCrossed(0.8f, 0.85f, 0.9f, Land));

        [Test]
        public void StepClock_WrapAround_CountsTail() => Assert.AreEqual(1, PetStepClock.CountCrossed(0.78f, 0.05f, 0.9f, Land));

        [Test]
        public void StepClock_WrapAround_CountsHead() =>
            Assert.AreEqual(1, PetStepClock.CountCrossed(0.85f, 0.15f, 0.9f, new[] { 0.1f }));

        [Test]
        public void StepClock_NoTimes_None() => Assert.AreEqual(0, PetStepClock.CountCrossed(0f, 0.5f, 0.9f, null));

        [Test]
        public void Arc_Endpoints()
        {
            var from = new Vector3(0f, 0f, 0f);
            var to = new Vector3(4f, 0f, 0f);
            Assert.AreEqual(from, PetArc.Evaluate(from, to, 2f, 0f));
            Assert.AreEqual(to, PetArc.Evaluate(from, to, 2f, 1f));
        }

        [Test]
        public void Arc_MidpointRaisedByHalfHeight()
        {
            var mid = PetArc.Evaluate(Vector3.zero, new Vector3(4f, 0f, 0f), 2f, 0.5f);
            Assert.AreEqual(2f, mid.x, 1e-4f);
            Assert.AreEqual(1f, mid.y, 1e-4f);
        }

        [Test]
        public void FlightTime_SpeedBased() => Assert.AreEqual(0.5f, PetArc.FlightTime(7f, 14f, 0.9f), 1e-4f);

        [Test]
        public void FlightTime_CappedForFarTargets() => Assert.AreEqual(0.9f, PetArc.FlightTime(30f, 14f, 0.9f), 1e-4f);

        [Test]
        public void GuardSide_SingleRight_ReturnsPlus() => Assert.AreEqual(1f, MushroomGuardMath.GuardSide(0f, new[] { 3f }, -1f));

        [Test]
        public void GuardSide_SingleLeft_ReturnsMinus() => Assert.AreEqual(-1f, MushroomGuardMath.GuardSide(0f, new[] { -2f }, 1f));

        [Test]
        public void GuardSide_BothSides_PicksNearest() =>
            Assert.AreEqual(1f, MushroomGuardMath.GuardSide(0f, new[] { -4f, 2.5f }, -1f));

        [Test]
        public void GuardSide_Empty_UsesFallback() => Assert.AreEqual(-1f, MushroomGuardMath.GuardSide(0f, new float[0], -1f));

        [Test]
        public void ReaperStand_PlayerRight_StandsRightAbove()
        {
            var p = ReaperMath.StandPoint(new Vector3(2f, 1f, 0f), 10f, 0.4f, 1.2f, 1f);
            Assert.AreEqual(3.6f, p.x, 1e-4f);
            Assert.AreEqual(2f, p.y, 1e-4f);
        }

        [Test]
        public void ReaperStand_PlayerLeft_StandsLeft() =>
            Assert.AreEqual(0.4f, ReaperMath.StandPoint(new Vector3(2f, 0f, 0f), -5f, 0.4f, 1.2f, 0f).x, 1e-4f);

        [Test]
        public void ReaperStand_NegativeStopOffset_Clamped() =>
            Assert.AreEqual(3.2f, ReaperMath.StandPoint(new Vector3(2f, 0f, 0f), 5f, -1f, 1.2f, 0f).x, 1e-4f);

        [Test]
        public void ReaperOrbit_SpreadsEvenly()
        {
            var first = ReaperMath.OrbitOffset(0, 2, 0f, 1f, 4f);
            var second = ReaperMath.OrbitOffset(1, 2, 0f, 1f, 4f);
            Assert.AreEqual(1f, first.x, 1e-4f);
            Assert.AreEqual(-1f, second.x, 1e-4f);
            Assert.AreEqual(0f, second.y, 1e-4f);
        }

        [Test]
        public void ReaperOrbit_FlattenedEllipse() =>
            Assert.AreEqual(0.5f, ReaperMath.OrbitOffset(0, 1, Mathf.PI / 2f, 1f, 1f).y, 1e-4f);

        [Test]
        public void GuardSpot_OffsetsBySide()
        {
            var spot = MushroomGuardMath.GuardSpot(new Vector3(1f, 2f, 0f), -1f, 1.8f);
            Assert.AreEqual(-0.8f, spot.x, 1e-4f);
            Assert.AreEqual(2f, spot.y, 1e-4f);
        }

        [Test]
        public void ArcLift_MatchesEvaluateBump()
        {
            var from = new Vector3(0f, 1f, 0f);
            var to = new Vector3(4f, 3f, 0f);
            float straight = Vector3.Lerp(from, to, 0.3f).y;
            Assert.AreEqual(PetArc.Evaluate(from, to, 1.5f, 0.3f).y - straight, PetArc.Lift(1.5f, 0.3f), 1e-4f);
            Assert.AreEqual(0f, PetArc.Lift(1.5f, 1f), 1e-4f);
        }

        [Test]
        public void ShadowFade_NormalHeight_Full() => Assert.AreEqual(0f, PetShadowMath.Fade(0f, 4f), 1e-4f);

        [Test]
        public void ShadowFade_Lower_ClampsToFull() => Assert.AreEqual(0f, PetShadowMath.Fade(-0.8f, 4f), 1e-4f);

        [Test]
        public void ShadowFade_Partial() => Assert.AreEqual(0.5f, PetShadowMath.Fade(2f, 4f), 1e-4f);

        [Test]
        public void ShadowFade_High_ClampsToMin() => Assert.AreEqual(1f, PetShadowMath.Fade(10f, 4f), 1e-4f);
    }
}
