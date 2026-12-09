using HeroTower.Level;
using NUnit.Framework;
using UnityEditor;

namespace HeroTower.Tests.LevelSetSelection
{
    public class LevelDatabaseValidationTests
    {
        private const int ExpectedLevels = 83;

        [TestCase("Assets/_Game/Data/Configs/LevelDatabase_Normal.asset")]
        [TestCase("Assets/_Game/Data/Configs/LevelDatabase_TapJoy.asset")]
        public void Database_HasExpectedNonNullLevels(string path)
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabaseSO>(path);
            Assert.IsNotNull(db, $"missing database {path}");
            Assert.AreEqual(ExpectedLevels, db.TotalLevels, path);

            var all = db.GetAll();
            for (int i = 0; i < all.Count; i++)
                Assert.IsNotNull(all[i], $"{path}: slot {i} (level {i + 1}) is null");
        }
    }
}
