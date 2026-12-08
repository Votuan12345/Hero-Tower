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
            Assert.AreEqual(AdsSegmentConfig.DefaultStartDelaySec, c.StartDelaySec);
            Assert.AreEqual(AdsSegmentConfig.DefaultIntervalSec, c.InterstitialIntervalSec);
            Assert.AreEqual("normal", c.LevelSet);
            Assert.IsTrue(c.InterNativeEnabled);
            Assert.IsTrue(c.RewardEndCardEnabled);
        }

        [Test]
        public void Parse_AllValid()
        {
            var c = ParseFrom(new Dictionary<string, string>
            {
                ["ads_start_delay_sec"] = "60",
                ["ads_interstitial_interval_sec"] = "120",
                ["level_set"] = "tapjoy",
                ["ads_inter_native_enabled"] = "false",
                ["ads_reward_endcard_enabled"] = "false",
            });
            Assert.AreEqual(60, c.StartDelaySec);
            Assert.AreEqual(120, c.InterstitialIntervalSec);
            Assert.AreEqual("tapjoy", c.LevelSet);
            Assert.IsFalse(c.InterNativeEnabled);
            Assert.IsFalse(c.RewardEndCardEnabled);
        }

        [Test]
        public void Parse_RewardEndCard_BoolAndFallback()
        {
            Assert.IsTrue(ParseFrom(new Dictionary<string, string> { ["ads_reward_endcard_enabled"] = "True" }).RewardEndCardEnabled);
            Assert.IsFalse(ParseFrom(new Dictionary<string, string> { ["ads_reward_endcard_enabled"] = " FALSE " }).RewardEndCardEnabled);
            Assert.IsTrue(ParseFrom(new Dictionary<string, string> { ["ads_reward_endcard_enabled"] = "" }).RewardEndCardEnabled);
            Assert.IsTrue(ParseFrom(new Dictionary<string, string> { ["ads_reward_endcard_enabled"] = "no" }).RewardEndCardEnabled);
            // Independent of the Inter Native switch.
            var c = ParseFrom(new Dictionary<string, string> { ["ads_inter_native_enabled"] = "false" });
            Assert.IsTrue(c.RewardEndCardEnabled);
        }

        [Test]
        public void Parse_EndCardIntervals_ValueAndFallback()
        {
            int Inter(string v) => ParseFrom(new Dictionary<string, string> { ["ads_inter_endcard_interval"] = v }).InterEndCardInterval;
            int Reward(string v) => ParseFrom(new Dictionary<string, string> { ["ads_reward_endcard_interval"] = v }).RewardEndCardInterval;

            Assert.AreEqual(3, Inter("3"));
            Assert.AreEqual(1, Inter("1"));
            Assert.AreEqual(2, Inter("0"));
            Assert.AreEqual(2, Inter("abc"));
            Assert.AreEqual(4, Reward(" 4 "));
            Assert.AreEqual(2, Reward("-1"));

            var empty = ParseFrom(new Dictionary<string, string>());
            Assert.AreEqual(2, AdsSegmentConfig.DefaultEndCardInterval);
            Assert.AreEqual(AdsSegmentConfig.DefaultEndCardInterval, empty.InterEndCardInterval);
            Assert.AreEqual(AdsSegmentConfig.DefaultEndCardInterval, empty.RewardEndCardInterval);

            var d = AdsSegmentConfig.CreateDefault().ToRemoteDefaults();
            Assert.AreEqual(2L, d["ads_inter_endcard_interval"]);
            Assert.AreEqual(2L, d["ads_reward_endcard_interval"]);
        }

        [Test]
        public void Parse_InterNative_BoolAndFallback()
        {
            Assert.IsTrue(ParseFrom(new Dictionary<string, string> { ["ads_inter_native_enabled"] = "TRUE" }).InterNativeEnabled);
            Assert.IsFalse(ParseFrom(new Dictionary<string, string> { ["ads_inter_native_enabled"] = " false " }).InterNativeEnabled);
            Assert.IsTrue(ParseFrom(new Dictionary<string, string> { ["ads_inter_native_enabled"] = "" }).InterNativeEnabled);
            Assert.IsTrue(ParseFrom(new Dictionary<string, string> { ["ads_inter_native_enabled"] = "0" }).InterNativeEnabled);
            Assert.IsTrue(ParseFrom(new Dictionary<string, string> { ["ads_inter_native_enabled"] = "abc" }).InterNativeEnabled);
        }

        [Test]
        public void Parse_RemoveAdsOfferV2_DefaultFalse()
        {
            Assert.IsFalse(ParseFrom(new Dictionary<string, string>()).RemoveAdsOfferV2Enabled);
            Assert.IsTrue(ParseFrom(new Dictionary<string, string> { ["remove_ads_offer_v2_enabled"] = "true" }).RemoveAdsOfferV2Enabled);
            Assert.IsFalse(ParseFrom(new Dictionary<string, string> { ["remove_ads_offer_v2_enabled"] = "abc" }).RemoveAdsOfferV2Enabled);
        }

        [Test]
        public void Parse_RemoveAdsOfferCooldown_DefaultAndFallback()
        {
            Assert.AreEqual(300, ParseFrom(new Dictionary<string, string>()).RemoveAdsOfferCooldownSec);
            Assert.AreEqual(120, ParseFrom(new Dictionary<string, string> { ["remove_ads_offer_cooldown_sec"] = "120" }).RemoveAdsOfferCooldownSec);
            Assert.AreEqual(0, ParseFrom(new Dictionary<string, string> { ["remove_ads_offer_cooldown_sec"] = "0" }).RemoveAdsOfferCooldownSec);
            Assert.AreEqual(300, ParseFrom(new Dictionary<string, string> { ["remove_ads_offer_cooldown_sec"] = "-1" }).RemoveAdsOfferCooldownSec);
            Assert.AreEqual(300, ParseFrom(new Dictionary<string, string> { ["remove_ads_offer_cooldown_sec"] = "abc" }).RemoveAdsOfferCooldownSec);
        }

        [Test]
        public void Parse_MissingKeys_UsesDefault()
        {
            var c = ParseFrom(new Dictionary<string, string>());
            Assert.AreEqual(AdsSegmentConfig.CreateDefault().ToJson(), c.ToJson());
        }

        [Test]
        public void Parse_LevelSet_NormalisesAndFallsBack()
        {
            Assert.AreEqual("tapjoy", ParseFrom(new Dictionary<string, string> { ["level_set"] = " TapJoy " }).LevelSet);
            Assert.AreEqual("normal", ParseFrom(new Dictionary<string, string> { ["level_set"] = "NORMAL" }).LevelSet);
            Assert.AreEqual("normal", ParseFrom(new Dictionary<string, string> { ["level_set"] = "TJ" }).LevelSet);
            Assert.AreEqual("normal", ParseFrom(new Dictionary<string, string> { ["level_set"] = "" }).LevelSet);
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
        public void Json_RoundTrip()
        {
            var c = ParseFrom(new Dictionary<string, string> { ["level_set"] = "tapjoy", ["ads_start_delay_sec"] = "30" });
            Assert.AreEqual(c.ToJson(), AdsSegmentConfig.FromJson(c.ToJson()).ToJson());
        }

        [Test]
        public void FromJson_OldSavedConfig_KeepsKnownFields()
        {
            // Saved before the unify: extra switches are ignored, no level_set → normal.
            var c = AdsSegmentConfig.FromJson("{\"AdsEnabled\":false,\"StartDelaySec\":30,\"InterstitialIntervalSec\":60,\"BackupInterEnabled\":true}");
            Assert.AreEqual(30, c.StartDelaySec);
            Assert.AreEqual(60, c.InterstitialIntervalSec);
            Assert.AreEqual("normal", c.LevelSet);
            Assert.IsTrue(c.InterNativeEnabled);
            Assert.IsTrue(c.RewardEndCardEnabled);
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
            Assert.AreEqual(9, d.Count);
            Assert.AreEqual((long)AdsSegmentConfig.DefaultStartDelaySec, d["ads_start_delay_sec"]);
            Assert.AreEqual((long)AdsSegmentConfig.DefaultIntervalSec, d["ads_interstitial_interval_sec"]);
            Assert.AreEqual("normal", d["level_set"]);
            Assert.AreEqual(true, d["ads_inter_native_enabled"]);
            Assert.AreEqual(true, d["ads_reward_endcard_enabled"]);
            Assert.AreEqual(false, d["remove_ads_offer_v2_enabled"]);
            Assert.AreEqual(300L, d["remove_ads_offer_cooldown_sec"]);
        }
    }
}
