using NUnit.Framework;

namespace HeroTower.Tests.AdsSegment
{
    public class AdsCooldownRecalcTests
    {
        [Test]
        public void NewDelayZero_ReadyNow()
        {
            Assert.AreEqual(0f, AdsCountDownManager.RecalcRemaining(90f, 60f, 0f));
        }

        [Test]
        public void KeepsElapsedTime()
        {
            // 30s elapsed of 90 → new 60 → 30 left.
            Assert.AreEqual(30f, AdsCountDownManager.RecalcRemaining(90f, 60f, 60f), 0.001f);
            // Longer delay also keeps elapsed: 30s elapsed → new 120 → 90 left.
            Assert.AreEqual(90f, AdsCountDownManager.RecalcRemaining(90f, 60f, 120f), 0.001f);
        }

        [Test]
        public void ElapsedPastNewDelay_ClampsToZero()
        {
            Assert.AreEqual(0f, AdsCountDownManager.RecalcRemaining(90f, 10f, 45f));
        }

        [Test]
        public void RemainingAboveTotal_TreatsElapsedAsZero()
        {
            // Remaining can exceed total after a rewarded bonus.
            Assert.AreEqual(45f, AdsCountDownManager.RecalcRemaining(45f, 50f, 45f), 0.001f);
        }
    }
}
