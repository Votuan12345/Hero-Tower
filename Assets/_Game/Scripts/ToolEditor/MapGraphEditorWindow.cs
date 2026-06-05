#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using HeroTower.Map;

namespace HeroTower.Editor
{
    /// <summary>
    /// Editor Tool để thiết kế map graph + waypoints trực quan trong Scene View.
    ///
    /// Flow sử dụng:
    ///   1. HeroTower > Map Graph Editor
    ///   2. Assign MapGraphSO
    ///   3. "Sync Nodes from Scene" → register MapNode mới vào SO
    ///   4. "Start Connecting" → click 2 node để tạo/xóa connection
    ///   5. Click connection trong list → chọn để edit waypoints
    ///   6. "Auto Gen N Waypoints" → tạo waypoints thẳng hàng
    ///   7. Kéo handle màu xanh lá trong Scene để điều chỉnh waypoints
    ///   8. "Bake Positions" khi đã di chuyển node xong
    /// </summary>
    public class MapGraphEditorWindow : EditorWindow
    {
        // ─── State ───────────────────────────────────────────────────────────────

        private MapGraphSO _targetGraph;
        private MapNode    _pendingNodeA;
        private bool       _isConnecting;
        private Vector2    _scrollPos;
        
        private static MapGraphEditorWindow _instance;
        public  static bool IsConnecting => _instance != null && _instance._isConnecting;
        
        // Waypoint editing
        private MapConnectionData _selectedConnection;
        private int               _autoGenCount = 3;
        private bool              _isDraggingWaypoint;
        private int               _draggingWpIndex = -1;

        // ─── Open Window ─────────────────────────────────────────────────────────

        [MenuItem("HeroTower/Map Graph Editor")]
        public static void ShowWindow() =>
            GetWindow<MapGraphEditorWindow>("Map Graph Editor");

        // ─── Scene GUI Hooks ─────────────────────────────────────────────────────

        private void OnEnable()  => SceneView.duringSceneGui += OnSceneGUI;
        private void OnDisable() => SceneView.duringSceneGui -= OnSceneGUI;

        // ─── Inspector GUI ───────────────────────────────────────────────────────

        private void OnGUI()
        {
            DrawHeader();
            if (_targetGraph == null) return;

            EditorGUILayout.Space(4);
            DrawActions();

            EditorGUILayout.Space(8);
            DrawConnectingMode();

            EditorGUILayout.Space(8);
            DrawConnectionList();

            if (_selectedConnection != null)
            {
                EditorGUILayout.Space(8);
                DrawWaypointPanel();
            }
        }

        private void DrawHeader()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Map Graph Editor", EditorStyles.boldLabel);
            EditorGUILayout.Space(4);

            var prev = _targetGraph;
            _targetGraph = (MapGraphSO)EditorGUILayout.ObjectField(
                "Target Graph SO", _targetGraph, typeof(MapGraphSO), false);

            if (_targetGraph != prev)
            {
                _isConnecting      = false;
                _pendingNodeA      = null;
                _selectedConnection = null;
            }

            if (_targetGraph == null)
                EditorGUILayout.HelpBox("Assign a MapGraphSO to start editing.", MessageType.Info);
            else
                DrawSourceStatus();
        }

