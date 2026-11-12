#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeroTower.Level;
using HeroTower.Map;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor
{
    public enum QuickAssetState { New, Exists, Missing }

    public sealed class QuickCreateRequest
    {
        public int Level;
        public int NodeCount = 1;
        public QuickLevelFolders Folders = QuickLevelFolders.Default();
        public HashSet<QuickAssetKind> Create = new();
        public GameObject ReferenceMap;
        public QuickLevelSet Set = QuickLevelSet.Normal;
    }

    public sealed class QuickCreateResult
    {
        public bool Ok;
        public List<string> Errors = new();
        public List<string> Warnings = new();
        public LevelConfigSO Config;
        public MapGraphSO Graph;
        public MapLayoutSO Layout;
        public GameObject Prefab;
    }

    public static class QuickLevelCreator
    {
        private const int DefaultStartPower = 2;
        private const float DefaultNodeRadius = 3f;

        public static string PathOf(QuickCreateRequest r, QuickAssetKind kind) =>
            QuickLevelBuilder.AssetPath(r.Folders.Get(kind), kind, r.Level, r.Set);

        // Prefab TapJoy cũ được tạo dạng Variant ("Map_LevelN_TJ Variant.prefab") → coi là đã có.
        public static string ExistingPath(QuickCreateRequest r, QuickAssetKind kind)
        {
            var path = PathOf(r, kind);
            if (File.Exists(path)) return path;
            if (kind != QuickAssetKind.Prefab || r.Set != QuickLevelSet.TapJoy) return null;
            var variant = path.Substring(0, path.Length - ".prefab".Length) + " Variant.prefab";
            return File.Exists(variant) ? variant : null;
        }

        public static QuickAssetState State(QuickCreateRequest r, QuickAssetKind kind)
        {
            if (ExistingPath(r, kind) != null) return QuickAssetState.Exists;
            return r.Create.Contains(kind) ? QuickAssetState.New : QuickAssetState.Missing;
        }

        public static QuickCreateResult Create(QuickCreateRequest r)
        {
            var result = new QuickCreateResult();
            foreach (var kind in r.Create.Where(k => State(r, k) == QuickAssetState.Exists))
                result.Errors.Add($"Đã có file, không ghi đè: {ExistingPath(r, kind)}");
            foreach (var kind in r.Create.Where(k => !IsUnderAssets(r.Folders.Get(k))))
                result.Errors.Add($"Thư mục phải nằm trong Assets: {r.Folders.Get(kind)}");
            if (result.Errors.Count > 0) return result;

            foreach (var kind in r.Create)
                EnsureFolder(r.Folders.Get(kind).Replace('\\', '/').TrimEnd('/'));

            result.Graph = r.Create.Contains(QuickAssetKind.Graph) ? CreateGraph(r) : LoadExisting<MapGraphSO>(r, QuickAssetKind.Graph, result);
            result.Prefab = r.Create.Contains(QuickAssetKind.Prefab) ? CreatePrefab(r, result.Graph, result) : LoadExisting<GameObject>(r, QuickAssetKind.Prefab, result);
            if (result.Errors.Count > 0) return result;

            result.Layout = r.Create.Contains(QuickAssetKind.Layout) ? CreateLayout(r) : LoadExisting<MapLayoutSO>(r, QuickAssetKind.Layout, result);
            result.Config = r.Create.Contains(QuickAssetKind.Level) ? CreateConfig(r, result.Graph) : LoadExisting<LevelConfigSO>(r, QuickAssetKind.Level, result);

            // Gán sau mọi CreateAsset rồi lưu ngay: CreateAsset vào đường dẫn từng bị xoá có thể nạp lại graph từ đĩa, làm mất thay đổi chưa lưu.
            bool linkChanged = r.Create.Contains(QuickAssetKind.Graph) || r.Create.Contains(QuickAssetKind.Prefab);
            if (result.Graph != null && result.Prefab != null && linkChanged)
            {
                var graph = new SerializedObject(result.Graph);
                graph.FindProperty("mapPrefabEditor").objectReferenceValue = result.Prefab.GetComponent<MapController>();
                graph.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(result.Graph);
            }

            AssetDatabase.SaveAssets();
            result.Ok = true;
            return result;
        }

        public static GameObject PlaceInScene(GameObject prefab)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position = Vector3.zero;
            Undo.RegisterCreatedObjectUndo(instance, "Place quick level map");
            return instance;
        }

        private static T LoadExisting<T>(QuickCreateRequest r, QuickAssetKind kind, QuickCreateResult result) where T : Object
        {
            var path = ExistingPath(r, kind);
            var asset = path != null ? AssetDatabase.LoadAssetAtPath<T>(path) : null;
            if (asset == null) result.Warnings.Add($"Không tạo và chưa có file, ref để trống: {PathOf(r, kind)}");
            return asset;
        }

        private static MapGraphSO CreateGraph(QuickCreateRequest r)
        {
            var graph = ScriptableObject.CreateInstance<MapGraphSO>();
            foreach (var (id, pos) in QuickLevelBuilder.Nodes(r.NodeCount, QuickLevelBuilder.DefaultStep))
                graph.AddOrUpdateNode(id, pos);
            foreach (var (from, to) in QuickLevelBuilder.ChainEdges(Mathf.Max(1, r.NodeCount)))
                graph.AddConnection(from, to);
            AssetDatabase.CreateAsset(graph, PathOf(r, QuickAssetKind.Graph));
            return graph;
        }

        private static LevelConfigSO CreateConfig(QuickCreateRequest r, MapGraphSO graph)
        {
            var config = ScriptableObject.CreateInstance<LevelConfigSO>();
            config.levelId = r.Level - 1;
            config.mapGraphSO = graph;
            config.playerStartNodeId = QuickLevelBuilder.NodeId(1);
            config.playerStartPower = DefaultStartPower;
            config.spawnConfigs = new List<NodeSpawnConfig>();
            AssetDatabase.CreateAsset(config, PathOf(r, QuickAssetKind.Level));
            return config;
        }

        private static MapLayoutSO CreateLayout(QuickCreateRequest r)
        {
            var layout = ScriptableObject.CreateInstance<MapLayoutSO>();
            layout.cellWidth = 1f;
            layout.cellHeight = 0.5f;
            AssetDatabase.CreateAsset(layout, PathOf(r, QuickAssetKind.Layout));
            return layout;
        }

        private static GameObject CreatePrefab(QuickCreateRequest r, MapGraphSO graph, QuickCreateResult result)
        {
            var findAllNodes = typeof(MapController).GetMethod("FindAllNodes", BindingFlags.Instance | BindingFlags.NonPublic);
            if (findAllNodes == null)
            {
                result.Errors.Add("Không tìm thấy hàm MapController.FindAllNodes — đã đổi tên?");
                return null;
            }

            var nodes = graph != null
                ? graph.Nodes.Select(n => (n.id, n.localPosition)).ToList()
                : QuickLevelBuilder.Nodes(r.NodeCount, QuickLevelBuilder.DefaultStep).ToList();

            var refController = r.ReferenceMap != null ? r.ReferenceMap.GetComponent<MapController>() : null;
            var refCollider = r.ReferenceMap != null
                ? r.ReferenceMap.GetComponentsInChildren<MapNode>(true).Select(n => n.GetComponent<CircleCollider2D>()).FirstOrDefault(c => c != null)
                : null;
            float radius = refCollider != null ? refCollider.radius : DefaultNodeRadius;
            var powerDisplay = refController != null
                ? new SerializedObject(refController).FindProperty("powerDisplayPrefab").objectReferenceValue as PowerDisplay
                : null;
            if (powerDisplay == null) result.Warnings.Add("Map mẫu không có PowerDisplay — node sẽ không hiện số.");

            var root = new GameObject($"Map_Level{r.Level}{QuickLevelBuilder.Suffix(r.Set)}");
            try
            {
                var controller = root.AddComponent<MapController>();
                var nodesRoot = new GameObject("Nodes").transform;
                nodesRoot.SetParent(root.transform, false);
                foreach (var (id, pos) in nodes)
                {
                    var go = new GameObject(id);
                    go.transform.SetParent(nodesRoot, false);
                    go.transform.localPosition = pos;
                    var node = go.AddComponent<MapNode>();
                    go.AddComponent<CircleCollider2D>().radius = radius;
                    var so = new SerializedObject(node);
                    so.FindProperty("nodeId").stringValue = id;
                    so.FindProperty("clusterStep").floatValue = 0.3f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    if (powerDisplay != null && PrefabUtility.InstantiatePrefab(powerDisplay.gameObject, go.transform) is GameObject display)
                    {
                        display.name = powerDisplay.name;
                        display.transform.localPosition = Vector3.zero;
                        node.AssignPowerDisplay(display.GetComponent<PowerDisplay>());
                    }
                }

                var map = new SerializedObject(controller);
                map.FindProperty("powerDisplayPrefab").objectReferenceValue = powerDisplay;
                map.ApplyModifiedPropertiesWithoutUndo();
                // FindAllNodes đổi tên node thành Node_1..N theo thứ tự con → chỉ gọi khi id graph đúng dãy đó, không thì lệch id với graph.
                if (nodes.Select(n => n.Item1).SequenceEqual(nodes.Select((_, i) => QuickLevelBuilder.NodeId(i + 1))))
                {
                    findAllNodes.Invoke(controller, null);
                }
                else
                {
                    var list = map.FindProperty("allNodes");
                    var all = root.GetComponentsInChildren<MapNode>(true);
                    list.arraySize = all.Length;
                    for (int i = 0; i < all.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
                    map.ApplyModifiedPropertiesWithoutUndo();
                }
                var saved = PrefabUtility.SaveAsPrefabAsset(root, PathOf(r, QuickAssetKind.Prefab));
                if (saved == null) result.Errors.Add($"Lưu prefab thất bại: {PathOf(r, QuickAssetKind.Prefab)}");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static bool IsUnderAssets(string folder)
        {
            var f = (folder ?? string.Empty).Replace('\\', '/').TrimEnd('/');
            return f == "Assets" || f.StartsWith("Assets/");
        }

        private static void EnsureFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder)) return;
            var parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
#endif
