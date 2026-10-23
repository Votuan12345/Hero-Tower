using HeroTower.Level;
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
                c.InterstitialIntervalSec = 99;
                c.LevelSet = "tapjoy";
                AdsSegmentService.EditorOverrideConfig(c);

                Assert.AreEqual(1, raised);
                Assert.AreEqual(99, AdsSegmentService.Current.InterstitialIntervalSec);
                Assert.AreEqual(LevelSet.TapJoy, AdsSegmentService.RemoteLevelSet);
            }
            finally
            {
                AdsSegmentService.ConfigChanged -= OnChanged;
            }
        }
    }
}
