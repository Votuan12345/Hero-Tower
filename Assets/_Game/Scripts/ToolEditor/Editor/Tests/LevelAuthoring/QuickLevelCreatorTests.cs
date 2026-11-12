using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeroTower.Editor;
using HeroTower.Map;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Tests.LevelAuthoring
{
    public class QuickLevelCreatorTests
    {
        private const string Root = "Assets/_Game/ZZ_QuickTest";
        private const int Level = 981;

        [TearDown]
        public void TearDown() => AssetDatabase.DeleteAsset(Root);

        private static QuickCreateRequest Req(int nodes = 1, QuickAssetKind? only = null, QuickAssetKind? except = null)
        {
            var all = new[] { QuickAssetKind.Level, QuickAssetKind.Graph, QuickAssetKind.Layout, QuickAssetKind.Prefab };
            return new QuickCreateRequest
            {
                Level = Level,
                NodeCount = nodes,
                Folders = new QuickLevelFolders { Level = Root + "/Levels", Graph = Root + "/Maps", Layout = Root + "/Layouts", Prefab = Root + "/Prefabs" },
                Create = new HashSet<QuickAssetKind>(all.Where(k => (only == null || k == only) && k != except)),
                ReferenceMap = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Maps/MapNormal/Map_Level20.prefab")
            };
        }

        [Test]
        public void CreateAll_LinksEverything()
        {
            var r = QuickLevelCreator.Create(Req(nodes: 4));
            Assert.IsTrue(r.Ok, string.Join("\n", r.Errors));
            Assert.AreEqual(980, r.Config.levelId);
            Assert.AreSame(r.Graph, r.Config.mapGraphSO);
            Assert.AreEqual("Node_1", r.Config.playerStartNodeId);
            Assert.AreEqual(2, r.Config.playerStartPower);
            Assert.AreEqual(4, r.Graph.Nodes.Count);
            Assert.AreEqual(3, r.Graph.Connections.Count);
            var controller = r.Prefab.GetComponent<MapController>();
            Assert.AreSame(controller, r.Graph.MapPrefabEditor);
            Assert.AreEqual(4, controller.GetAllNodes().Count());
            Assert.IsTrue(controller.GetAllNodes().All(n => n.GetComponent<CircleCollider2D>() != null));
            Assert.IsNotNull(r.Layout);
            Assert.AreEqual(0.5f, r.Layout.cellHeight);
            Assert.IsTrue(File.Exists(Root + "/Levels/Level_981.asset"));
            Assert.IsTrue(File.Exists(Root + "/Layouts/MapLayout_981.asset"));
        }

        private static QuickCreateRequest TjReq(QuickAssetKind? only = null)
        {
            var r = Req(only: only);
            r.Set = QuickLevelSet.TapJoy;
            r.Folders = new QuickLevelFolders { Level = Root + "/TJ/Levels", Graph = Root + "/TJ/Maps", Layout = Root + "/Layouts", Prefab = Root + "/TJ/Prefabs" };
            return r;
        }

        [Test]
        public void TapJoy_CreatesSuffixedFiles()
        {
            var r = QuickLevelCreator.Create(TjReq());
            Assert.IsTrue(r.Ok, string.Join("\n", r.Errors));
            Assert.IsTrue(File.Exists(Root + "/TJ/Levels/Level_981_TJ.asset"));
            Assert.IsTrue(File.Exists(Root + "/TJ/Maps/MapGraph_Layout_981_TJ.asset"));
            Assert.IsTrue(File.Exists(Root + "/Layouts/MapLayout_981_TJ.asset"));
            Assert.IsTrue(File.Exists(Root + "/TJ/Prefabs/Map_Level981_TJ.prefab"));
            Assert.AreEqual(980, r.Config.levelId);
            Assert.AreSame(r.Graph, r.Config.mapGraphSO);
        }

        [Test]
        public void NormalExists_TapJoyStillNew()
        {
            Assert.IsTrue(QuickLevelCreator.Create(Req()).Ok);
            Assert.AreEqual(QuickAssetState.New, QuickLevelCreator.State(TjReq(), QuickAssetKind.Level));
            Assert.IsTrue(QuickLevelCreator.Create(TjReq()).Ok);
            Assert.IsFalse(QuickLevelCreator.Create(TjReq()).Ok);
        }

        [Test]
        public void TapJoy_VariantPrefabCountsAsExisting()
        {
            Directory.CreateDirectory(Root + "/TJ/Prefabs");
            AssetDatabase.Refresh();
            var go = new GameObject("x");
            go.AddComponent<MapController>();
            PrefabUtility.SaveAsPrefabAsset(go, Root + "/TJ/Prefabs/Map_Level981_TJ Variant.prefab");
            Object.DestroyImmediate(go);

            Assert.AreEqual(QuickAssetState.Exists, QuickLevelCreator.State(TjReq(), QuickAssetKind.Prefab));
            var r = QuickLevelCreator.Create(TjReq(only: QuickAssetKind.Graph));
            Assert.IsTrue(r.Ok, string.Join("\n", r.Errors));
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/TJ/Prefabs/Map_Level981_TJ Variant.prefab").GetComponent<MapController>(), r.Graph.MapPrefabEditor);
        }

        [Test]
        public void PlaceInScene_InstanceAtOrigin()
        {
            var r = QuickLevelCreator.Create(Req(nodes: 2));
            var instance = QuickLevelCreator.PlaceInScene(r.Prefab);
            try
            {
                Assert.AreEqual(Vector3.zero, instance.transform.position);
                Assert.AreSame(r.Prefab, PrefabUtility.GetCorrespondingObjectFromSource(instance));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void CheckedExisting_BlocksWholeCreate()
        {
            Assert.IsTrue(QuickLevelCreator.Create(Req(only: QuickAssetKind.Graph)).Ok);
            var r = QuickLevelCreator.Create(Req());
            Assert.IsFalse(r.Ok);
            Assert.IsNotEmpty(r.Errors);
            Assert.IsFalse(File.Exists(Root + "/Levels/Level_981.asset"));
            Assert.IsFalse(File.Exists(Root + "/Prefabs/Map_Level981.prefab"));
        }

        [Test]
        public void UncheckedExisting_GraphReused()
        {
            var first = QuickLevelCreator.Create(Req(nodes: 2, only: QuickAssetKind.Graph));
            var r = QuickLevelCreator.Create(Req(nodes: 5, except: QuickAssetKind.Graph));
            Assert.IsTrue(r.Ok, string.Join("\n", r.Errors));
            Assert.AreEqual(first.Graph, r.Graph);
            Assert.AreSame(r.Graph, r.Config.mapGraphSO);
            var controller = r.Prefab.GetComponent<MapController>();
            Assert.AreEqual(2, controller.GetAllNodes().Count());
            Assert.AreSame(controller, r.Graph.MapPrefabEditor);
        }

        [Test]
        public void ReusedGraph_NonSequentialIds_Kept()
        {
            var first = QuickLevelCreator.Create(Req(nodes: 1, only: QuickAssetKind.Graph));
            first.Graph.RemoveNode("Node_1");
            first.Graph.AddOrUpdateNode("Node_3", Vector3.zero);
            first.Graph.AddOrUpdateNode("Node_7", new Vector3(6, 3, 0));
            first.Graph.AddConnection("Node_3", "Node_7");
            EditorUtility.SetDirty(first.Graph);
            AssetDatabase.SaveAssets();

            var r = QuickLevelCreator.Create(Req(except: QuickAssetKind.Graph));
            Assert.IsTrue(r.Ok, string.Join("\n", r.Errors));
            var ids = r.Prefab.GetComponent<MapController>().GetAllNodes().Select(n => n.NodeId).OrderBy(x => x);
            CollectionAssert.AreEqual(new[] { "Node_3", "Node_7" }, ids);
        }

        [Test]
        public void NewGraph_ExistingPrefab_Linked()
        {
            var first = QuickLevelCreator.Create(Req(nodes: 2, only: QuickAssetKind.Prefab));
            var r = QuickLevelCreator.Create(Req(nodes: 2, except: QuickAssetKind.Prefab));
            Assert.IsTrue(r.Ok, string.Join("\n", r.Errors));
            Assert.AreSame(first.Prefab.GetComponent<MapController>(), r.Graph.MapPrefabEditor);
        }

        [Test]
        public void FolderOutsideAssets_BlocksBeforeWrites()
        {
            var req = Req();
            req.Folders.Level = "_Game/ZZ_QuickTest/Levels";
            var r = QuickLevelCreator.Create(req);
            Assert.IsFalse(r.Ok);
            Assert.IsNotEmpty(r.Errors);
            Assert.IsFalse(File.Exists(Root + "/Maps/MapGraph_Layout_981.asset"));
        }

        [Test]
        public void UncheckedMissing_WarnsAndLeavesNull()
        {
            var r = QuickLevelCreator.Create(Req(except: QuickAssetKind.Graph));
            Assert.IsTrue(r.Ok, string.Join("\n", r.Errors));
            Assert.IsNull(r.Config.mapGraphSO);
            Assert.IsNotEmpty(r.Warnings);
        }

        [Test]
        public void States_Reported()
        {
            Assert.AreEqual(QuickAssetState.New, QuickLevelCreator.State(Req(), QuickAssetKind.Level));
            Assert.AreEqual(QuickAssetState.Missing, QuickLevelCreator.State(Req(except: QuickAssetKind.Level), QuickAssetKind.Level));
            QuickLevelCreator.Create(Req(only: QuickAssetKind.Level));
            Assert.AreEqual(QuickAssetState.Exists, QuickLevelCreator.State(Req(), QuickAssetKind.Level));
        }
    }
}
