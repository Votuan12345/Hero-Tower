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
    }
}
