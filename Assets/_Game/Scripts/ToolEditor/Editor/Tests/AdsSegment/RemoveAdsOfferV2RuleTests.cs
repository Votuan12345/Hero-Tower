using NUnit.Framework;

namespace HeroTower.Tests.AdsSegment
{
    public class RemoveAdsOfferV2RuleTests
    {
        private static bool Show(RemoveAdsOfferTrigger trigger, bool unlocked = false, bool hasRemoveAds = false,
            int completedLevels = 0, int sessionCount = 1, int inter = 0, bool inCooldown = false)
            => RemoveAdsOfferV2Rule.ShouldShow(trigger, unlocked, hasRemoveAds, completedLevels, sessionCount, inter, inCooldown);

        private static readonly long T0 = new System.DateTime(2026, 11, 27, 10, 0, 0, System.DateTimeKind.Utc).Ticks;
        private static long Sec(int s) => s * System.TimeSpan.TicksPerSecond;

        [Test]
        public void ReturnHome_AfterCompletingLevel5()
        {
            Assert.IsFalse(Show(RemoveAdsOfferTrigger.ReturnHome, completedLevels: 4));
            Assert.IsTrue(Show(RemoveAdsOfferTrigger.ReturnHome, completedLevels: 5));
            Assert.IsTrue(Show(RemoveAdsOfferTrigger.ReturnHome, completedLevels: 9));
        }

        [Test]
        public void Inter_SecondInSession()
        {
            Assert.IsFalse(Show(RemoveAdsOfferTrigger.InterstitialFinished, inter: 1));
            Assert.IsTrue(Show(RemoveAdsOfferTrigger.InterstitialFinished, inter: 2));
        }

        [Test]
        public void SessionStart_FromSecondSession()
        {
            Assert.IsFalse(Show(RemoveAdsOfferTrigger.SessionStartHome, sessionCount: 1));
            Assert.IsTrue(Show(RemoveAdsOfferTrigger.SessionStartHome, sessionCount: 2));
        }

        [Test]
        public void Locked_OtherTriggersDoNotCrossOver()
        {
            Assert.IsFalse(Show(RemoveAdsOfferTrigger.SessionStartHome, completedLevels: 9, inter: 5, sessionCount: 1));
            Assert.IsFalse(Show(RemoveAdsOfferTrigger.ReturnHome, completedLevels: 2, inter: 5, sessionCount: 3));
        }

        [Test]
        public void Unlocked_ShowsOnEveryHome_NotAfterInter()
        {
            Assert.IsTrue(Show(RemoveAdsOfferTrigger.ReturnHome, unlocked: true));
            Assert.IsTrue(Show(RemoveAdsOfferTrigger.SessionStartHome, unlocked: true, sessionCount: 1));
            Assert.IsFalse(Show(RemoveAdsOfferTrigger.InterstitialFinished, unlocked: true, inter: 2));
        }

        [Test]
        public void HasRemoveAds_NeverShows()
        {
            Assert.IsFalse(Show(RemoveAdsOfferTrigger.ReturnHome, unlocked: true, hasRemoveAds: true));
            Assert.IsFalse(Show(RemoveAdsOfferTrigger.InterstitialFinished, hasRemoveAds: true, inter: 2));
            Assert.IsFalse(Show(RemoveAdsOfferTrigger.SessionStartHome, hasRemoveAds: true, sessionCount: 2));
        }

        [Test]
        public void InCooldown_BlocksEveryTrigger()
        {
            Assert.IsFalse(Show(RemoveAdsOfferTrigger.ReturnHome, unlocked: true, inCooldown: true));
            Assert.IsFalse(Show(RemoveAdsOfferTrigger.SessionStartHome, unlocked: true, inCooldown: true));
            Assert.IsFalse(Show(RemoveAdsOfferTrigger.InterstitialFinished, inter: 2, inCooldown: true));
        }

        [Test]
        public void IsInCooldown_WithinWindowOnly()
        {
            Assert.IsTrue(RemoveAdsOfferV2Rule.IsInCooldown(T0, T0, 300));
            Assert.IsTrue(RemoveAdsOfferV2Rule.IsInCooldown(T0, T0 + Sec(299), 300));
            Assert.IsFalse(RemoveAdsOfferV2Rule.IsInCooldown(T0, T0 + Sec(300), 300));
            Assert.IsFalse(RemoveAdsOfferV2Rule.IsInCooldown(T0, T0 + Sec(5000), 300));
        }

        [Test]
        public void IsInCooldown_NeverShown_ZeroCooldown_ClockRolledBack()
        {
            Assert.IsFalse(RemoveAdsOfferV2Rule.IsInCooldown(0, T0, 300));
            Assert.IsFalse(RemoveAdsOfferV2Rule.IsInCooldown(T0, T0 + Sec(1), 0));
            Assert.IsFalse(RemoveAdsOfferV2Rule.IsInCooldown(T0, T0 - Sec(10), 300));
        }
    }
}
