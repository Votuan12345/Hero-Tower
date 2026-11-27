using System.IO;
using System.Linq;
using HeroTower.Editor.GraphToMap;
using HeroTower.Editor.LevelGenerator;
using HeroTower.Level;
using HeroTower.Map;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Tests.GraphToMap
{
    public class GraphToMapSaverTests
    {
        private const string Root = "Assets/_Game/ZZ_G2MTest";
        private const int Level = 981;

        private static GraphToMapConfigSO Cfg => GraphToMapConfigSO.LoadDefault();

        [TearDown]
        public void TearDown() => AssetDatabase.DeleteAsset(Root);

        private static GraphToMapResult Sample()
        {
            var r = GraphToMapPipeline.Run(GraphToMapSamples.Level81.Replace("level 81", $"level {Level}"), new GraphToMapOptions { Seed = 1 }, Cfg);
            Assert.IsTrue(r.Ok, string.Join("\n", r.Report));
            return r;
        }

        private static void SaveOk(GraphToMapResult r) =>
            Assert.IsTrue(GraphToMapSaver.Save(r, Cfg, out string error, Root, addressable: false), error);

        [Test]
        public void Save_Sample_CreatesThreeFiles()
        {
            SaveOk(Sample());
            var (level, graph, prefab) = GenSaver.Paths(Level, Root);
            Assert.IsTrue(File.Exists(level));
            Assert.IsTrue(File.Exists(graph));
            Assert.IsTrue(File.Exists(prefab));
            CollectionAssert.AreEquivalent(GenSaver.Conflicts(Level, Root), GraphToMapSaver.Conflicts(Level, Root));
        }

        [Test]
        public void Save_GraphHasWaypointsAndPositions()
        {
            var r = Sample();
            SaveOk(r);
            var graph = AssetDatabase.LoadAssetAtPath<MapGraphSO>(GenSaver.Paths(Level, Root).graph);
            foreach (var ((a, b), wps) in r.Waypoints.Where(kv => kv.Value.Count > 0))
                CollectionAssert.AreEqual(wps, graph.GetWaypoints(a, b), $"{a}-{b}");
            Assert.AreEqual(r.NodePositions["Node_1"], graph.GetNodeData("Node_1").localPosition);
        }

        [Test]
        public void Save_ReversedEdgeText_WaypointsStartNearConnectionFrom()
        {
            var text = GraphToMapSamples.Level81.Replace("level 81", $"level {Level}").Replace("E2-BOSS", "BOSS-E2").Replace("S-B1", "B1-S");
            var r = GraphToMapPipeline.Run(text, new GraphToMapOptions { Seed = 1 }, Cfg);
            Assert.IsTrue(r.Ok, string.Join("\n", r.Report));
            SaveOk(r);
            var graph = AssetDatabase.LoadAssetAtPath<MapGraphSO>(GenSaver.Paths(Level, Root).graph);
            foreach (var conn in graph.Connections.Where(c => c.waypoints.Count >= 2))
            {
                var from = graph.GetNodeData(conn.fromId).localPosition;
                var to = graph.GetNodeData(conn.toId).localPosition;
                Vector3 first = conn.waypoints[0], last = conn.waypoints[^1];
                float forward = Vector3.Distance(first, from) + Vector3.Distance(last, to);
                float backward = Vector3.Distance(first, to) + Vector3.Distance(last, from);
                Assert.Less(forward, backward, $"{conn.fromId}->{conn.toId}");
            }
        }

        [Test]
        public void Save_PrefabHasFloorsNoStraightPaths()
        {
            var r = Sample();
            SaveOk(r);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GenSaver.Paths(Level, Root).prefab);
            var floors = prefab.transform.Find("GraphToMap_Floors");
            Assert.IsNotNull(floors);
            Assert.AreEqual(r.Layout.Plan.Cells.Count, floors.childCount);
            Assert.IsNull(prefab.transform.Find("Paths"));
            Assert.AreEqual(13, prefab.GetComponentsInChildren<MapNode>(true).Length);
        }

        [Test]
        public void Save_ConfigCarriesPower()
        {
            var r = Sample();
            SaveOk(r);
            var config = AssetDatabase.LoadAssetAtPath<LevelConfigSO>(GenSaver.Paths(Level, Root).level);
            string boss = r.NodeIdByLabel["BOSS"];
            Assert.AreEqual(28, config.spawnConfigs.First(s => s.nodeId == boss).entities[0].powerOverride);
            Assert.AreEqual(100, config.playerStartPower);
            Assert.IsFalse(config.spawnConfigs.Any(s => s.nodeId == "Node_1"));
        }

        [Test]
        public void Save_ExistingFile_BlocksAll()
        {
            var (level, graph, prefab) = GenSaver.Paths(Level, Root);
            Directory.CreateDirectory(Path.GetDirectoryName(level)!);
            AssetDatabase.Refresh();
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<LevelConfigSO>(), level);
            Assert.IsFalse(GraphToMapSaver.Save(Sample(), Cfg, out string error, Root, addressable: false));
            StringAssert.Contains("Level_981", error);
            Assert.IsFalse(File.Exists(graph));
            Assert.IsFalse(File.Exists(prefab));
        }
    }
}
