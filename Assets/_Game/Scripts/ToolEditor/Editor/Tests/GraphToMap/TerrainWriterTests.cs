using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HeroTower.Editor.GraphToMap;
using HeroTower.Editor.LevelGenerator;
using HeroTower.Map;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Tests.GraphToMap
{
    public class TerrainWriterTests
    {
        private const string Root = "Assets/_Game/ZZ_G2MTest";
        private const int Level = 981;

        private static GraphToMapConfigSO Cfg => GraphToMapConfigSO.LoadDefault();
        private static TerrainKitSO Kit => AssetDatabase.LoadAssetAtPath<TerrainKitSO>(TerrainKitSO.Level20Path);

        [TearDown]
        public void TearDown() => AssetDatabase.DeleteAsset(Root);

        private static GraphToMapResult Sample(TerrainKitSO kit)
        {
            var r = GraphToMapPipeline.Run(GraphToMapSamples.Level81.Replace("level 81", $"level {Level}"), new GraphToMapOptions { Seed = 1, Kit = kit }, Cfg);
            Assert.IsTrue(r.Ok, string.Join("\n", r.Report));
            return r;
        }

        private static void SaveOk(GraphToMapResult r) =>
            Assert.IsTrue(GraphToMapSaver.Save(r, Cfg, out string error, Root, addressable: false), error);

        private static GameObject Prefab() => AssetDatabase.LoadAssetAtPath<GameObject>(GenSaver.Paths(Level, Root).prefab);

        private static MapLayoutSO Layout() => AssetDatabase.LoadAssetAtPath<MapLayoutSO>(TerrainWriter.LayoutPath(Level, Root));

        [Test]
        public void Save_WithKit_WritesLayoutAndTerrainObjects()
        {
            SaveOk(Sample(Kit));
            var layout = Layout();
            Assert.IsNotNull(layout);
            var terrain = Prefab().transform.Find(TerrainWriter.RootName);
            Assert.IsNotNull(terrain);
            Assert.AreEqual(layout.placements.Count, terrain.childCount);
            Assert.Greater(layout.placements.Count, 50);
            Assert.IsNull(Prefab().transform.Find("GraphToMap_Floors"));
        }

        [Test]
        public void TerrainObjects_FollowAuthoringFormat()
        {
            SaveOk(Sample(Kit));
            var layout = Layout();
            var cfg = Cfg;
            var terrain = Prefab().transform.Find(TerrainWriter.RootName);
            Assert.AreEqual(layout.placements.Count, terrain.childCount);
            foreach (Transform t in terrain)
            {
                var m = Regex.Match(t.name, @"^Terrain_(-?\d+)_(-?\d+)_L([1-5])_(.+)$");
                Assert.IsTrue(m.Success, t.name);
                var cell = new Vector2Int(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value));
                int slot = int.Parse(m.Groups[3].Value) - 1;
                var p = layout.placements.Single(x => x.cell == cell && x.layerSlot == slot);
                Assert.AreEqual(p.blockData.name, m.Groups[4].Value);
                Assert.AreEqual(Vector3.one * cfg.mapScale, t.localScale);
                var sr = t.GetComponent<SpriteRenderer>();
                Assert.AreEqual(p.blockData.sprite, sr.sprite);
                Assert.AreEqual(AuthoringGrid.SortingOrder(cell, slot), sr.sortingOrder);
                Assert.AreEqual(p.flipX, sr.flipX);
                Assert.Less(Vector3.Distance(AuthoringGrid.PlacementWorld(p.blockData, p.cell, p.extraOffset, cfg.mapScale), t.localPosition), 1e-3f);
                Assert.AreEqual(1, t.GetComponents<Component>().Length - 1, "chỉ Transform + SpriteRenderer, không component hỏng");
            }
        }

        [Test]
        public void Layout_NoDuplicateCellSlot()
        {
            SaveOk(Sample(Kit));
            var layout = Layout();
            Assert.AreEqual(layout.placements.Count, layout.placements.Select(p => (p.cell, p.layerSlot)).Distinct().Count());
        }

        [Test]
        public void Save_ExistingLayout_BlocksAll()
        {
            var path = TerrainWriter.LayoutPath(Level, Root);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            AssetDatabase.Refresh();
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<MapLayoutSO>(), path);
            CollectionAssert.Contains(GraphToMapSaver.Conflicts(Level, Root), path);
            Assert.IsFalse(GraphToMapSaver.Save(Sample(Kit), Cfg, out string error, Root, addressable: false));
            StringAssert.Contains("MapLayout_981", error);
            var (level, graph, prefab) = GenSaver.Paths(Level, Root);
            Assert.IsFalse(File.Exists(level) || File.Exists(graph) || File.Exists(prefab));
        }

        [Test]
        public void Write_MissingRoleBlock_SkipsAndReports()
        {
            var kit = Object.Instantiate(Kit);
            kit.roles.RemoveAll(e => e.role is BlockRole.FenceLeft or BlockRole.FenceRight);
            var r = Sample(kit);
            Assert.IsTrue(r.Report.Any(x => x.Contains("thiếu khối cho FenceLeft")), string.Join(" | ", r.Report));
            SaveOk(r);
            Assert.IsFalse(Layout().placements.Any(p => p.layerSlot == 3));
            Object.DestroyImmediate(kit);
        }

        [Test]
        public void Save_NoKit_KeepsTempFloors()
        {
            SaveOk(Sample(null));
            Assert.IsNotNull(Prefab().transform.Find("GraphToMap_Floors"));
            Assert.IsNull(Prefab().transform.Find(TerrainWriter.RootName));
            Assert.IsNull(Layout());
        }

        [Test]
        public void Run_WithKit_NodeSitsOnFloorPlate()
        {
            var cfg = Cfg;
            var kit = Kit;
            Assert.IsTrue(kit.TryGet(BlockRole.Floor, out var floor));
            var r = Sample(kit);
            foreach (var (label, cells) in r.Layout.Plan.NodeCells.Where(kv => kv.Value.Count == 1))
            {
                var cell = cells[0];
                int f = r.Layout.Plan.Cells[cell].Floor;
                var pivot = AuthoringGrid.PlacementWorld(floor.block, cfg.FineAnchor(cell, f), floor.extraOffset, cfg.mapScale);
                var b = floor.block.sprite.bounds;
                var min = pivot + b.min * cfg.mapScale;
                var max = pivot + b.max * cfg.mapScale;
                var pos = r.NodePositions[r.NodeIdByLabel[label]];
                Assert.IsTrue(pos.x > min.x && pos.x < max.x, $"{label} x {pos.x} ngoài [{min.x},{max.x}]");
                Assert.IsTrue(pos.y > min.y + 0.3f * (max.y - min.y) && pos.y < max.y, $"{label} y {pos.y} ngoài mặt sàn [{min.y},{max.y}]");
            }
        }

        [Test]
        public void Save_LayoutWriteFails_LeavesNoFiles()
        {
            var path = TerrainWriter.LayoutPath(Level, Root);
            Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            try
            {
                Assert.IsFalse(GraphToMapSaver.Save(Sample(Kit), Cfg, out _, Root, addressable: false));
            }
            finally
            {
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
            }

            var (level, graph, prefab) = GenSaver.Paths(Level, Root);
            Assert.IsFalse(File.Exists(level) || File.Exists(graph) || File.Exists(prefab));
        }
    }
}
