using HeroTower.Level;
using NUnit.Framework;
using UnityEditor;

namespace HeroTower.Tests.LevelAuthoring
{
    public class EditorLevelTestSessionTests
    {
        private static LevelConfigSO Level80 =>
            AssetDatabase.LoadAssetAtPath<LevelConfigSO>("Assets/_Game/Data/Configs/Normal/Levels/Level_80.asset");

        [TearDown]
        public void TearDown() => EditorLevelTestSession.Clear();

        [Test]
        public void Begin_StoresConfigAndIntro()
        {
            EditorLevelTestSession.Begin(Level80, true);
            Assert.IsTrue(EditorLevelTestSession.HasPending);
            Assert.AreSame(Level80, EditorLevelTestSession.Config);
            Assert.IsTrue(EditorLevelTestSession.PlayIntro);
        }

        [Test]
        public void NotPlaying_IsNotActive()
        {
            EditorLevelTestSession.Begin(Level80, false);
            Assert.IsFalse(EditorLevelTestSession.IsActive);
        }

        [Test]
        public void PlayRefused_CleanupDisarmsSession()
        {
            EditorLevelTestSession.Begin(Level80, false);
            HeroTower.Editor.LevelTestTab.CleanupIfPlayDidNotStart();
            Assert.IsFalse(EditorLevelTestSession.HasPending);
        }

        [Test]
        public void Clear_RemovesPending()
        {
            EditorLevelTestSession.Begin(Level80, false);
            EditorLevelTestSession.Clear();
            Assert.IsFalse(EditorLevelTestSession.HasPending);
            Assert.IsNull(EditorLevelTestSession.Config);
        }
    }
}
