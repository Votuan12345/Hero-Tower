using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeroTower.Editor.LevelGenerator;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Level;
using HeroTower.Map;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Gen = HeroTower.Editor.LevelGenerator.LevelGenerator;

namespace HeroTower.Tests.LevelGenerator
{
    public class GenSaverTests
    {
        private const string Root = "Assets/_Game/ZZ_GenTest";
        private readonly List<GenVariant> _made = new();
        private LevelGeneratorConfigSO Cfg => LevelGeneratorConfigSO.LoadDefault();

        [TearDown]
        public void TearDown()
        {
            Gen.Discard(_made);
            _made.Clear();
            AssetDatabase.DeleteAsset(Root);
        }

        private (GenVariant v, GenRequest r) Passed()
        {
            var request = new GenRequest { LevelNumber = 981, NodeCount = 18, Fogs = 1, Seed = 1, Variants = 4 };
            var list = Gen.Generate(request, Cfg);
            _made.AddRange(list);
            var v = list.FirstOrDefault(x => x.Passed);
            Assert.IsNotNull(v, "Không có biến thể đạt để test lưu");
            return (v, request);
        }

        [Test]
        public void Paths_FollowConvention()
        {
            Assert.AreEqual(("Assets/_Game/Data/Configs/Normal/Levels/Level_81.asset",
                    "Assets/_Game/Data/Configs/Normal/MapGraphs/MapGraph_Layout_81.asset",
                    "Assets/_Game/Prefabs/Maps/MapNormal/Map_Level81.prefab"),
                GenSaver.Paths(81));
        }

        [Test]
        public void Conflicts_Level79Exists()
        {
            var conflicts = GenSaver.Conflicts(79);
            Assert.Contains("Assets/_Game/Data/Configs/Normal/Levels/Level_79.asset", conflicts);
            Assert.Contains("Assets/_Game/Prefabs/Maps/MapNormal/Map_Level79.prefab", conflicts);
        }

        [Test]
        public void Save_BlocksWhenOnlyPrefabExists()
        {
            var (v, r) = Passed();
            var paths = GenSaver.Paths(r.LevelNumber, Root);
            Directory.CreateDirectory(Path.GetDirectoryName(paths.prefab));
            File.WriteAllText(paths.prefab, "x");

            Assert.IsFalse(GenSaver.Save(v, r, Cfg, out string error, Root, addressable: false));
            StringAssert.Contains("Map_Level981.prefab", error);
            Assert.IsFalse(File.Exists(paths.level));
            Assert.IsFalse(File.Exists(paths.graph));
        }

        [Test]
        public void Save_RefusesNotPassed()
        {
            var (v, r) = Passed();
            v.Passed = false;
            Assert.IsFalse(GenSaver.Save(v, r, Cfg, out string error, Root, addressable: false));
            Assert.IsNotEmpty(error);
            Assert.IsFalse(File.Exists(GenSaver.Paths(r.LevelNumber, Root).level));
        }

        [Test]
        public void Save_ThenReaderRoundTrip()
        {
            var (v, r) = Passed();
            Assert.IsTrue(GenSaver.Save(v, r, Cfg, out string error, Root, addressable: false), error);

            var config = AssetDatabase.LoadAssetAtPath<LevelConfigSO>(GenSaver.Paths(r.LevelNumber, Root).level);
            var issues = new BalanceIssues();
            var level = BalanceLevelReader.Read(config, null, issues, includeRelics: false);
            Assert.IsEmpty(issues.Errors, string.Join("\n", issues.Errors));
            var phase = level.Phases.Single();
            Assert.AreEqual(v.Map.Nodes.Count, phase.Nodes.Count);
            foreach (var node in v.Map.Nodes.Values.Where(n => n.IsCombat))
                Assert.AreEqual(node.Value, phase.Nodes[node.Id].Entities[0].Value, node.Id);
            foreach (var fog in v.Map.Fogs)
            foreach (var id in fog.NodeIds)
                Assert.Contains(fog.TriggerId, phase.Nodes[id].FogTriggerIds);
        }

        [Test]
        public void Save_PrefabNodesMatchGraph()
        {
            var (v, r) = Passed();
            Assert.IsTrue(GenSaver.Save(v, r, Cfg, out string error, Root, addressable: false), error);

            var paths = GenSaver.Paths(r.LevelNumber, Root);
            var graph = AssetDatabase.LoadAssetAtPath<MapGraphSO>(paths.graph);
            Assert.IsNotNull(graph.MapPrefabEditor);
            var nodes = graph.MapPrefabEditor.GetComponentsInChildren<MapNode>(true);
            Assert.AreEqual(v.Map.Nodes.Count, nodes.Length);
            foreach (var node in nodes)
            {
                Assert.AreEqual(graph.GetNodeData(node.NodeId).localPosition, node.transform.localPosition, node.NodeId);
                Assert.IsNotNull(node.PowerDisplay, node.NodeId);
                Assert.IsNotNull(node.GetComponent<CircleCollider2D>(), node.NodeId);
            }
        }
    }
}
