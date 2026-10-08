using NUnit.Framework;

namespace HeroTower.Tests.AdsSegment
{
    public class AdsOfferRuleTests
    {
        [Test]
        public void RemoveAds_FromLevel5_OnSecondInterToday()
        {
            Assert.IsTrue(AdsOfferRule.ShouldOfferRemoveAds(5, 2, false, false));
            Assert.IsTrue(AdsOfferRule.ShouldOfferRemoveAds(8, 2, false, false));
            Assert.IsTrue(AdsOfferRule.ShouldOfferRemoveAds(5, 3, false, false), "from 2nd inter onward");
        }

        [Test]
        public void RemoveAds_Rejects()
        {
            Assert.IsFalse(AdsOfferRule.ShouldOfferRemoveAds(4, 2, false, false), "before level 5");
            Assert.IsFalse(AdsOfferRule.ShouldOfferRemoveAds(5, 1, false, false), "first inter");
            Assert.IsFalse(AdsOfferRule.ShouldOfferRemoveAds(5, 2, true, false), "already shown today");
            Assert.IsFalse(AdsOfferRule.ShouldOfferRemoveAds(5, 2, false, true), "has remove ads");
        }

        [Test]
        public void VideoMeter_FromLevel3_OnThirdInterThisSession()
        {
            Assert.IsTrue(AdsOfferRule.ShouldOfferVideoMeter(3, 3, false, false));
            Assert.IsTrue(AdsOfferRule.ShouldOfferVideoMeter(10, 3, false, false));
            Assert.IsTrue(AdsOfferRule.ShouldOfferVideoMeter(3, 4, false, false), "from 3rd inter onward");
        }

        [Test]
        public void VideoMeter_Rejects()
        {
            Assert.IsFalse(AdsOfferRule.ShouldOfferVideoMeter(2, 3, false, false), "before level 3");
            Assert.IsFalse(AdsOfferRule.ShouldOfferVideoMeter(3, 2, false, false), "second inter");
            Assert.IsFalse(AdsOfferRule.ShouldOfferVideoMeter(3, 3, true, false), "already shown this session");
            Assert.IsFalse(AdsOfferRule.ShouldOfferVideoMeter(3, 3, false, true), "has remove ads");
        }
    }
}
