using HeroTower.Level;
using NUnit.Framework;

namespace HeroTower.Tests.AdsSegment
{
    public class AdsScenarioTests
    {
        [Test]
        public void From_MapsLevelSet()
        {
            Assert.AreEqual(AdsScenarioType.TapJoy, AdsScenario.From(LevelSet.TapJoy));
            Assert.AreEqual(AdsScenarioType.Normal, AdsScenario.From(LevelSet.Normal));
        }

        [Test]
        public void FirstOpen_SkippedOnlyForNormal()
        {
            Assert.IsTrue(AdsScenario.SkipAppOpenOnFirstOpen(AdsScenarioType.Normal));
            Assert.IsFalse(AdsScenario.SkipAppOpenOnFirstOpen(AdsScenarioType.TapJoy));
        }

        [Test]
        public void HomeReplayInter_OnlyNormal()
        {
            Assert.IsTrue(AdsScenario.AllowsInterOnHomeReplay(AdsScenarioType.Normal));
            Assert.IsFalse(AdsScenario.AllowsInterOnHomeReplay(AdsScenarioType.TapJoy));
        }

        [Test]
        public void BackupInter_OnlyTapJoyWithRemoteFlag()
        {
            Assert.IsTrue(AdsScenario.AllowsBackupInter(AdsScenarioType.TapJoy, true));
            Assert.IsFalse(AdsScenario.AllowsBackupInter(AdsScenarioType.TapJoy, false));
            Assert.IsFalse(AdsScenario.AllowsBackupInter(AdsScenarioType.Normal, true), "remote flag only affects TapJoy");
            Assert.IsFalse(AdsScenario.AllowsBackupInter(AdsScenarioType.Normal, false));
        }

        [Test]
        public void Inter_NormalFromLevel2_TapJoyFromLevel1()
        {
            Assert.IsFalse(AdsScenario.AllowsInterAtLevel(AdsScenarioType.Normal, 0));
            Assert.IsTrue(AdsScenario.AllowsInterAtLevel(AdsScenarioType.Normal, 1));
            Assert.IsTrue(AdsScenario.AllowsInterAtLevel(AdsScenarioType.TapJoy, 0));
        }

        [Test]
        public void EndCard_OnlyTapJoyWithAdsOnAndNoRemoveAds()
        {
            Assert.IsTrue(AdsScenario.AllowsEndCard(AdsScenarioType.TapJoy, true, false));
            Assert.IsFalse(AdsScenario.AllowsEndCard(AdsScenarioType.Normal, true, false), "Normal never has end cards");
            Assert.IsFalse(AdsScenario.AllowsEndCard(AdsScenarioType.TapJoy, false, false), "ads_enabled=false");
            Assert.IsFalse(AdsScenario.AllowsEndCard(AdsScenarioType.TapJoy, true, true), "Remove Ads bought");
        }

        [Test]
        public void InterRewardedCooldownBonus_NormalUsesRemote_TapJoyZero()
        {
            Assert.AreEqual(20f, AdsScenario.InterRewardedCooldownBonus(AdsScenarioType.Normal, 20f));
            Assert.AreEqual(0f, AdsScenario.InterRewardedCooldownBonus(AdsScenarioType.Normal, 0f));
            Assert.AreEqual(0f, AdsScenario.InterRewardedCooldownBonus(AdsScenarioType.TapJoy, 20f), "TapJoy never gets the bonus");
        }
    }
}
