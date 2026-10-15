using NUnit.Framework;

namespace HeroTower.Tests.AdsSegment
{
    public class AdsSegmentEditorHooksTests
    {
        [TearDown]
        public void TearDown() => AdsSegmentService.EditorReloadSaved();

        [Test]
        public void OverrideConfig_ChangesCurrent_AndRaisesConfigChanged()
        {
            int raised = 0;
            void OnChanged() => raised++;
            AdsSegmentService.ConfigChanged += OnChanged;
            try
            {
                var c = AdsSegmentConfig.CreateDefault();
                c.AdsEnabled = true;
                c.InterstitialEnabled = true;
                c.RewardedEnabled = false;
                AdsSegmentService.EditorOverrideConfig(c);

                Assert.AreEqual(1, raised);
                Assert.IsTrue(AdsSegmentService.CanShowBanner);
                Assert.IsTrue(AdsSegmentService.CanShowInter);
                Assert.IsFalse(AdsSegmentService.CanShowRewarded);
            }
            finally
            {
                AdsSegmentService.ConfigChanged -= OnChanged;
            }
        }

        [Test]
        public void BuildConversionJson_IsExtractable()
        {
            var json = AdsSegmentService.EditorBuildConversionJson("TJ_\"Q\"_01");
            var data = AppsFlyerSDK.AppsFlyer.CallbackStringToDictionary(json);
            Assert.IsTrue(AdsSegmentService.TryExtractCampaign(data, out var campaign));
            Assert.AreEqual("TJ_\"Q\"_01", campaign);
        }
    }
}
