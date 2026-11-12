using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeroTower.Entities;
using HeroTower.Map;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor.LevelGenerator
{
    public sealed class GenPrefabExtras
    {
        public bool DrawStraightPaths = true;
        public System.Action<GameObject, MapGraphSO> Build;
    }

    // Lưu biến thể ra LevelConfig / MapGraph / prefab demo (spec §9). Trùng file thì chặn cả 3, không ghi gì.
    public static class GenSaver
    {
        private static readonly Color PathColor = new(0.93f, 0.86f, 0.68f, 1f);
        private static readonly Color FogColor = new(0.35f, 0.38f, 0.45f, 0.85f);

        public static (string level, string graph, string prefab) Paths(int levelNumber, string root = "Assets/_Game") =>
            ($"{root}/Data/Configs/Normal/Levels/Level_{levelNumber}.asset",
                $"{root}/Data/Configs/Normal/MapGraphs/MapGraph_Layout_{levelNumber}.asset",
                $"{root}/Prefabs/Maps/MapNormal/Map_Level{levelNumber}.prefab");

        public static List<string> Conflicts(int levelNumber, string root = "Assets/_Game")
        {
            var (level, graph, prefab) = Paths(levelNumber, root);
            return new[] { level, graph, prefab }.Where(File.Exists).ToList();
        }

        public static bool Save(GenVariant v, GenRequest r, LevelGeneratorConfigSO cfg, out string error, string root = "Assets/_Game", bool addressable = true, GenPrefabExtras extras = null)
        {
            error = null;
            if (v == null || !v.Passed || v.Assets == null)
            {
                error = "Biến thể chưa ĐẠT, không lưu.";
                return false;
            }

            var conflicts = Conflicts(r.LevelNumber, root);
            if (conflicts.Count > 0)
            {
                error = "Đã có file, không ghi đè: " + string.Join(", ", conflicts);
                return false;
            }

            var paths = Paths(r.LevelNumber, root);
            foreach (var path in new[] { paths.level, paths.graph, paths.prefab })
                EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));

            AssetDatabase.CreateAsset(v.Assets.Graph, paths.graph);
            var prefab = BuildPrefab(v, r, cfg, paths.prefab, extras);

            var graph = new SerializedObject(v.Assets.Graph);
            graph.FindProperty("mapPrefabEditor").objectReferenceValue = prefab;
            graph.ApplyModifiedPropertiesWithoutUndo();
            if (addressable)
            {
                // Dùng lại đúng logic nút "Copy Editor Prefab To Addressable Ref" của MapGraphSO.
                typeof(MapGraphSO).GetMethod("CopyEditorPrefabToAddressableRef", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.Invoke(v.Assets.Graph, null);
            }

            AssetDatabase.CreateAsset(v.Assets.Config, paths.level);
            EditorUtility.SetDirty(v.Assets.Graph);
            EditorUtility.SetDirty(v.Assets.Config);
            AssetDatabase.SaveAssets();
            return true;
        }

        private static MapController BuildPrefab(GenVariant v, GenRequest r, LevelGeneratorConfigSO cfg, string path, GenPrefabExtras extras)
        {
            var reference = cfg.referenceMap;
            // Lấy bán kính collider của node mẫu đầu tiên có CircleCollider2D (so null kiểu Unity, không dùng "is {}").
            var refCollider = reference != null
                ? reference.GetComponentsInChildren<MapNode>(true).Select(n => n.GetComponent<CircleCollider2D>()).FirstOrDefault(c => c != null)
                : null;
            float radius = refCollider != null ? refCollider.radius : 3f;
            var powerDisplay = reference != null ? new SerializedObject(reference).FindProperty("powerDisplayPrefab").objectReferenceValue as PowerDisplay : null;
            var sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            float unit = sprite != null ? sprite.bounds.size.x : 1f;

            var root = new GameObject($"Map_Level{r.LevelNumber}");
            try
            {
                var controller = root.AddComponent<MapController>();
                var nodesRoot = new GameObject("Nodes").transform;
                nodesRoot.SetParent(root.transform, false);
                var nodes = new Dictionary<string, MapNode>();
                foreach (var data in v.Assets.Graph.Nodes)
                {
                    var go = new GameObject(data.id);
                    go.transform.SetParent(nodesRoot, false);
                    go.transform.localPosition = data.localPosition;
                    var node = go.AddComponent<MapNode>();
                    go.AddComponent<CircleCollider2D>().radius = radius;
                    var so = new SerializedObject(node);
                    so.FindProperty("nodeId").stringValue = data.id;
                    so.FindProperty("clusterStep").floatValue = 0.3f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    if (powerDisplay != null && PrefabUtility.InstantiatePrefab(powerDisplay.gameObject, go.transform) is GameObject display)
                    {
                        display.name = powerDisplay.name;
                        display.transform.localPosition = Vector3.zero;
                        node.AssignPowerDisplay(display.GetComponent<PowerDisplay>());
                    }

                    nodes[data.id] = node;
                }

                // Đường nối: sprite trắng kéo dài giữa hai node, hiện cả lúc chơi.
                var pathsRoot = new GameObject("Paths").transform;
                pathsRoot.SetParent(root.transform, false);
                foreach (var conn in extras == null || extras.DrawStraightPaths ? v.Assets.Graph.Connections : Enumerable.Empty<MapConnectionData>())
                {
                    Vector3 a = v.Assets.Graph.GetNodeData(conn.fromId).localPosition, b = v.Assets.Graph.GetNodeData(conn.toId).localPosition;
                    var line = Tile($"{conn.fromId}-{conn.toId}", pathsRoot, (a + b) / 2, sprite, PathColor, -100);
                    line.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
                    line.transform.localScale = new Vector3(Vector3.Distance(a, b) / unit, 1.2f / unit, 1);
                }

                // Sương mù: mỗi node bị phủ một ô vuông tạm, user thay bằng tile thật khi vẽ terrain.
                var fogs = new List<FogArea>();
                var fogRoot = new GameObject("Fogs").transform;
                fogRoot.SetParent(root.transform, false);
                foreach (var fog in v.Map.Fogs)
                {
                    var area = new GameObject($"Fog_{fog.TriggerId}").AddComponent<FogArea>();
                    area.transform.SetParent(fogRoot, false);
                    var visuals = new List<FogArea.FogTileVisual>();
                    foreach (var id in fog.NodeIds)
                    {
                        var tile = Tile("Tile_" + id, area.transform, v.Assets.Graph.GetNodeData(id).localPosition, sprite, FogColor, 100);
                        tile.transform.localScale = new Vector3(cfg.cellStepX * 1.4f / unit, cfg.cellStepY * 1.4f / unit, 1);
                        visuals.Add(new FogArea.FogTileVisual { renderer = tile, cell = v.Map.Nodes[id].Cell });
                    }

                    area.SetCoveredNodesEditor(fog.NodeIds.Select(id => nodes[id]).ToList());
                    area.SetRequiredTriggerIdsEditor(new List<int> { fog.TriggerId });
                    area.SetTileVisualsEditor(visuals);
                    fogs.Add(area);
                }

                var map = new SerializedObject(controller);
                SetList(map.FindProperty("allNodes"), nodes.Values.Cast<Object>().ToList());
                SetList(map.FindProperty("fogAreas"), fogs.Cast<Object>().ToList());
                map.FindProperty("powerDisplayPrefab").objectReferenceValue = powerDisplay;
                map.ApplyModifiedPropertiesWithoutUndo();

                if (extras != null && !extras.DrawStraightPaths) Object.DestroyImmediate(pathsRoot.gameObject);
                extras?.Build?.Invoke(root, v.Assets.Graph);
                var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
                return saved.GetComponent<MapController>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static SpriteRenderer Tile(string name, Transform parent, Vector3 position, Sprite sprite, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }

        private static void SetList(SerializedProperty list, List<Object> items)
        {
            list.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        private static void EnsureFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder)) return;
            EnsureFolder(Path.GetDirectoryName(folder)?.Replace('\\', '/'));
            AssetDatabase.CreateFolder(Path.GetDirectoryName(folder)?.Replace('\\', '/'), Path.GetFileName(folder));
        }
    }
}
