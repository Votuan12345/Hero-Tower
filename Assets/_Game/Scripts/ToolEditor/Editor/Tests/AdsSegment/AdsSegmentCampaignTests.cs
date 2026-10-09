using System.Collections.Generic;
using NUnit.Framework;
using A = AdsSegmentService.CampaignAction;

namespace HeroTower.Tests.AdsSegment
{
    public class AdsSegmentCampaignTests
    {
        private static Dictionary<string, object> Data(string status, string campaign)
        {
            var d = new Dictionary<string, object>();
            if (status != null) d["af_status"] = status;
            if (campaign != null) d["campaign"] = campaign;
            return d;
        }

        [Test]
        public void Extract_NonOrganic_Valid()
        {
            Assert.IsTrue(AdsSegmentService.TryExtractCampaign(Data("Non-organic", "  TJ_US_ADREV_01 "), out var c));
            Assert.AreEqual("TJ_US_ADREV_01", c);
        }

        [Test]
        public void Extract_StatusCaseInsensitive()
        {
            Assert.IsTrue(AdsSegmentService.TryExtractCampaign(Data("non-organic", "TJ_01"), out _));
        }

        [Test]
        public void Extract_Rejects()
        {
            Assert.IsFalse(AdsSegmentService.TryExtractCampaign(Data("Organic", "TJ_01"), out _));
            Assert.IsFalse(AdsSegmentService.TryExtractCampaign(Data("Non-organic", ""), out _));
            Assert.IsFalse(AdsSegmentService.TryExtractCampaign(Data("Non-organic", "None"), out _));
            Assert.IsFalse(AdsSegmentService.TryExtractCampaign(Data("Non-organic", "organic"), out _));
            Assert.IsFalse(AdsSegmentService.TryExtractCampaign(Data("Non-organic", "UNKNOWN"), out _));
            Assert.IsFalse(AdsSegmentService.TryExtractCampaign(Data("Non-organic", "null"), out _));
            Assert.IsFalse(AdsSegmentService.TryExtractCampaign(Data("Non-organic", null), out _));
            Assert.IsFalse(AdsSegmentService.TryExtractCampaign(Data(null, "TJ_01"), out _));
            Assert.IsFalse(AdsSegmentService.TryExtractCampaign(null, out _));
        }

        [Test]
        public void Decide_KeepsFirstCampaign()
        {
            Assert.AreEqual(A.Ignore, AdsSegmentService.DecideCampaignAction("TJ_01", "HIGHADS_02", true, false));
        }

        [Test]
        public void Decide_EmptyIncoming_Ignore()
        {
            Assert.AreEqual(A.Ignore, AdsSegmentService.DecideCampaignAction("", "", true, false));
        }

        [Test]
        public void OnCampaign_BeforeFirebaseReady_OnlySaves()
        {
            Assert.AreEqual(A.SaveOnly, AdsSegmentService.DecideCampaignAction("", "TJ_01", false, false));
        }

        [Test]
        public void OnCampaign_WhileFetching_MarksRefetch()
        {
            Assert.AreEqual(A.SaveSetAndMarkRefetch, AdsSegmentService.DecideCampaignAction("", "TJ_01", true, true));
        }

        [Test]
        public void OnCampaign_Ready_Refetches()
        {
            Assert.AreEqual(A.SaveSetAndRefetch, AdsSegmentService.DecideCampaignAction(null, "TJ_01", true, false));
        }

        [Test]
        public void ToUserPropertyValue_TruncatesRealTapJoyCampaign()
        {
            var v = AdsSegmentService.ToUserPropertyValue("TJ_CPE_DR_com.count.conquer.hero.power_AND");
            Assert.AreEqual("TJ_CPE_DR_com.count.conquer.hero.pow", v);
            Assert.AreEqual(36, v.Length);
        }

        [Test]
        public void ToUserPropertyValue_ShortAndEdge()
        {
            Assert.AreEqual("TJ_US_01", AdsSegmentService.ToUserPropertyValue("  TJ_US_01 "));
            Assert.AreEqual("", AdsSegmentService.ToUserPropertyValue(null));
            Assert.AreEqual("", AdsSegmentService.ToUserPropertyValue("   "));
            var exact = new string('A', 36);
            Assert.AreEqual(exact, AdsSegmentService.ToUserPropertyValue(exact));
        }
    }
}
