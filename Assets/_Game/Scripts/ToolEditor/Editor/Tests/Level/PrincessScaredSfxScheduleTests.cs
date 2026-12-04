using System;
using HeroTower.Entities;
using NUnit.Framework;

namespace HeroTower.Tests.Level
{
    public class PrincessScaredSfxScheduleTests
    {
        private static PrincessScaredSfxSchedule Create(Func<float, float, float> random = null) =>
            new(random ?? ((min, _) => min));

        private static PrincessScaredSfxSchedule Armed(float min = 15f, float max = 20f, Func<float, float, float> random = null)
        {
            var s = Create(random);
            s.Arm(min, max);
            return s;
        }

        [Test]
        public void Ctor_NullRandom_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new PrincessScaredSfxSchedule(null));
        }

        [Test]
        public void NotArmed_NeverPlays()
        {
            var s = Create();
            Assert.IsFalse(s.IsActive);
            Assert.IsFalse(s.Tick(1000f, true));
        }

        [Test]
        public void Arm_PlaysExactlyWhenIntervalElapsed()
        {
            var s = Armed();
            Assert.IsFalse(s.Tick(14.75f, true));
            Assert.IsTrue(s.Tick(0.25f, true));
        }

        [Test]
        public void Arm_UsesRandomInRange()
        {
            float gotMin = -1f, gotMax = -1f;
            var s = Armed(15f, 20f, (min, max) => { gotMin = min; gotMax = max; return 17.5f; });
            Assert.AreEqual(15f, gotMin);
            Assert.AreEqual(20f, gotMax);
            Assert.AreEqual(17.5f, s.Remaining, 1e-4f);
        }

        [Test]
        public void RandomOutOfRange_IsClamped()
        {
            Assert.AreEqual(20f, Armed(15f, 20f, (_, _) => 999f).Remaining, 1e-4f);
            Assert.AreEqual(15f, Armed(15f, 20f, (_, _) => -5f).Remaining, 1e-4f);
            Assert.AreEqual(15f, Armed(15f, 20f, (_, _) => float.NaN).Remaining, 1e-4f);
        }

        [Test]
        public void AfterPlay_NewIntervalStarts()
        {
            var s = Armed();
            Assert.IsTrue(s.Tick(15f, true));
            Assert.IsFalse(s.Tick(14f, true));
            Assert.IsTrue(s.Tick(1f, true));
        }

        [Test]
        public void HugeDeltaTime_PlaysOnlyOnce_NoBurst()
        {
            var s = Armed();
            Assert.IsTrue(s.Tick(100f, true));
            Assert.AreEqual(15f, s.Remaining, 1e-4f);
            Assert.IsFalse(s.Tick(1f, true));
        }

        [Test]
        public void ZeroOrNegativeOrNaNDelta_DoesNotAdvance()
        {
            var s = Armed();
            Assert.IsFalse(s.Tick(0f, true));
            Assert.IsFalse(s.Tick(-5f, true));
            Assert.IsFalse(s.Tick(float.NaN, true));
            Assert.AreEqual(15f, s.Remaining, 1e-4f);
        }

        [Test]
        public void CannotPlay_FreezesCountdown_ResumesLater()
        {
            var s = Armed();
            Assert.IsFalse(s.Tick(10f, true));
            Assert.IsFalse(s.Tick(100f, false));
            Assert.AreEqual(5f, s.Remaining, 1e-4f);
            Assert.IsTrue(s.Tick(5f, true));
        }

        [Test]
        public void Stop_NeverPlaysAgain()
        {
            var s = Armed();
            s.Tick(14f, true);
            s.Stop();
            Assert.IsFalse(s.IsActive);
            Assert.IsFalse(s.Tick(1000f, true));
            Assert.IsFalse(s.Tick(1000f, true));
        }

        [Test]
        public void StopBeforeArm_StaysInactive()
        {
            var s = Create();
            s.Stop();
            Assert.IsFalse(s.Tick(1000f, true));
        }

        [Test]
        public void ReArm_AfterStop_RestartsFullInterval()
        {
            var s = Armed();
            s.Tick(10f, true);
            s.Stop();
            s.Arm(15f, 20f);
            Assert.IsTrue(s.IsActive);
            Assert.AreEqual(15f, s.Remaining, 1e-4f);
        }

        [TestCase(0f)]
        [TestCase(-3f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void BadMin_ClampedToMinAllowed(float min)
        {
            var s = Armed(min, min);
            Assert.AreEqual(PrincessScaredSfxSchedule.MinAllowedInterval, s.Remaining, 1e-4f);
            Assert.IsFalse(s.Tick(PrincessScaredSfxSchedule.MinAllowedInterval * 0.5f, true));
        }

        [Test]
        public void MaxBelowMin_UsesMin()
        {
            float gotMax = -1f;
            Armed(20f, 15f, (min, max) => { gotMax = max; return max; });
            Assert.AreEqual(20f, gotMax);
        }
    }
}
