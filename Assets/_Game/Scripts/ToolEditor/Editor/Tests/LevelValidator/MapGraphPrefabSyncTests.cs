using System.Collections.Generic;
using System.Linq;
using HeroTower.Level;
using HeroTower.Map;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.LevelValidation
{
    public class MapGraphPrefabSyncTests
    {
        private MapGraphSO _graph;
        private LevelConfigSO _config;
        private readonly HashSet<string> _prefab = new() { "A", "B", "C" };

        [SetUp]
        public void SetUp()
        {
            _graph = ScriptableObject.CreateInstance<MapGraphSO>();
            foreach (var id in new[] { "A", "B", "C", "G" })
                _graph.AddOrUpdateNode(id, Vector3.zero);
            _graph.AddConnection("A", "B");
            _graph.AddConnection("B", "C");
            _graph.AddConnection("C", "G");

            _config = ScriptableObject.CreateInstance<LevelConfigSO>();
            _config.mapGraphSO = _graph;
            _config.playerStartNodeId = "A";
            _config.spawnConfigs = new List<NodeSpawnConfig>
            {
                new() { nodeId = "B" },
                new() { nodeId = "G" }
            };
            _config.introCameraNodeIds = new List<string> { "C", "G" };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_graph);
            Object.DestroyImmediate(_config);
        }

        [Test]
        public void Analyze_FindsGhostNodeAndConfigData()
        {
            var report = MapGraphPrefabSync.Analyze(_graph, _prefab, new[] { _config });

            CollectionAssert.AreEqual(new[] { "G" }, report.GhostNodes);
            Assert.AreEqual(1, report.Configs.Count);
            CollectionAssert.AreEqual(new[] { "G" }, report.Configs[0].Spawns);
            CollectionAssert.AreEqual(new[] { "G" }, report.Configs[0].IntroCameraNodes);
            Assert.IsFalse(report.Configs[0].StartNodeMissing);
            Assert.IsTrue(report.HasCleanable);
        }

        [Test]
        public void Clean_RemovesGhostEverywhere()
        {
            var report = MapGraphPrefabSync.Analyze(_graph, _prefab, new[] { _config });
            MapGraphPrefabSync.Clean(_graph, report);

            Assert.IsFalse(_graph.HasNode("G"));
            Assert.IsFalse(_graph.GetNodeData("C").neighborIds.Contains("G"));
            Assert.IsNull(_graph.GetConnectionData("C", "G"));
            Assert.IsNotNull(_graph.GetConnectionData("A", "B"));
            CollectionAssert.AreEqual(new[] { "B" }, _config.spawnConfigs.Select(s => s.nodeId));
            CollectionAssert.AreEqual(new[] { "C" }, _config.introCameraNodeIds);

            var after = MapGraphPrefabSync.Analyze(_graph, _prefab, new[] { _config });
            Assert.IsFalse(after.HasCleanable);
        }

        [Test]
        public void Analyze_DanglingNeighborAndUnlinkedConnection()
        {
            _graph.GetNodeData("A").neighborIds.Add("Lost");
            _graph.RemoveConnection("B", "C");
            _graph.AddConnection("B", "C");
            _graph.GetNodeData("B").neighborIds.Remove("C");
            _graph.GetNodeData("C").neighborIds.Remove("B");

            var report = MapGraphPrefabSync.Analyze(_graph, _prefab, new[] { _config });

            CollectionAssert.Contains(report.GhostLinks, ("A", "Lost"));
            CollectionAssert.Contains(report.GhostConnections, ("B", "C"));

            MapGraphPrefabSync.Clean(_graph, report);
            Assert.IsFalse(_graph.GetNodeData("A").neighborIds.Contains("Lost"));
            Assert.IsNull(_graph.GetConnectionData("B", "C"));
        }

        [Test]
        public void Analyze_MissingStartNode_ReportedNotCleaned()
        {
            _config.playerStartNodeId = "G";
            var report = MapGraphPrefabSync.Analyze(_graph, _prefab, new[] { _config });
            Assert.IsTrue(report.Configs[0].StartNodeMissing);

            MapGraphPrefabSync.Clean(_graph, report);
            Assert.AreEqual("G", _config.playerStartNodeId);
        }

        [Test]
        public void Analyze_PrefabNodeMissingInGraph_Listed()
        {
            var report = MapGraphPrefabSync.Analyze(_graph, new HashSet<string> { "A", "B", "C", "G", "N" }, new[] { _config });
            CollectionAssert.AreEqual(new[] { "N" }, report.NotInGraph);
            Assert.IsFalse(report.HasCleanable);
        }
    }
}
