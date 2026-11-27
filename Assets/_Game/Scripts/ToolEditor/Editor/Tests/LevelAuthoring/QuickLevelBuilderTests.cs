using System.Linq;
using HeroTower.Editor;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.LevelAuthoring
{
    public class QuickLevelBuilderTests
    {
        [Test]
        public void FileNames_FollowLevelNumber()
        {
            Assert.AreEqual("Level_81.asset", QuickLevelBuilder.FileName(QuickAssetKind.Level, 81));
            Assert.AreEqual("MapGraph_Layout_81.asset", QuickLevelBuilder.FileName(QuickAssetKind.Graph, 81));
            Assert.AreEqual("MapLayout_81.asset", QuickLevelBuilder.FileName(QuickAssetKind.Layout, 81));
            Assert.AreEqual("Map_Level81.prefab", QuickLevelBuilder.FileName(QuickAssetKind.Prefab, 81));
        }

        [Test]
        public void FileNames_TapJoySuffix()
        {
            Assert.AreEqual("Level_81_TJ.asset", QuickLevelBuilder.FileName(QuickAssetKind.Level, 81, QuickLevelSet.TapJoy));
            Assert.AreEqual("MapGraph_Layout_81_TJ.asset", QuickLevelBuilder.FileName(QuickAssetKind.Graph, 81, QuickLevelSet.TapJoy));
            Assert.AreEqual("MapLayout_81_TJ.asset", QuickLevelBuilder.FileName(QuickAssetKind.Layout, 81, QuickLevelSet.TapJoy));
            Assert.AreEqual("Map_Level81_TJ.prefab", QuickLevelBuilder.FileName(QuickAssetKind.Prefab, 81, QuickLevelSet.TapJoy));
        }

        [Test]
        public void Defaults_TapJoyFolders()
        {
            var f = QuickLevelFolders.Default(QuickLevelSet.TapJoy);
            Assert.AreEqual("Assets/_Game/Data/Configs/TapJoy/Levels", f.Level);
            Assert.AreEqual("Assets/_Game/Data/Configs/TapJoy/MapGraphs", f.Graph);
            Assert.AreEqual("Assets/_Game/Data/Configs/Create Map/Map", f.Layout);
            Assert.AreEqual("Assets/_Game/Prefabs/Maps/MapTapJoy", f.Prefab);
        }

        [Test]
        public void AssetPath_TrimsTrailingSlash()
        {
            Assert.AreEqual("Assets/X/Level_5.asset", QuickLevelBuilder.AssetPath("Assets/X/", QuickAssetKind.Level, 5));
            Assert.AreEqual("Assets/X/Level_5.asset", QuickLevelBuilder.AssetPath("Assets\\X\\", QuickAssetKind.Level, 5));
        }

        [Test]
        public void Defaults_MatchProjectFolders()
        {
            var f = QuickLevelFolders.Default();
            Assert.AreEqual("Assets/_Game/Data/Configs/Normal/Levels", f.Level);
            Assert.AreEqual("Assets/_Game/Data/Configs/Normal/MapGraphs", f.Graph);
            Assert.AreEqual("Assets/_Game/Data/Configs/Create Map/Map", f.Layout);
            Assert.AreEqual("Assets/_Game/Prefabs/Maps/MapNormal", f.Prefab);
        }

        [Test]
        public void Nodes_StepAlongIsoAxis()
        {
            var n = QuickLevelBuilder.Nodes(3, QuickLevelBuilder.DefaultStep);
            CollectionAssert.AreEqual(new[] { "Node_1", "Node_2", "Node_3" }, n.Select(x => x.id));
            Assert.AreEqual(Vector3.zero, n[0].pos);
            Assert.AreEqual(new Vector3(12, 6, 0), n[2].pos);
        }

        [Test]
        public void SingleNode_NoEdges()
        {
            Assert.AreEqual(1, QuickLevelBuilder.Nodes(1, QuickLevelBuilder.DefaultStep).Count);
            Assert.AreEqual(0, QuickLevelBuilder.ChainEdges(1).Count);
            Assert.AreEqual(1, QuickLevelBuilder.Nodes(0, QuickLevelBuilder.DefaultStep).Count);
        }

        [Test]
        public void ChainEdges_LinkNeighbours()
        {
            CollectionAssert.AreEqual(new[] { ("Node_1", "Node_2"), ("Node_2", "Node_3") }, QuickLevelBuilder.ChainEdges(3));
        }
    }
}
