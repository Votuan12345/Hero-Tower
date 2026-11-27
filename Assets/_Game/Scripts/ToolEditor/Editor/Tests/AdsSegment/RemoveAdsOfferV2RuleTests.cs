using NUnit.Framework;

namespace HeroTower.Tests.AdsSegment
{
    public class RemoveAdsOfferV2RuleTests
    {
        private static bool Show(RemoveAdsOfferTrigger trigger, bool unlocked = false, bool hasRemoveAds = false,
            int completedLevels = 0, int sessionCount = 1, int inter = 0)
            => RemoveAdsOfferV2Rule.ShouldShow(trigger, unlocked, hasRemoveAds, completedLevels, sessionCount, inter);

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
    }
}
