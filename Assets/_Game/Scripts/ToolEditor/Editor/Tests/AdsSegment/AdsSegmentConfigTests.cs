using System.Collections.Generic;
using NUnit.Framework;

namespace HeroTower.Tests.AdsSegment
{
    public class AdsSegmentConfigTests
    {
        private static AdsSegmentConfig ParseFrom(Dictionary<string, string> raw) =>
            AdsSegmentConfig.Parse(k => raw.TryGetValue(k, out var v) ? v : null);

        [Test]
        public void Default_Values()
        {
            var c = AdsSegmentConfig.CreateDefault();
            Assert.IsTrue(c.AdsEnabled);
            Assert.IsTrue(c.InterstitialEnabled);
            Assert.IsTrue(c.RewardedEnabled);
            Assert.AreEqual(AdsSegmentConfig.DefaultStartDelaySec, c.StartDelaySec);
            Assert.AreEqual(AdsSegmentConfig.DefaultIntervalSec, c.InterstitialIntervalSec);
            Assert.IsFalse(c.BackupInterEnabled);
        }

        [Test]
        public void Parse_BackupInter()
        {
            Assert.IsTrue(ParseFrom(new Dictionary<string, string> { ["ads_backup_inter_enabled"] = "true" }).BackupInterEnabled);
            Assert.IsFalse(ParseFrom(new Dictionary<string, string> { ["ads_backup_inter_enabled"] = "abc" }).BackupInterEnabled);
        }

        [Test]
        public void Parse_AllValid()
        {
            var c = ParseFrom(new Dictionary<string, string>
            {
                ["ads_enabled"] = "true",
                ["ads_interstitial_enabled"] = "true",
                ["ads_rewarded_enabled"] = "false",
                ["ads_start_delay_sec"] = "60",
                ["ads_interstitial_interval_sec"] = "120",
            });
            Assert.IsTrue(c.AdsEnabled);
            Assert.IsTrue(c.InterstitialEnabled);
            Assert.IsFalse(c.RewardedEnabled);
            Assert.AreEqual(60, c.StartDelaySec);
            Assert.AreEqual(120, c.InterstitialIntervalSec);
        }

        [Test]
        public void Parse_MissingKeys_UsesDefault()
        {
            var c = ParseFrom(new Dictionary<string, string>());
            Assert.AreEqual(AdsSegmentConfig.CreateDefault().ToJson(), c.ToJson());
        }

        [Test]
        public void Parse_BoolVariants()
        {
            Assert.IsTrue(ParseFrom(new Dictionary<string, string> { ["ads_enabled"] = "TRUE" }).AdsEnabled);
            Assert.IsTrue(ParseFrom(new Dictionary<string, string> { ["ads_enabled"] = " 1 " }).AdsEnabled);
            Assert.IsFalse(ParseFrom(new Dictionary<string, string> { ["ads_rewarded_enabled"] = "0" }).RewardedEnabled);
            Assert.IsTrue(ParseFrom(new Dictionary<string, string> { ["ads_enabled"] = "yes" }).AdsEnabled, "invalid -> default true");
            Assert.IsTrue(ParseFrom(new Dictionary<string, string> { ["ads_rewarded_enabled"] = "abc" }).RewardedEnabled);
        }

        [Test]
        public void Parse_InvalidNumbers_UseDefault()
        {
            var c = ParseFrom(new Dictionary<string, string> { ["ads_start_delay_sec"] = "-5", ["ads_interstitial_interval_sec"] = "0" });
            Assert.AreEqual(AdsSegmentConfig.DefaultStartDelaySec, c.StartDelaySec);
            Assert.AreEqual(AdsSegmentConfig.DefaultIntervalSec, c.InterstitialIntervalSec);

            c = ParseFrom(new Dictionary<string, string> { ["ads_start_delay_sec"] = "abc", ["ads_interstitial_interval_sec"] = "1.5" });
            Assert.AreEqual(AdsSegmentConfig.DefaultStartDelaySec, c.StartDelaySec);
            Assert.AreEqual(AdsSegmentConfig.DefaultIntervalSec, c.InterstitialIntervalSec);

            Assert.AreEqual(0, ParseFrom(new Dictionary<string, string> { ["ads_start_delay_sec"] = "0" }).StartDelaySec);
        }

        [Test]
        public void Allows_Rules()
        {
            var c = AdsSegmentConfig.CreateDefault();
            c.AdsEnabled = false;
            c.InterstitialEnabled = true;
            c.RewardedEnabled = true;
            Assert.IsFalse(c.AllowsAppOpen);
            Assert.IsFalse(c.AllowsBanner);
            Assert.IsFalse(c.AllowsInter);
            Assert.IsTrue(c.AllowsRewarded);

            c.AdsEnabled = true;
            c.InterstitialEnabled = false;
            Assert.IsTrue(c.AllowsAppOpen);
            Assert.IsTrue(c.AllowsBanner);
            Assert.IsFalse(c.AllowsInter);

            c.InterstitialEnabled = true;
            c.RewardedEnabled = false;
            Assert.IsTrue(c.AllowsInter);
            Assert.IsFalse(c.AllowsRewarded);
        }

        [Test]
        public void Json_RoundTrip()
        {
            var c = ParseFrom(new Dictionary<string, string> { ["ads_enabled"] = "true", ["ads_start_delay_sec"] = "30" });
            Assert.AreEqual(c.ToJson(), AdsSegmentConfig.FromJson(c.ToJson()).ToJson());
        }

        [Test]
        public void FromJson_Invalid_ReturnsDefault()
        {
            var d = AdsSegmentConfig.CreateDefault().ToJson();
            Assert.AreEqual(d, AdsSegmentConfig.FromJson(null).ToJson());
            Assert.AreEqual(d, AdsSegmentConfig.FromJson("").ToJson());
            Assert.AreEqual(d, AdsSegmentConfig.FromJson("{not json").ToJson());
        }

        [Test]
        public void RemoteDefaults_Types()
        {
            var d = AdsSegmentConfig.CreateDefault().ToRemoteDefaults();
            Assert.AreEqual(6, d.Count);
            Assert.AreEqual(false, d["ads_backup_inter_enabled"]);
            Assert.AreEqual(false, d["ads_backup_inter_enabled"]);
            Assert.AreEqual(true, d["ads_enabled"]);
            Assert.AreEqual(true, d["ads_interstitial_enabled"]);
            Assert.AreEqual(true, d["ads_rewarded_enabled"]);
            Assert.AreEqual((long)AdsSegmentConfig.DefaultStartDelaySec, d["ads_start_delay_sec"]);
            Assert.AreEqual((long)AdsSegmentConfig.DefaultIntervalSec, d["ads_interstitial_interval_sec"]);
        }
    }
}
