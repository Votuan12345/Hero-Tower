using HeroTower.Level;
using NUnit.Framework;
using UnityEditor;

namespace HeroTower.Tests.LevelSetSelection
{
    public class LevelSetServiceTests
    {
        private string _overrideBackup;

        [SetUp]
        public void SetUp()
        {
            _overrideBackup = EditorPrefs.HasKey(LevelSetService.EditorOverrideKey)
                ? EditorPrefs.GetString(LevelSetService.EditorOverrideKey)
                : null;

            EditorPrefs.DeleteKey(LevelSetService.EditorOverrideKey);
            SetRemote("normal");
            LevelSetService.EditorResetForTests();
        }

        [TearDown]
        public void TearDown()
        {
            if (_overrideBackup != null) EditorPrefs.SetString(LevelSetService.EditorOverrideKey, _overrideBackup);
            else EditorPrefs.DeleteKey(LevelSetService.EditorOverrideKey);
            AdsSegmentService.EditorReloadSaved();
            LevelSetService.EditorResetForTests();
        }

        private static void SetRemote(string levelSet)
        {
            var c = AdsSegmentConfig.CreateDefault();
            c.LevelSet = levelSet;
            AdsSegmentService.EditorOverrideConfig(c);
        }

        [Test]
        public void FirstLoad_FollowsRemote()
        {
            SetRemote("tapjoy");
            LevelSetService.ApplyAtCheckpoint(0);
            Assert.AreEqual(LevelSet.TapJoy, LevelSetService.Active);
        }

        [Test]
        public void NoRemoteValue_PlaysNormal()
        {
            LevelSetService.ApplyAtCheckpoint(0);
            Assert.AreEqual(LevelSet.Normal, LevelSetService.Active);
        }

        [Test]
        public void RemoteChange_AppliesOnlyAtNewLevel()
        {
            LevelSetService.ApplyAtCheckpoint(1);           // playing level 2 as Normal
            SetRemote("tapjoy");                            // Remote changed mid-level
            Assert.AreEqual(LevelSet.Normal, LevelSetService.Active);
            LevelSetService.ApplyAtCheckpoint(1);           // restart / revive same level
            Assert.AreEqual(LevelSet.Normal, LevelSetService.Active);
            LevelSetService.ApplyAtCheckpoint(2);           // next level after win
            Assert.AreEqual(LevelSet.TapJoy, LevelSetService.Active);
        }

        [Test]
        public void EditorOverride_WinsOverRemote()
        {
            SetRemote("tapjoy");
            EditorPrefs.SetString(LevelSetService.EditorOverrideKey, "normal");
            LevelSetService.ApplyAtCheckpoint(0);
            Assert.AreEqual(LevelSet.Normal, LevelSetService.Active);
        }
    }
}
