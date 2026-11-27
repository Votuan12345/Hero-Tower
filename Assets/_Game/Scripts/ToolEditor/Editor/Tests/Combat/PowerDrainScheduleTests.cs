using HeroTower.Player;
using NUnit.Framework;

namespace HeroTower.Tests.Combat
{
    public class PowerDrainScheduleTests
    {
        [Test]
        public void SingleHit_DrainsToZero()
        {
            Assert.AreEqual(1f, PowerDrainSchedule.RemainingFraction(0, 1, 0.55f));
            Assert.AreEqual(0f, PowerDrainSchedule.RemainingFraction(1, 1, 0.55f));
        }

        [Test]
        public void ComboHits_ShareComboPortionEvenly()
        {
            Assert.AreEqual(1f - 0.55f / 2f, PowerDrainSchedule.RemainingFraction(1, 3, 0.55f), 1e-5f);
            Assert.AreEqual(1f - 0.55f, PowerDrainSchedule.RemainingFraction(2, 3, 0.55f), 1e-5f);
        }

        [Test]
        public void FinalHit_IsZero()
        {
            Assert.AreEqual(0f, PowerDrainSchedule.RemainingFraction(4, 4, 0.55f));
        }

        [Test]
        public void ExtraHitsBeyondTotal_StayZero()
        {
            Assert.AreEqual(0f, PowerDrainSchedule.RemainingFraction(6, 4, 0.55f));
        }

        [Test]
        public void NoHits_IsZero()
        {
            Assert.AreEqual(0f, PowerDrainSchedule.RemainingFraction(0, 0, 0.55f));
        }

        [Test]
        public void Fractions_DecreaseMonotonically()
        {
            var previous = 1f;
            for (var i = 1; i <= 5; i++)
            {
                var current = PowerDrainSchedule.RemainingFraction(i, 5, 0.55f);
                Assert.Less(current, previous);
                previous = current;
            }
        }

        [Test]
        public void ComboShareIsClamped()
        {
            Assert.AreEqual(0f, PowerDrainSchedule.RemainingFraction(1, 2, 3f), 1e-5f);
            Assert.AreEqual(1f, PowerDrainSchedule.RemainingFraction(1, 2, -1f), 1e-5f);
        }

        [Test]
        public void Apply_RoundsAndNeverNegative()
        {
            Assert.AreEqual(23, PowerDrainSchedule.Apply(50, 0.46f));
            Assert.AreEqual(0, PowerDrainSchedule.Apply(50, 0f));
            Assert.AreEqual(0, PowerDrainSchedule.Apply(-5, 1f));
        }
    }
}
