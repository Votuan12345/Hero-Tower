using HeroTower.Editor.GraphToMap;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Tests.GraphToMap
{
    public class TerrainKitTests
    {
        [Test]
        public void Validate_MissingRequiredRole_Reports()
        {
            var kit = ScriptableObject.CreateInstance<TerrainKitSO>();
            var block = ScriptableObject.CreateInstance<MapBlockDataSO>();
            kit.roles.Add(new TerrainKitSO.RoleEntry { role = BlockRole.Floor, block = block });
            var issues = kit.Validate();
            Assert.AreEqual(3, issues.Count, string.Join(" | ", issues));
            Assert.IsTrue(issues.Exists(x => x.Contains("WallLeft")));
            Assert.IsTrue(issues.Exists(x => x.Contains("Stair")));
            Object.DestroyImmediate(kit);
            Object.DestroyImmediate(block);
        }

        [Test]
        public void TryGet_NullBlock_ReturnsFalse()
        {
            var kit = ScriptableObject.CreateInstance<TerrainKitSO>();
            kit.roles.Add(new TerrainKitSO.RoleEntry { role = BlockRole.Corner, block = null });
            Assert.IsFalse(kit.TryGet(BlockRole.Corner, out _));
            Assert.IsFalse(kit.TryGet(BlockRole.Floor, out _));
            Object.DestroyImmediate(kit);
        }

        [Test]
        public void Level20Kit_IsValid()
        {
            var kit = AssetDatabase.LoadAssetAtPath<TerrainKitSO>(TerrainKitSO.Level20Path);
            Assert.IsNotNull(kit);
            Assert.IsEmpty(kit.Validate(), string.Join(" | ", kit.Validate()));
            Assert.IsTrue(kit.TryGet(BlockRole.FenceLeft, out var fence));
            Assert.AreEqual(3, fence.slot);
            Assert.IsTrue(kit.TryGet(BlockRole.Floor, out var floor));
            Assert.AreEqual(0, floor.slot);
        }
    }
}
