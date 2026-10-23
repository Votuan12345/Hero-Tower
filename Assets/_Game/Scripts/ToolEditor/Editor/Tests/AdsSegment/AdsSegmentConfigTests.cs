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
        }

        [Test]
        public void Parse_AllValid()
        {
            var c = ParseFrom(new Dictionary<string, string>
            {
                ["ads_start_delay_sec"] = "60",
                ["ads_interstitial_interval_sec"] = "120",
                ["level_set"] = "tapjoy",
            });
            Assert.AreEqual(60, c.StartDelaySec);
            Assert.AreEqual(120, c.InterstitialIntervalSec);
            Assert.AreEqual("tapjoy", c.LevelSet);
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
            Assert.AreEqual(3, d.Count);
            Assert.AreEqual((long)AdsSegmentConfig.DefaultStartDelaySec, d["ads_start_delay_sec"]);
            Assert.AreEqual((long)AdsSegmentConfig.DefaultIntervalSec, d["ads_interstitial_interval_sec"]);
            Assert.AreEqual("normal", d["level_set"]);
        }
    }
}