        private void DrawActions()
        {
            EditorGUILayout.LabelField("Actions", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginDisabledGroup(_targetGraph.MapPrefab == null);
            if (GUILayout.Button("Open Graph Map Prefab"))
                OpenGraphMapPrefab();
            EditorGUI.EndDisabledGroup();
            if (GUILayout.Button("Ping Map Prefab", GUILayout.Width(120)))
                EditorGUIUtility.PingObject(_targetGraph.MapPrefab);
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Sync Nodes from Current Source"))   SyncNodesFromCurrentSource();
            if (GUILayout.Button("Bake Positions"))          BakePositions();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawSourceStatus()
        {
            var source = GetCurrentSourceInfo();
            var graphPrefabPath = GetGraphMapPrefabPath();

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Source", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Current Source", source.Label);
            EditorGUILayout.LabelField("Graph Map Prefab", string.IsNullOrEmpty(graphPrefabPath) ? "(none)" : graphPrefabPath);

            if (_targetGraph.MapPrefab == null)
            {
                EditorGUILayout.HelpBox("Target Graph SO has no Map Prefab assigned.", MessageType.Warning);
            }
            else if (source.IsPrefabMode && !string.IsNullOrEmpty(graphPrefabPath) && source.PrefabAssetPath != graphPrefabPath)
            {
                EditorGUILayout.HelpBox("Current Prefab Mode does not match this graph's Map Prefab.", MessageType.Warning);
            }
            else if (!source.IsPrefabMode)
            {
                EditorGUILayout.HelpBox("Current source is the active Scene. Open Graph Map Prefab to edit/sync the prefab nodes directly.", MessageType.Info);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawConnectingMode()
        {
            EditorGUILayout.LabelField("Connection Tool", EditorStyles.boldLabel);

            var btnLabel = _isConnecting ? "■ Stop Connecting" : "● Start Connecting";
            GUI.color = _isConnecting ? new Color(0.3f, 0.9f, 0.3f) : GUI.color;
            if (GUILayout.Button(btnLabel))
            {
                _isConnecting = !_isConnecting;
                _pendingNodeA = null;
                SceneView.RepaintAll();
            }
            GUI.color = Color.white;

            if (!_isConnecting) return;

            var hint = _pendingNodeA == null
                ? "Click node đầu tiên trong Scene View"
                : $"Đã chọn: <b>{_pendingNodeA.NodeId}</b>\nClick node thứ hai để tạo / xóa connection";

            EditorGUILayout.HelpBox(hint, MessageType.Info);
            if (_pendingNodeA != null && GUILayout.Button("Cancel selection"))
                _pendingNodeA = null;
        }

        private void DrawConnectionList()
        {
            EditorGUILayout.LabelField($"Connections ({_targetGraph.Connections.Count})", EditorStyles.boldLabel);

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos, GUILayout.MaxHeight(280));

            foreach (var conn in _targetGraph.Connections)
            {
                var isSelected = _selectedConnection == conn;
                var boxStyle   = isSelected
                    ? new GUIStyle(GUI.skin.box) { normal = { background = MakeTex(2, 2, new Color(0.2f, 0.5f, 0.2f, 0.4f)) } }
                    : GUI.skin.box;

                EditorGUILayout.BeginVertical(boxStyle);
                EditorGUILayout.BeginHorizontal();

                var wpCount = conn.waypoints?.Count ?? 0;
                var label   = $"  {conn.fromId}  ↔  {conn.toId}   [{wpCount} waypoints]";
                var lblStyle = new GUIStyle(EditorStyles.label);
                if (isSelected) lblStyle.normal.textColor = Color.green;

                EditorGUILayout.LabelField(label, lblStyle, GUILayout.ExpandWidth(true));

                if (GUILayout.Button(isSelected ? "✓ editing" : "Edit WP", GUILayout.Width(70)))
                {
                    _selectedConnection = isSelected ? null : conn;
                    SceneView.RepaintAll();
                }

                GUI.color = new Color(1f, 0.4f, 0.4f);
                if (GUILayout.Button("✕", GUILayout.Width(24)))
                {
                    Undo.RecordObject(_targetGraph, "Remove Map Connection");
                    if (_selectedConnection == conn) _selectedConnection = null;
                    _targetGraph.RemoveConnection(conn.fromId, conn.toId);
                    EditorUtility.SetDirty(_targetGraph);
                    Repaint();
                    GUI.color = Color.white;
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                    break;
                }
                GUI.color = Color.white;

                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawWaypointPanel()
        {
            var conn = _selectedConnection;
            EditorGUILayout.LabelField($"Waypoints: {conn.fromId} ↔ {conn.toId}", EditorStyles.boldLabel);

            // Auto-generate
            EditorGUILayout.BeginHorizontal();
            _autoGenCount = EditorGUILayout.IntSlider("Count", _autoGenCount, 0, 10);
            if (GUILayout.Button("Auto Gen", GUILayout.Width(80)))
                AutoGenWaypoints(conn);
            if (GUILayout.Button("Clear", GUILayout.Width(50)))
            {
                Undo.RecordObject(_targetGraph, "Clear Waypoints");
                _targetGraph.ClearWaypoints(conn.fromId, conn.toId);
                EditorUtility.SetDirty(_targetGraph);
            }
            EditorGUILayout.EndHorizontal();

            if (conn.waypoints == null || conn.waypoints.Count == 0)
            {
                EditorGUILayout.HelpBox("Chưa có waypoints. Click Auto Gen hoặc kéo handle trong Scene.", MessageType.Info);
                return;
            }

            // List + manual edit
            EditorGUI.BeginChangeCheck();
            for (int i = 0; i < conn.waypoints.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();
                conn.waypoints[i] = EditorGUILayout.Vector3Field($"WP {i}", conn.waypoints[i]);
                if (GUILayout.Button("-", GUILayout.Width(24)))
                {
                    Undo.RecordObject(_targetGraph, "Remove Waypoint");
                    conn.waypoints.RemoveAt(i);
                    EditorUtility.SetDirty(_targetGraph);
                    Repaint();
                    break;
                }
                EditorGUILayout.EndHorizontal();
            }
            if (EditorGUI.EndChangeCheck())
            {
                EditorUtility.SetDirty(_targetGraph);
                SceneView.RepaintAll();
            }

            if (GUILayout.Button("+ Add Waypoint at End"))
            {
                Undo.RecordObject(_targetGraph, "Add Waypoint");
                var nodeById = BuildNodeLookup(GetMapNodesInScene());
                var posA = nodeById.TryGetValue(conn.fromId, out var nA) ? nA.transform.position : Vector3.zero;
                var posB = nodeById.TryGetValue(conn.toId,   out var nB) ? nB.transform.position : Vector3.zero;
                conn.waypoints.Add(Vector3.Lerp(posA, posB, 0.5f));
                EditorUtility.SetDirty(_targetGraph);
            }
        }

        // ─── Scene View GUI ──────────────────────────────────────────────────────

        private void OnSceneGUI(SceneView sceneView)
        {
            if (_targetGraph == null) return;

            var nodes    = GetMapNodesInScene();
            var nodeById = BuildNodeLookup(nodes);

            DrawExistingConnections(nodeById);
            DrawWaypointHandles(nodeById);
            DrawNodeHandles(nodes, sceneView);

            if (_isConnecting && Event.current.type == EventType.MouseDown && Event.current.button == 0)
                Event.current.Use();

            sceneView.Repaint();
        }

        private void DrawExistingConnections(Dictionary<string, MapNode> nodeById)
        {
            foreach (var conn in _targetGraph.Connections)
            {
                if (!nodeById.TryGetValue(conn.fromId, out var fromNode)) continue;
                if (!nodeById.TryGetValue(conn.toId,   out var toNode))   continue;

                bool isSelected = _selectedConnection == conn;
                Handles.color = isSelected
                    ? new Color(0.2f, 1f, 0.4f, 1f)
                    : new Color(1f, 0.85f, 0.1f, 0.8f);

                if (conn.waypoints != null && conn.waypoints.Count > 0)
                {
                    // Vẽ đường cong qua waypoints
                    var points = new List<Vector3> { fromNode.transform.position };
                    points.AddRange(conn.waypoints);
                    points.Add(toNode.transform.position);

                    for (int i = 0; i < points.Count - 1; i++)
                        Handles.DrawLine(points[i], points[i + 1], isSelected ? 2.5f : 1.5f);
                }
                else
                {
                    // Chỉ vẽ 1 chiều để tránh double line
                    if (string.CompareOrdinal(conn.fromId, conn.toId) < 0)
                        Handles.DrawLine(fromNode.transform.position, toNode.transform.position, isSelected ? 2.5f : 1.5f);
                }
            }
        }

        private void DrawWaypointHandles(Dictionary<string, MapNode> nodeById)
        {
            if (_selectedConnection == null) return;

            var conn = _selectedConnection;
            if (conn.waypoints == null || conn.waypoints.Count == 0) return;

            Handles.color = new Color(0.2f, 0.9f, 0.3f, 1f);

            for (int i = 0; i < conn.waypoints.Count; i++)
            {
                var wp   = conn.waypoints[i];
                var size = HandleUtility.GetHandleSize(wp) * 0.18f;

                EditorGUI.BeginChangeCheck();
                var newPos = Handles.FreeMoveHandle(wp, size, Vector3.zero, Handles.SphereHandleCap);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(_targetGraph, "Move Waypoint");
                    conn.waypoints[i] = newPos;
                    EditorUtility.SetDirty(_targetGraph);
                }

                Handles.Label(wp + Vector3.up * (size * 2.5f), $"wp{i}", EditorStyles.miniLabel);
            }
        }

        private void DrawNodeHandles(MapNode[] nodes, SceneView sceneView)
        {
            foreach (var node in nodes)
            {
                if (string.IsNullOrEmpty(node.NodeId)) continue;

                var pos        = node.transform.position;
                var handleSize = HandleUtility.GetHandleSize(pos) * 0.25f;
                var isPending  = node == _pendingNodeA;

                if (isPending)
                {
                    Handles.color = new Color(0f, 1f, 0f, 0.2f);
                    Handles.DrawSolidDisc(pos, Vector3.up, handleSize * 2.5f);
                    Handles.color = Color.green;
                }
                else
                {
                    Handles.color = Color.cyan;
                }

                if (_isConnecting)
                {
                    if (Handles.Button(pos, Quaternion.identity, handleSize, handleSize * 1.5f,
                            Handles.SphereHandleCap))
                    {
                        HandleNodeClick(node);
                        Repaint();
                    }
                }
                else
                {
                    Handles.SphereHandleCap(0, pos, Quaternion.identity, handleSize, EventType.Repaint);
                }

                Handles.color = Color.white;
                Handles.Label(pos + Vector3.up * (handleSize * 2f), node.NodeId);
            }
        }

        private void HandleNodeClick(MapNode clicked)
        {
            if (_pendingNodeA == null)
            {
                _pendingNodeA = clicked;
                return;
            }
            if (_pendingNodeA == clicked)
            {
                _pendingNodeA = null;
                return;
            }

            var fromId = _pendingNodeA.NodeId;
            var toId   = clicked.NodeId;

            Undo.RecordObject(_targetGraph, "Toggle Map Connection");

            if (_targetGraph.HasConnection(fromId, toId))
            {
                if (_selectedConnection != null && _selectedConnection.Connects(fromId, toId))
                    _selectedConnection = null;
                _targetGraph.RemoveConnection(fromId, toId);
                Debug.Log($"[MapEditor] Removed: {fromId} ↔ {toId}");
            }
            else
            {
                _targetGraph.AddConnection(fromId, toId);
                Debug.Log($"[MapEditor] Connected: {fromId} ↔ {toId}");
            }

            EditorUtility.SetDirty(_targetGraph);
            AssetDatabase.SaveAssetIfDirty(_targetGraph);
            _pendingNodeA = null;
        }

        // ─── Waypoint Actions ─────────────────────────────────────────────────────

        private void AutoGenWaypoints(MapConnectionData conn)
        {
            var nodeById = BuildNodeLookup(GetMapNodesInScene());
            if (!nodeById.TryGetValue(conn.fromId, out var fromNode) ||
                !nodeById.TryGetValue(conn.toId,   out var toNode))
            {
                Debug.LogWarning("[MapEditor] Không tìm thấy node trong scene để auto-gen waypoints.");
                return;
            }

            Undo.RecordObject(_targetGraph, "Auto Generate Waypoints");
            _targetGraph.AutoGenerateWaypoints(
                conn.fromId, conn.toId,
                fromNode.transform.position,
                toNode.transform.position,
                _autoGenCount
            );
            EditorUtility.SetDirty(_targetGraph);
            AssetDatabase.SaveAssetIfDirty(_targetGraph);
            SceneView.RepaintAll();
            Repaint();
            Debug.Log($"[MapEditor] Auto-generated {_autoGenCount} waypoints for {conn.fromId}↔{conn.toId}.");
        }

        // ─── Bake / Sync ─────────────────────────────────────────────────────────

        private void BakePositions()
        {
            var nodes = GetMapNodesInScene();
            Undo.RecordObject(_targetGraph, "Bake Node Positions");
            int count = 0;
            foreach (var node in nodes)
            {
                if (string.IsNullOrEmpty(node.NodeId)) continue;
                _targetGraph.AddOrUpdateNode(node.NodeId, node.transform.localPosition);
                count++;
            }
            EditorUtility.SetDirty(_targetGraph);
            AssetDatabase.SaveAssetIfDirty(_targetGraph);
            Debug.Log($"[MapEditor] Baked {count} node positions.");
        }

        private void SyncNodesFromCurrentSource()
        {
            var nodes = GetMapNodesInScene();
            Undo.RecordObject(_targetGraph, "Sync Nodes from Current Source");
            int added = 0;
            int updated = 0;
            foreach (var node in nodes)
            {
                if (string.IsNullOrEmpty(node.NodeId)) continue;
                bool exists = _targetGraph.HasNode(node.NodeId);
                _targetGraph.AddOrUpdateNode(node.NodeId, node.transform.localPosition);
                if (exists) updated++;
                else added++;
            }
            EditorUtility.SetDirty(_targetGraph);
            AssetDatabase.SaveAssetIfDirty(_targetGraph);
            Repaint();
            Debug.Log($"[MapEditor] Synced nodes from current source. Added={added}, Updated={updated}.");
        }

        // ─── Helpers ─────────────────────────────────────────────────────────────

        private void OpenGraphMapPrefab()
        {
            var prefabPath = GetGraphMapPrefabPath();
            if (string.IsNullOrEmpty(prefabPath))
            {
                Debug.LogWarning("[MapEditor] Target Graph has no valid Map Prefab.");
                return;
            }

            PrefabStageUtility.OpenPrefab(prefabPath);
            SceneView.RepaintAll();
            Repaint();
        }

        private string GetGraphMapPrefabPath()
        {
            if (_targetGraph == null || _targetGraph.MapPrefab == null)
                return string.Empty;

            return AssetDatabase.GetAssetPath(_targetGraph.MapPrefab.gameObject);
        }

        private static SourceInfo GetCurrentSourceInfo()
        {
            var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            if (prefabStage != null)
            {
                return new SourceInfo(
                    true,
                    prefabStage.assetPath,
                    $"Prefab Mode - {prefabStage.prefabContentsRoot.name}");
            }

            var scene = SceneManager.GetActiveScene();
            return new SourceInfo(
                false,
                string.Empty,
                string.IsNullOrEmpty(scene.name) ? "Active Scene" : $"Active Scene - {scene.name}");
        }

        private static MapNode[] GetMapNodesInScene()
        {
            var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            if (prefabStage != null)
                return prefabStage.prefabContentsRoot.GetComponentsInChildren<MapNode>(true);
            return FindObjectsByType<MapNode>(FindObjectsSortMode.None);
        }

        private static Dictionary<string, MapNode> BuildNodeLookup(MapNode[] nodes)
        {
            var dict = new Dictionary<string, MapNode>();
            foreach (var node in nodes)
                if (!string.IsNullOrEmpty(node.NodeId))
                    dict[node.NodeId] = node;
            return dict;
        }

        private static Texture2D MakeTex(int w, int h, Color col)
        {
            var pix = new Color[w * h];
            for (int i = 0; i < pix.Length; i++) pix[i] = col;
            var tex = new Texture2D(w, h);
            tex.SetPixels(pix);
            tex.Apply();
            return tex;
        }

        private readonly struct SourceInfo
        {
            public readonly bool IsPrefabMode;
            public readonly string PrefabAssetPath;
            public readonly string Label;

            public SourceInfo(bool isPrefabMode, string prefabAssetPath, string label)
            {
                IsPrefabMode = isPrefabMode;
                PrefabAssetPath = prefabAssetPath;
                Label = label;
            }
        }
    }
}
#endif
