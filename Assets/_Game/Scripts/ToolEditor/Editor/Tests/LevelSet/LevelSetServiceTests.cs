using HeroTower.Level;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Tests.LevelSetSelection
{
    public class LevelSetServiceTests
    {
        private const string SavedKey = "LevelSet_Saved";
        private const string CampaignKey = "AdsSegment_Campaign";

        private string _savedBackup;
        private string _campaignBackup;
        private string _overrideBackup;

        [SetUp]
        public void SetUp()
        {
            _savedBackup = PlayerPrefs.HasKey(SavedKey) ? PlayerPrefs.GetString(SavedKey) : null;
            _campaignBackup = PlayerPrefs.HasKey(CampaignKey) ? PlayerPrefs.GetString(CampaignKey) : null;
            _overrideBackup = EditorPrefs.HasKey(LevelSetService.EditorOverrideKey)
                ? EditorPrefs.GetString(LevelSetService.EditorOverrideKey)
                : null;

            PlayerPrefs.DeleteKey(SavedKey);
            PlayerPrefs.DeleteKey(CampaignKey);
            EditorPrefs.DeleteKey(LevelSetService.EditorOverrideKey);
            LevelSetService.EditorResetForTests();
        }

        [TearDown]
        public void TearDown()
        {
            Restore(SavedKey, _savedBackup);
            Restore(CampaignKey, _campaignBackup);
            if (_overrideBackup != null) EditorPrefs.SetString(LevelSetService.EditorOverrideKey, _overrideBackup);
            else EditorPrefs.DeleteKey(LevelSetService.EditorOverrideKey);
            PlayerPrefs.Save();
            LevelSetService.EditorResetForTests();
        }

        private static void Restore(string key, string value)
        {
            if (value != null) PlayerPrefs.SetString(key, value);
            else PlayerPrefs.DeleteKey(key);
        }

        [Test]
        public void LazyInit_ReadsSavedLock()
        {
            PlayerPrefs.SetString(SavedKey, "tapjoy");
            LevelSetService.EditorResetForTests();
            Assert.AreEqual(LevelSet.TapJoy, LevelSetService.Active);
            Assert.IsTrue(LevelSetService.IsLocked);
        }

        [Test]
        public void Unresolved_PlaysNormal_NotSaved()
        {
            Assert.AreEqual(LevelSet.Normal, LevelSetService.Active);
            Assert.IsFalse(LevelSetService.IsLocked);
            LevelSetService.NotifyAttributionFailed();
            Assert.IsFalse(LevelSetService.IsLocked);
            Assert.IsFalse(PlayerPrefs.HasKey(SavedKey));
        }

        [Test]
        public void Organic_LocksNormal()
        {
            LevelSetService.NotifyAttributionSuccess("");
            Assert.AreEqual(LevelSet.Normal, LevelSetService.Locked);
            Assert.AreEqual("normal", PlayerPrefs.GetString(SavedKey));
        }

        [Test]
        public void Campaign_StaleRemoteIgnored_FreshLocks()
        {
            LevelSetService.NotifyAttributionSuccess("TJ_X");
            LevelSetService.ApplyRemote("normal", false);
            Assert.IsFalse(LevelSetService.IsLocked);
            LevelSetService.ApplyRemote("tapjoy", true);
            Assert.AreEqual(LevelSet.TapJoy, LevelSetService.Locked);
        }

        [Test]
        public void SavedCampaign_FreshRemoteLocksWithoutCallback()
        {
            PlayerPrefs.SetString(CampaignKey, "TJ_X");
            LevelSetService.EditorResetForTests();
            LevelSetService.ApplyRemote("tapjoy", true);
            Assert.AreEqual(LevelSet.TapJoy, LevelSetService.Locked);
        }

        [Test]
        public void Locked_IgnoresLaterRemote()
        {
            PlayerPrefs.SetString(SavedKey, "tapjoy");
            LevelSetService.EditorResetForTests();
            LevelSetService.NotifyAttributionSuccess("TJ_X");
            LevelSetService.ApplyRemote("normal", true);
            Assert.AreEqual(LevelSet.TapJoy, LevelSetService.Locked);
            Assert.AreEqual("tapjoy", PlayerPrefs.GetString(SavedKey));
        }

        [Test]
        public void InvalidConversionJson_StaysUnresolved()
        {
            AdsSegmentService.OnConversionData("{not json");
            Assert.IsFalse(LevelSetService.IsLocked, "malformed payload is a failure, not organic");
            AdsSegmentService.OnConversionData(null);
            Assert.IsFalse(LevelSetService.IsLocked);
        }

        [Test]
        public void OrganicConversionJson_LocksNormal()
        {
            AdsSegmentService.OnConversionData("{\"af_status\":\"Organic\"}");
            Assert.AreEqual(LevelSet.Normal, LevelSetService.Locked);
        }

        [Test]
        public void Lock_AppliesOnlyAtNewLevel()
        {
            LevelSetService.ApplyAtCheckpoint(1);           // playing level 2 as Normal (tentative)
            LevelSetService.NotifyAttributionSuccess("TJ_X");
            LevelSetService.ApplyRemote("tapjoy", true);    // locked mid-level
            Assert.AreEqual(LevelSet.Normal, LevelSetService.Active);
            LevelSetService.ApplyAtCheckpoint(1);           // restart same level
            Assert.AreEqual(LevelSet.Normal, LevelSetService.Active);
            LevelSetService.ApplyAtCheckpoint(2);           // next level after win
            Assert.AreEqual(LevelSet.TapJoy, LevelSetService.Active);
        }
    }
}
