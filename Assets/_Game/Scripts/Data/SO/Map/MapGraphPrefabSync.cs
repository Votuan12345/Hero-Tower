#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using HeroTower.Level;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Map
{
    public sealed class LevelConfigGhosts
    {
        public LevelConfigSO Config;
        public List<string> Spawns = new();
        public List<string> IntroCameraNodes = new();
        public bool StartNodeMissing;

        public bool HasCleanable => Spawns.Count > 0 || IntroCameraNodes.Count > 0;
    }

    // Node thật = node trong prefab map (MapController). Phần SO (graph + LevelConfig) không có node thật tương ứng là dữ liệu thừa.
    public sealed class GraphPrefabReport
    {
        public string Error;
        public string PrefabName;
        public HashSet<string> PrefabNodeIds = new();
        public List<string> GhostNodes = new();
        public List<(string from, string to)> GhostLinks = new();
        public List<(string from, string to)> GhostConnections = new();
        public List<string> NotInGraph = new();
        public List<LevelConfigGhosts> Configs = new();

        public bool HasCleanable => GhostNodes.Count > 0 || GhostLinks.Count > 0 || GhostConnections.Count > 0
                                    || Configs.Any(c => c.HasCleanable);
    }

    public static class MapGraphPrefabSync
    {
        // Máy thật load prefab Addressable; Editor prefab chỉ dùng khi chưa có Addressable. Hai prefab khác nhau → không đoán.
        public static MapController ResolvePrefab(MapGraphSO graph, out string error)
        {
            error = null;
            if (graph == null) { error = "Chưa có MapGraphSO."; return null; }

            var editorMap = graph.MapPrefabEditor;
            MapController addressableMap = null;
            var reference = graph.MapPrefabReference;
            if (reference != null && reference.RuntimeKeyIsValid())
            {
                var go = reference.editorAsset as GameObject;
                addressableMap = go != null ? go.GetComponent<MapController>() : null;
                if (addressableMap == null)
                {
                    error = $"Map Prefab Reference (Addressable) của '{graph.name}' không trỏ tới prefab có MapController.";
                    return null;
                }
            }

            if (addressableMap != null && editorMap != null && addressableMap != editorMap)
            {
                error = $"Prefab Addressable ('{addressableMap.name}') khác Map Prefab Editor ('{editorMap.name}') — sửa cho trùng rồi kiểm tra lại.";
                return null;
            }

            var map = addressableMap != null ? addressableMap : editorMap;
            if (map == null)
                error = $"'{graph.name}' chưa gán prefab map (Addressable lẫn Editor).";
            return map;
        }

        // Như MapController.Initialize: allNodes rỗng thì tự lấy node con.
        public static HashSet<string> ReadNodeIds(MapController map)
        {
            var nodes = map.GetAllNodes()?.Where(n => n != null).ToList() ?? new List<MapNode>();
            if (nodes.Count == 0)
                nodes = map.GetComponentsInChildren<MapNode>(true).ToList();

            return new HashSet<string>(nodes.Where(n => !string.IsNullOrEmpty(n.NodeId)).Select(n => n.NodeId));
        }

        public static List<LevelConfigSO> FindConfigsUsing(MapGraphSO graph)
        {
            var result = new List<LevelConfigSO>();
            foreach (var guid in AssetDatabase.FindAssets("t:LevelConfigSO"))
            {
                var config = AssetDatabase.LoadAssetAtPath<LevelConfigSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (config != null && config.mapGraphSO == graph)
                    result.Add(config);
            }

            return result;
        }

        public static GraphPrefabReport Check(MapGraphSO graph)
        {
            var map = ResolvePrefab(graph, out var error);
            if (map == null)
                return new GraphPrefabReport { Error = error };

            var report = Analyze(graph, ReadNodeIds(map), FindConfigsUsing(graph));
            report.PrefabName = map.name;
            return report;
        }

        public static GraphPrefabReport Analyze(MapGraphSO graph, ISet<string> prefabIds, IEnumerable<LevelConfigSO> configs)
        {
            var report = new GraphPrefabReport { PrefabNodeIds = new HashSet<string>(prefabIds) };
            var graphIds = new HashSet<string>(graph.Nodes.Where(n => n != null && !string.IsNullOrEmpty(n.id)).Select(n => n.id));

            report.GhostNodes = graphIds.Where(id => !prefabIds.Contains(id)).OrderBy(id => id, Natural).ToList();
            report.NotInGraph = prefabIds.Where(id => !graphIds.Contains(id)).OrderBy(id => id, Natural).ToList();

            foreach (var node in graph.Nodes)
            {
                if (node == null || !prefabIds.Contains(node.id ?? "")) continue;
                foreach (var neighbor in node.neighborIds.Where(nb => !prefabIds.Contains(nb ?? "")).Distinct())
                {
                    // Neighbor là node SO thừa → xoá node đó đã gỡ link; chỉ liệt kê link tới id không có ở đâu cả.
                    if (!graphIds.Contains(neighbor ?? ""))
                        report.GhostLinks.Add((node.id, neighbor));
                }
            }

            foreach (var c in graph.Connections)
            {
                if (c == null) continue;
                bool endpointsReal = prefabIds.Contains(c.fromId ?? "") && prefabIds.Contains(c.toId ?? "");
                bool ghostEndpointCleaned = report.GhostNodes.Contains(c.fromId) || report.GhostNodes.Contains(c.toId);
                if (ghostEndpointCleaned) continue;

                bool linked = endpointsReal && (graph.HasConnection(c.fromId, c.toId) || graph.HasConnection(c.toId, c.fromId));
                if (!linked)
                    report.GhostConnections.Add((c.fromId, c.toId));
            }

            foreach (var config in configs.Where(c => c != null).Distinct())
            {
                var ghosts = new LevelConfigGhosts
                {
                    Config = config,
                    StartNodeMissing = !prefabIds.Contains(config.playerStartNodeId ?? "")
                };

                if (config.spawnConfigs != null)
                    ghosts.Spawns = config.spawnConfigs.Where(s => s != null && !prefabIds.Contains(s.nodeId ?? ""))
                        .Select(s => string.IsNullOrEmpty(s.nodeId) ? "(nodeId rỗng)" : s.nodeId).ToList();
                if (config.introCameraNodeIds != null)
                    ghosts.IntroCameraNodes = config.introCameraNodeIds.Where(id => !prefabIds.Contains(id ?? "")).ToList();

                if (ghosts.HasCleanable || ghosts.StartNodeMissing)
                    report.Configs.Add(ghosts);
            }

            return report;
        }

        // Xoá mọi dữ liệu thừa trong graph + các LevelConfig dùng graph. playerStartNodeId sai không tự sửa (phải chọn lại bằng tay).
        public static void Clean(MapGraphSO graph, GraphPrefabReport report)
        {
            var targets = new List<Object> { graph };
            targets.AddRange(report.Configs.Where(c => c.HasCleanable).Select(c => (Object)c.Config));
            Undo.RecordObjects(targets.ToArray(), "Xoá node thừa so với prefab");

            foreach (var id in report.GhostNodes)
                graph.RemoveNode(id);
            foreach (var (from, to) in report.GhostLinks)
                graph.RemoveConnection(from, to);
            foreach (var (from, to) in report.GhostConnections)
                graph.RemoveConnection(from, to);

            foreach (var ghosts in report.Configs.Where(c => c.HasCleanable))
            {
                var config = ghosts.Config;
                config.spawnConfigs?.RemoveAll(s => s == null || !report.PrefabNodeIds.Contains(s.nodeId ?? ""));
                config.introCameraNodeIds?.RemoveAll(id => !report.PrefabNodeIds.Contains(id ?? ""));
            }

            foreach (var target in targets)
            {
                EditorUtility.SetDirty(target);
                if (AssetDatabase.Contains(target))
                    AssetDatabase.SaveAssetIfDirty(target);
            }
        }

        // Panel dùng chung cho inspector MapGraphSO và LevelConfigSO.
        public static GraphPrefabReport DrawPanel(MapGraphSO graph, GraphPrefabReport cached)
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Đối chiếu node với Prefab", EditorStyles.boldLabel);

            using (new EditorGUI.DisabledScope(graph == null))
            {
                if (GUILayout.Button("Kiểm tra node / đường thừa so với Prefab"))
                    cached = Check(graph);
            }

            if (cached == null) return null;

            if (cached.Error != null)
            {
                EditorGUILayout.HelpBox(cached.Error, MessageType.Error);
                return cached;
            }

            var lines = Describe(cached);
            if (lines.Count == 0)
            {
                EditorGUILayout.HelpBox($"✓ Khớp prefab '{cached.PrefabName}' ({cached.PrefabNodeIds.Count} node) — không có gì thừa.", MessageType.Info);
                return cached;
            }

            EditorGUILayout.HelpBox($"Prefab '{cached.PrefabName}' có {cached.PrefabNodeIds.Count} node thật.\n• " + string.Join("\n• ", lines),
                cached.HasCleanable ? MessageType.Warning : MessageType.Info);

            if (cached.HasCleanable)
            {
                var old = GUI.backgroundColor;
                GUI.backgroundColor = new Color(1f, 0.55f, 0.5f);
                if (GUILayout.Button("Xoá hết phần thừa (graph + LevelConfig)", GUILayout.Height(24))
                    && EditorUtility.DisplayDialog("Xoá dữ liệu thừa",
                        "Xoá khỏi SO (có thể Ctrl+Z):\n• " + string.Join("\n• ", lines.Where(l => !l.StartsWith("Prefab có") && !l.Contains("start node"))),
                        "Xoá", "Huỷ"))
                {
                    Clean(graph, cached);
                    cached = Check(graph);
                }

                GUI.backgroundColor = old;
            }

            return cached;
        }

        public static List<string> Describe(GraphPrefabReport report)
        {
            var lines = new List<string>();
            if (report.GhostNodes.Count > 0)
                lines.Add($"Graph có {report.GhostNodes.Count} node không có trong prefab: {string.Join(", ", report.GhostNodes)} (xoá cả vị trí, hàng xóm, đường đi).");
            foreach (var (from, to) in report.GhostLinks)
                lines.Add($"Node {from} có hàng xóm '{to}' không tồn tại.");
            foreach (var (from, to) in report.GhostConnections)
                lines.Add($"Đường kéo {from}↔{to} thừa (không có node thật hoặc không có link).");
            foreach (var c in report.Configs)
            {
                if (c.Spawns.Count > 0)
                    lines.Add($"{c.Config.name}: spawn ở node không có trong prefab: {string.Join(", ", c.Spawns)} (xoá cả entity).");
                if (c.IntroCameraNodes.Count > 0)
                    lines.Add($"{c.Config.name}: intro camera node thừa: {string.Join(", ", c.IntroCameraNodes)}.");
                if (c.StartNodeMissing)
                    lines.Add($"{c.Config.name}: start node '{c.Config.playerStartNodeId}' không có trong prefab — phải chọn lại bằng tay.");
            }

            if (report.NotInGraph.Count > 0)
                lines.Add($"Prefab có node chưa có trong graph: {string.Join(", ", report.NotInGraph)} — mở Map Graph Editor bấm Sync Nodes.");
            return lines;
        }

        private static readonly IComparer<string> Natural = Comparer<string>.Create((a, b) => EditorUtility.NaturalCompare(a ?? "", b ?? ""));
    }
}
#endif
