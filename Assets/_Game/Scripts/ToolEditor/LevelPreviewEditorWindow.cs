#if UNITY_EDITOR
using System.Collections.Generic;
using Cinemachine;
using HeroTower.Entities;
using HeroTower.Level;
using HeroTower.Map;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HeroTower.Editor
{
    public class LevelPreviewEditorWindow : EditorWindow
    {
        // ─── Constants ───────────────────────────────────────────────────────────

        private const float LabelOffset    = 0.3f;
        private const float HandleSize     = 0.12f;
        private const string PreviewRootName = "__HT_LEVEL_ENTITY_PREVIEW__";

        // ─── State ───────────────────────────────────────────────────────────────

        private float _minScaleCollider = 3f;
        private LevelConfigSO _config;
        private Vector2       _scrollPos;
        private Vector2       _previewFollowScrollPos;
        private bool          _showOffsetHandles = true;
        private bool          _showIcons         = true;
        private bool          _showPowerLabels   = true;
        private bool          _showStopOffset    = true;
        private bool          _showPanBounds     = true;
        private bool          _autoRefreshPrefabPreview;
        private bool          _previewPlayerOnAllNodes = true;
        private Transform     _mapRootOverride;
        private GameObject    _playerPreviewPrefab;
        private CinemachineVirtualCamera _previewVirtualCamera;
        private float _stopOffsetRingOffsetY = 0f;
        private float _panBoundsFitPadding = 2f;
        private int _previewConfigHash;
        
        /// <summary>
        /// Kích thước icon tính bằng world unit.
        /// 1.0 = đúng bằng scale (1,1,1) của GameObject.
        /// Zoom in → icon to hơn trên màn, zoom out → nhỏ hơn (giống object thật).
        /// </summary>
        private float _iconWorldSize = 0.5f;

        private readonly Dictionary<EntityDataSO, Texture2D> _iconCache = new();

        // ─── Colors ──────────────────────────────────────────────────────────────

        private static readonly Color ColorEnemy    = new(1f,   0.35f, 0.35f, 0.95f);
        private static readonly Color ColorBoss     = new(0.9f, 0.2f,  1f,    0.95f);
        private static readonly Color ColorItem     = new(0.2f, 0.9f,  1f,    0.95f);
        private static readonly Color ColorPrincess = new(1f,   0.75f, 0.85f, 0.95f);
        private static readonly Color ColorHandle   = new(0.2f, 1f,    0.4f,  1f);

        // ─── Open Window ─────────────────────────────────────────────────────────

        [MenuItem("HeroTower/Level Preview Editor")]
        public static void ShowWindow() =>
            GetWindow<LevelPreviewEditorWindow>("Level Preview");

        // ─── Lifecycle ───────────────────────────────────────────────────────────

        private void OnEnable()  => SceneView.duringSceneGui += OnSceneGUI;
        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            ClearIconCache();
            ClearPrefabPreview();
        }

        // ─── Inspector GUI ───────────────────────────────────────────────────────

        private void OnGUI()
        {
            DrawHeader();
            if (_config == null) return;

            EditorGUILayout.Space(4);
            DrawDisplayOptions();

            EditorGUILayout.Space(8);
            DrawNodeList();

            EditorGUILayout.Space(8);
            DrawTools();

            EditorGUILayout.Space(8);
            DrawPrefabPreviewTools();

            EditorGUILayout.Space(8);
            DrawTotalPowerSummary();
        }

        private void DrawHeader()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Level Preview Editor", EditorStyles.boldLabel);
            EditorGUILayout.Space(4);

            var prev = _config;
            _config = (LevelConfigSO)EditorGUILayout.ObjectField(
                "Level Config", _config, typeof(LevelConfigSO), false);

            if (_config != prev)
            {
                ClearIconCache();
                ClearPrefabPreview();
                _previewConfigHash = 0;
                SceneView.RepaintAll();
            }

            if (_config == null)
            {
                EditorGUILayout.HelpBox("Assign a LevelConfigSO to preview spawn data.", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField($"Level {_config.levelId}  —  {_config.levelType}",
                EditorStyles.miniLabel);
        }

        private void DrawDisplayOptions()
        {
            EditorGUILayout.LabelField("Display Options", EditorStyles.boldLabel);

            // Toggle buttons
            EditorGUILayout.BeginHorizontal();
            var newIcons   = GUILayout.Toggle(_showIcons,         "Icons",       "Button");
            var newPower   = GUILayout.Toggle(_showPowerLabels,   "Power",       "Button");
            var newHandles = GUILayout.Toggle(_showOffsetHandles, "Handles",     "Button");
            var newStop    = GUILayout.Toggle(_showStopOffset,    "Stop Offset", "Button");
            var newBounds  = GUILayout.Toggle(_showPanBounds,     "Pan Bounds",  "Button");
            EditorGUILayout.EndHorizontal();

            if (newIcons != _showIcons || newPower != _showPowerLabels || newHandles != _showOffsetHandles ||
                newStop != _showStopOffset || newBounds != _showPanBounds)
            {
                _showIcons         = newIcons;
                _showPowerLabels   = newPower;
                _showOffsetHandles = newHandles;
                _showStopOffset    = newStop;
                _showPanBounds     = newBounds;
                SceneView.RepaintAll();
            }

            // ── Icon size slider ─────────────────────────────────────────────────
            EditorGUILayout.Space(4);
            EditorGUI.BeginChangeCheck();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Icon Size (world unit)", GUILayout.Width(148));
            _iconWorldSize = EditorGUILayout.Slider(_iconWorldSize, 0.1f, 3f);

            // Reset về 1 world unit
            if (GUILayout.Button("1:1", GUILayout.Width(32)))
                _iconWorldSize = 1f;

            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.HelpBox(
                $"Icon = {_iconWorldSize:F2} world unit. Zoom in/out → icon scale cùng scene (giống GameObject thật).",
                MessageType.None);
            
            if (EditorGUI.EndChangeCheck())
                SceneView.RepaintAll();
            
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Ring Offset Y", GUILayout.Width(148));
            var newOffsetY = EditorGUILayout.Slider(_stopOffsetRingOffsetY, -2f, 2f);
            if (GUILayout.Button("0", GUILayout.Width(32)))
                newOffsetY = 0f;
            EditorGUILayout.EndHorizontal();

            if (!Mathf.Approximately(newOffsetY, _stopOffsetRingOffsetY))
            {
                _stopOffsetRingOffsetY = newOffsetY;
                SceneView.RepaintAll();
            }
        }

        private void DrawNodeList()
        {
            EditorGUILayout.LabelField(
                $"Spawn Configs  ({_config.spawnConfigs?.Count ?? 0} nodes)",
                EditorStyles.boldLabel);

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos, GUILayout.MaxHeight(320));

            if (_config.spawnConfigs == null)
            {
                EditorGUILayout.EndScrollView();
                return;
            }

            foreach (var cfg in _config.spawnConfigs)
            {
                EditorGUILayout.BeginVertical(GUI.skin.box);

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"Node: {cfg.nodeId}", EditorStyles.boldLabel, GUILayout.Width(120));

                int total = 0;
                if (cfg.entities != null)
                    foreach (var e in cfg.entities)
                        total += e?.GetEffectivePower() ?? 0;

                var powerStyle = new GUIStyle(EditorStyles.label)
                    { normal = { textColor = new Color(1f, 0.8f, 0.2f) } };
                EditorGUILayout.LabelField($"⚡ {total}", powerStyle, GUILayout.Width(60));
                EditorGUILayout.LabelField(cfg.faceRight ? "→ Right" : "← Left", EditorStyles.miniLabel);

                if (GUILayout.Button("Follow", GUILayout.Width(58)))
                    FollowPreviewPlayer(cfg.nodeId);

                EditorGUILayout.EndHorizontal();

                if (cfg.entities != null)
                {
                    for (int i = 0; i < cfg.entities.Count; i++)
                    {
                        var entry = cfg.entities[i];
                        if (entry?.data == null) continue;

                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(16);

                        var tex = GetIconTexture(entry.data);
                        if (tex != null)
                            GUILayout.Label(tex, GUILayout.Width(20), GUILayout.Height(20));

                        EditorGUILayout.LabelField($"[{i}] {entry.data.displayName}", GUILayout.Width(140));
                        EditorGUILayout.LabelField($"PWR: {entry.GetEffectivePower()}", EditorStyles.miniLabel, GUILayout.Width(60));

                        if (cfg.offsets != null && i < cfg.offsets.Count)
                        {
                            EditorGUI.BeginChangeCheck();
                            var newOffset = EditorGUILayout.Vector2Field(GUIContent.none, cfg.offsets[i], GUILayout.Width(120));
                            if (EditorGUI.EndChangeCheck())
                            {
                                Undo.RecordObject(_config, "Edit Entity Offset");
                                cfg.offsets[i] = newOffset;
                                EditorUtility.SetDirty(_config);
                                SceneView.RepaintAll();
                            }
                        }

                        EditorGUILayout.EndHorizontal();
                    }
                }

                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(2);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawTotalPowerSummary()
        {
            if (_config.spawnConfigs == null) return;

            int grandTotal = 0;
            int nodeCount  = 0;

            foreach (var cfg in _config.spawnConfigs)
            {
                if (cfg.entities == null) continue;
                nodeCount++;
                foreach (var e in cfg.entities)
                    grandTotal += e?.GetEffectivePower() ?? 0;
            }

            EditorGUILayout.BeginVertical(GUI.skin.box);
            EditorGUILayout.LabelField("Summary", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Nodes with entities : {nodeCount}");

            var totalStyle = new GUIStyle(EditorStyles.boldLabel)
                { normal = { textColor = new Color(1f, 0.75f, 0.1f) }, fontSize = 13 };
            EditorGUILayout.LabelField($"⚡ Total Map Power  : {grandTotal}", totalStyle);
            EditorGUILayout.EndVertical();
        }

        private void DrawTools()
        {
            EditorGUILayout.BeginVertical(GUI.skin.box);
            EditorGUILayout.LabelField("Tools", EditorStyles.boldLabel);
            
            _minScaleCollider = EditorGUILayout.FloatField("Min Scale Collider", _minScaleCollider);
            
            if (GUILayout.Button("Resize Node Colliders"))
                ResizeNodeColliders();

            DrawPanBoundsTools();
            EditorGUILayout.EndVertical();
        }

        private void DrawPanBoundsTools()
        {
            var mapGraph = _config != null ? _config.mapGraphSO : null;
            if (mapGraph == null)
            {
                EditorGUILayout.HelpBox("Assign MapGraphSO on LevelConfig to edit pan bounds.", MessageType.None);
                return;
            }

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Camera Pan Bounds", EditorStyles.miniBoldLabel);

            EditorGUI.BeginChangeCheck();
            var nextEnabled = EditorGUILayout.Toggle("Use Pan Bounds", mapGraph.UsePanBounds);
            var nextBounds = mapGraph.PanBounds;
            nextBounds.x = EditorGUILayout.FloatField("Left", nextBounds.xMin);
            nextBounds.y = EditorGUILayout.FloatField("Bottom", nextBounds.yMin);
            nextBounds.width = Mathf.Max(0.01f, EditorGUILayout.FloatField("Width", nextBounds.width));
            nextBounds.height = Mathf.Max(0.01f, EditorGUILayout.FloatField("Height", nextBounds.height));

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(mapGraph, "Edit camera pan bounds");
                mapGraph.SetUsePanBounds(nextEnabled);
                mapGraph.SetPanBounds(nextBounds);
                EditorUtility.SetDirty(mapGraph);
                SceneView.RepaintAll();
            }

            EditorGUILayout.BeginHorizontal();
            _panBoundsFitPadding = Mathf.Max(0f, EditorGUILayout.FloatField("Fit Padding", _panBoundsFitPadding));
            if (GUILayout.Button("Fit To Nodes", GUILayout.Width(110)))
                FitPanBoundsToNodes(mapGraph);
            EditorGUILayout.EndHorizontal();
        }

        private void FitPanBoundsToNodes(MapGraphSO mapGraph)
        {
            var nodeById = BuildNodeLookup();
            if (mapGraph == null || nodeById == null || nodeById.Count == 0)
            {
                Debug.LogWarning("[LevelPreview] Cannot fit pan bounds: no MapNode found.");
                return;
            }

            var hasAny = false;
            var min = Vector2.zero;
            var max = Vector2.zero;

            foreach (var node in nodeById.Values)
            {
                if (node == null) continue;

                var pos = node.transform.position;
                var p = new Vector2(pos.x, pos.y);
                if (!hasAny)
                {
                    min = p;
                    max = p;
                    hasAny = true;
                    continue;
                }

                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }

            if (!hasAny) return;

            min -= Vector2.one * _panBoundsFitPadding;
            max += Vector2.one * _panBoundsFitPadding;

            Undo.RecordObject(mapGraph, "Fit camera pan bounds to nodes");
            mapGraph.SetUsePanBounds(true);
            mapGraph.SetPanBounds(Rect.MinMaxRect(min.x, min.y, max.x, max.y));
            EditorUtility.SetDirty(mapGraph);
            SceneView.RepaintAll();
        }

        private void DrawPrefabPreviewTools()
        {
            EditorGUILayout.BeginVertical(GUI.skin.box);
            EditorGUILayout.LabelField("Prefab Preview", EditorStyles.boldLabel);

            _mapRootOverride = (Transform)EditorGUILayout.ObjectField(
                "Map Root Override",
                _mapRootOverride,
                typeof(Transform),
                true);

            _playerPreviewPrefab = (GameObject)EditorGUILayout.ObjectField(
                "Player Preview Prefab",
                _playerPreviewPrefab,
                typeof(GameObject),
                false);

            _previewVirtualCamera = (CinemachineVirtualCamera)EditorGUILayout.ObjectField(
                "Preview Virtual Camera",
                _previewVirtualCamera,
                typeof(CinemachineVirtualCamera),
                true);

            _previewPlayerOnAllNodes = EditorGUILayout.Toggle(
                "Player On All Nodes",
                _previewPlayerOnAllNodes);

            EditorGUI.BeginChangeCheck();
            _autoRefreshPrefabPreview = EditorGUILayout.Toggle("Auto Refresh", _autoRefreshPrefabPreview);
            if (EditorGUI.EndChangeCheck() && _autoRefreshPrefabPreview)
                BuildPrefabPreview();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Build / Refresh Preview"))
                BuildPrefabPreview();

            if (GUILayout.Button("Clear Preview"))
                ClearPrefabPreview();
            EditorGUILayout.EndHorizontal();

            DrawPreviewFollowButtons();

            EditorGUILayout.HelpBox(
                "Preview chỉ instantiate entity/player tạm dưới root DontSave. Không gọi EntitySpawner, không add entity vào node, không sửa map prefab.",
                MessageType.Info);

            EditorGUILayout.EndVertical();
        }

        // ─── Scene View GUI ──────────────────────────────────────────────────────

        private void DrawPreviewFollowButtons()
        {
            var nodeIds = GetSortedPreviewPlayerNodeIds();
            if (nodeIds.Count == 0) return;

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Follow Preview Players", EditorStyles.miniBoldLabel);
            _previewFollowScrollPos = EditorGUILayout.BeginScrollView(_previewFollowScrollPos, GUILayout.MaxHeight(96));

            const int columns = 4;
            for (int i = 0; i < nodeIds.Count; i++)
            {
                if (i % columns == 0)
                    EditorGUILayout.BeginHorizontal();

                var label = i < 4 ? $"{i + 1}. {nodeIds[i]}" : nodeIds[i];
                if (GUILayout.Button(label, GUILayout.Height(22)))
                    FollowPreviewPlayer(nodeIds[i]);

                if (i % columns == columns - 1 || i == nodeIds.Count - 1)
                    EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        private void OnSceneGUI(SceneView sceneView)
        {
            if (_config == null) return;

            HandlePreviewHotkeys(Event.current);

            if (_autoRefreshPrefabPreview)
                TryAutoRefreshPrefabPreview();

            DrawPanBoundsSceneView();

            if (_config.spawnConfigs == null) return;

            var nodeById = BuildNodeLookup();
            if (nodeById == null) return;

            bool mapEditorConnecting = MapGraphEditorWindow.IsConnecting;

            foreach (var cfg in _config.spawnConfigs)
            {
                if (!nodeById.TryGetValue(cfg.nodeId, out var node)) continue;
                if (cfg.entities == null || cfg.entities.Count == 0) continue;

                var nodePos = node.transform.position;

                // ── Stop offset ring (edit-time, tính từ SO data) ────────────────
                if (_showStopOffset)
                    DrawStopOffsetRingEditTime(cfg, node, nodePos);

                // ── Entity icons + power + handles ───────────────────────────────
                for (int i = 0; i < cfg.entities.Count; i++)
                {
                    var entry = cfg.entities[i];
                    if (entry?.data == null) continue;

                    Vector2 offset   = cfg.offsets != null && i < cfg.offsets.Count
                        ? cfg.offsets[i] : Vector2.zero;
                    Vector3 spawnPos = nodePos + new Vector3(offset.x, offset.y, 0f);

                    if (_showIcons)
                        DrawEntityIcon(entry.data, spawnPos);

                    if (_showPowerLabels)
                        DrawPowerLabel(entry, spawnPos);

                    if (_showOffsetHandles && !mapEditorConnecting)
                        DrawOffsetHandle(_config, cfg, i, nodePos);
                }

                if (_showPowerLabels)
                    DrawNodeTotalPower(cfg, nodePos);
            }

            sceneView.Repaint();
        }

        private void DrawPanBoundsSceneView()
        {
            if (!_showPanBounds) return;

            var mapGraph = _config != null ? _config.mapGraphSO : null;
            if (mapGraph == null) return;

            var bounds = mapGraph.PanBounds;
            if (bounds.width <= 0f || bounds.height <= 0f) return;

            var bottomLeft = new Vector3(bounds.xMin, bounds.yMin, 0f);
            var topLeft = new Vector3(bounds.xMin, bounds.yMax, 0f);
            var topRight = new Vector3(bounds.xMax, bounds.yMax, 0f);
            var bottomRight = new Vector3(bounds.xMax, bounds.yMin, 0f);
            var points = new[] { bottomLeft, topLeft, topRight, bottomRight };

            var outline = mapGraph.UsePanBounds
                ? new Color(0.15f, 0.85f, 1f, 0.9f)
                : new Color(0.7f, 0.7f, 0.7f, 0.55f);
            var fill = mapGraph.UsePanBounds
                ? new Color(0.15f, 0.85f, 1f, 0.06f)
                : new Color(0.7f, 0.7f, 0.7f, 0.03f);

            Handles.DrawSolidRectangleWithOutline(points, fill, outline);

            var labelStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                normal = { textColor = outline },
                fontSize = 11
            };
            Handles.Label(topLeft + Vector3.up * HandleUtility.GetHandleSize(topLeft) * 0.08f,
                mapGraph.UsePanBounds ? "Camera Pan Bounds" : "Camera Pan Bounds (disabled)",
                labelStyle);
        }

        /// <summary>
        /// Tính stop offset từ LevelConfigSO (edit-time, không có runtime _entities).
        /// Công thức mirror GetStopOffset() trong MapNode:
        ///   baseOffset = max(entity.stopOffset)
        ///   bonus      = max(0, count - 1) * clusterStep
        /// </summary>
        private void DrawStopOffsetRingEditTime(NodeSpawnConfig cfg, MapNode node, Vector3 nodePos)
        {
            if (cfg.entities == null || cfg.entities.Count == 0) return;

            float baseOffset = 0f;
            foreach (var e in cfg.entities)
            {
                if (e?.data == null) continue;
                if (e.data.stopOffset > baseOffset) baseOffset = e.data.stopOffset;
            }

            if (baseOffset <= 0f) return;

            // Đọc clusterStep từ MapNode (public property vừa expose)
            float clusterStep  = node != null ? node.ClusterStep : 0.15f;
            float clusterBonus = Mathf.Max(0, cfg.entities.Count - 1) * clusterStep;
            float totalRadius  = baseOffset + clusterBonus;

            Vector3 ringCenter = nodePos + Vector3.up * _stopOffsetRingOffsetY;
            
            // Vòng tròn vàng chính
            Handles.color = new Color(1f, 0.85f, 0f, 0.7f);
            Handles.DrawWireDisc(ringCenter, Vector3.forward, totalRadius);

            // Nếu có cluster bonus → vẽ thêm ring base offset mờ hơn để phân biệt
            if (clusterBonus > 0.001f)
            {
                Handles.color = new Color(1f, 0.85f, 0f, 0.25f);
                Handles.DrawWireDisc(ringCenter, Vector3.forward, baseOffset);
            }

            // 4 điểm cardinal
            float dotR = Mathf.Max(0.03f, totalRadius * 0.08f);
            Handles.color = new Color(1f, 0.85f, 0f, 0.45f);
            Handles.DrawSolidDisc(ringCenter + Vector3.up    * totalRadius, Vector3.forward, dotR);
            Handles.DrawSolidDisc(ringCenter + Vector3.down  * totalRadius, Vector3.forward, dotR);
            Handles.DrawSolidDisc(ringCenter + Vector3.right * totalRadius, Vector3.forward, dotR);
            Handles.DrawSolidDisc(ringCenter + Vector3.left  * totalRadius, Vector3.forward, dotR);

            // Label
            Handles.Label(
                ringCenter + Vector3.right * totalRadius + Vector3.up * (dotR * 2.5f),
                clusterBonus > 0.001f
                    ? $"stop: {totalRadius:F2}  (base {baseOffset:F2} + cluster {clusterBonus:F2})"
                    : $"stop: {totalRadius:F2}",
                new GUIStyle(EditorStyles.miniLabel)
                    { normal = { textColor = new Color(1f, 0.9f, 0.3f) } });
        }

        // ─── DrawEntityIcon: world-space fixed size ───────────────────────────────

        /// <summary>
        /// Vẽ icon với kích thước cố định theo world unit (_iconWorldSize).
        /// Zoom in → icon to hơn. Zoom out → nhỏ hơn. Đúng như GameObject thật.
        ///
        /// Cách hoạt động:
        ///   - Convert worldPos và worldPos + right*size → GUI pixel coords
        ///   - Sự chênh lệch pixel = đúng _iconWorldSize tại zoom hiện tại
        ///   - Vẽ texture với pixel size đó → world-space consistent
        /// </summary>
        private void DrawEntityIcon(EntityDataSO data, Vector3 worldPos)
        {
            // ── Tính pixel size từ world size ────────────────────────────────────
            // Lấy 2 điểm cách nhau _iconWorldSize trong world, convert sang GUI pixel
            var screenCenter = HandleUtility.WorldToGUIPoint(worldPos);
            var screenRight  = HandleUtility.WorldToGUIPoint(worldPos + Vector3.right * _iconWorldSize);
            float halfPx     = Mathf.Abs(screenRight.x - screenCenter.x) * 0.5f;

            // Clamp để tránh icon quá nhỏ/to khi zoom cực đoan
            halfPx = Mathf.Clamp(halfPx, 4f, 512f);

            var guiRect = new Rect(
                screenCenter.x - halfPx,
                screenCenter.y - halfPx,
                halfPx * 2f,
                halfPx * 2f);

            // ── Vẽ trong GUI space ────────────────────────────────────────────────
            Handles.BeginGUI();

            var borderColor     = GetEntityColor(data);
            float borderPx      = Mathf.Max(1f, halfPx * 0.06f); // border dày tương đối
            var borderRect      = new Rect(
                guiRect.x - borderPx, guiRect.y - borderPx,
                guiRect.width + borderPx * 2f, guiRect.height + borderPx * 2f);

            EditorGUI.DrawRect(borderRect, borderColor);

            var tex = GetIconTexture(data);
            if (tex != null)
            {
                GUI.DrawTexture(guiRect, tex, ScaleMode.ScaleToFit);
            }
            else
            {
                // Fallback: màu solid khi chưa có icon texture
                EditorGUI.DrawRect(guiRect, GetEntityColor(data) * 0.6f);

                // Text fallback
                var labelStyle = new GUIStyle(EditorStyles.miniLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    normal    = { textColor = Color.white },
                    fontSize  = Mathf.RoundToInt(Mathf.Clamp(halfPx * 0.5f, 8f, 24f))
                };
                GUI.Label(guiRect, data.displayName.Substring(0, Mathf.Min(3, data.displayName.Length)), labelStyle);
            }

            Handles.EndGUI();
        }

        // ─── Other Draw Helpers ───────────────────────────────────────────────────

        private void DrawPowerLabel(EntityEntry entry, Vector3 spawnPos)
        {
            // Label vẫn dùng HandleUtility.GetHandleSize để luôn đọc được bất kể zoom
            var labelPos = spawnPos + Vector3.up * (HandleUtility.GetHandleSize(spawnPos) * LabelOffset);
            var style = new GUIStyle(EditorStyles.miniLabel)
            {
                normal    = { textColor = new Color(1f, 0.9f, 0.2f) },
                fontStyle = FontStyle.Bold,
                fontSize  = 10
            };
            Handles.Label(labelPos, $"⚡{entry.GetEffectivePower()}", style);
        }

        private static void DrawNodeTotalPower(NodeSpawnConfig cfg, Vector3 nodePos)
        {
            if (cfg.entities == null || cfg.entities.Count <= 1) return;

            int total = 0;
            foreach (var e in cfg.entities)
                total += e?.GetEffectivePower() ?? 0;

            var pos   = nodePos + Vector3.up * (HandleUtility.GetHandleSize(nodePos) * LabelOffset * 2.2f);
            var style = new GUIStyle(EditorStyles.miniLabel)
            {
                normal    = { textColor = new Color(1f, 0.6f, 0.1f) },
                fontStyle = FontStyle.Bold,
                fontSize  = 11
            };
            Handles.Label(pos, $"TOT: {total}", style);
        }

        private static void DrawOffsetHandle(LevelConfigSO config, NodeSpawnConfig cfg, int entityIndex, Vector3 nodeWorldPos)
        {
            if (cfg.offsets == null || entityIndex >= cfg.offsets.Count) return;

            Vector2 offset  = cfg.offsets[entityIndex];
            Vector3 current = nodeWorldPos + new Vector3(offset.x, offset.y, 0f);
            float   hSize   = HandleUtility.GetHandleSize(current) * HandleSize;

            Handles.color = ColorHandle;
            EditorGUI.BeginChangeCheck();
            var newPos = Handles.FreeMoveHandle(current, hSize, Vector3.zero, Handles.SphereHandleCap);

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(config, "Move Entity Offset");
                cfg.offsets[entityIndex] = new Vector2(
                    newPos.x - nodeWorldPos.x,
                    newPos.y - nodeWorldPos.y);
                EditorUtility.SetDirty(config);
            }

            Handles.color = Color.white;
        }

        // ─── Helpers ─────────────────────────────────────────────────────────────

        private Dictionary<string, MapNode> BuildNodeLookup()
        {
            var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            MapNode[] nodes;

            if (_mapRootOverride != null)
            {
                nodes = _mapRootOverride.GetComponentsInChildren<MapNode>(true);
            }
            else if (prefabStage != null)
            {
                nodes = prefabStage.prefabContentsRoot.GetComponentsInChildren<MapNode>(true);
            }
            else
            {
                var controllers = Object.FindObjectsByType<MapController>(FindObjectsSortMode.None);
                if (controllers.Length == 1)
                {
                    nodes = controllers[0].GetComponentsInChildren<MapNode>(true);
                }
                else if (MapController.Current != null)
                {
                    nodes = MapController.Current.GetComponentsInChildren<MapNode>(true);
                }
                else
                {
                    nodes = Object.FindObjectsByType<MapNode>(FindObjectsSortMode.None);
                }
            }

            var dict = new Dictionary<string, MapNode>();
            foreach (var n in nodes)
            {
                if (n == null || string.IsNullOrEmpty(n.NodeId)) continue;

                if (dict.TryGetValue(n.NodeId, out var existing))
                {
                    Debug.LogWarning(
                        $"[LevelPreview] Duplicate NodeId '{n.NodeId}'. Keep '{GetHierarchyPath(existing.transform)}', ignore '{GetHierarchyPath(n.transform)}'. Set Map Root Override if this is not the intended map.");
                    continue;
                }

                dict.Add(n.NodeId, n);
            }

            return dict;
        }

        private static string GetHierarchyPath(Transform target)
        {
            if (target == null) return "(null)";

            var path = target.name;
            var parent = target.parent;
            while (parent != null)
            {
                path = $"{parent.name}/{path}";
                parent = parent.parent;
            }

            return path;
        }

        private void ResizeNodeColliders()
        {
            if (_config?.spawnConfigs == null)
            {
                Debug.LogWarning("[LevelPreview] Missing config/spawnConfigs.");
                return;
            }

            var nodeById = BuildNodeLookup();
            if (nodeById == null || nodeById.Count == 0)
            {
                Debug.LogWarning("[LevelPreview] No MapNode found in scene.");
                return;
            }

            int updated = 0;
            foreach (var cfg in _config.spawnConfigs)
            {
                if (!nodeById.TryGetValue(cfg.nodeId, out var node) || node == null) continue;
                if (cfg.entities == null || cfg.entities.Count == 0) continue;

                var center = node.transform.position;
                float radius = 0f;

                for (int i = 0; i < cfg.entities.Count; i++)
                {
                    var entry = cfg.entities[i];
                    if (entry?.data == null) continue;

                    var offset = (cfg.offsets != null && i < cfg.offsets.Count) ? cfg.offsets[i] : Vector2.zero;
                    var spawnPos = center + new Vector3(offset.x, offset.y, 0f);
                    var dist = Vector2.Distance(new Vector2(center.x, center.y), new Vector2(spawnPos.x, spawnPos.y));
                    var candidate = dist + Mathf.Max(0f, entry.data.stopOffset);
                    if (candidate > radius) radius = candidate;
                }

                radius = Mathf.Max(0.05f, radius);
                var collider = node.GetComponent<CircleCollider2D>();
                if (collider == null)
                    collider = Undo.AddComponent<CircleCollider2D>(node.gameObject);

                Undo.RecordObject(collider, "Resize Node Collider");
                collider.radius = Mathf.Max(radius, _minScaleCollider);
                EditorUtility.SetDirty(collider);
                updated++;
            }

            if (updated > 0)
            {
                if (PrefabStageUtility.GetCurrentPrefabStage() == null)
                    EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
                Debug.Log($"[LevelPreview] Resized {updated} node colliders.");
            }
            else
            {
                Debug.LogWarning("[LevelPreview] No node collider updated.");
            }
        }

        private void BuildPrefabPreview()
        {
            if (_config == null)
            {
                Debug.LogWarning("[LevelPreview] Missing LevelConfigSO.");
                return;
            }

            var nodeById = BuildNodeLookup();
            if (nodeById == null || nodeById.Count == 0)
            {
                Debug.LogWarning("[LevelPreview] No MapNode found in scene/prefab stage.");
                return;
            }

            ClearPrefabPreview();

            var root = new GameObject(PreviewRootName);
            root.hideFlags = HideFlags.DontSave;

            int spawnedCount = 0;
            var configByNodeId = BuildSpawnConfigLookup();
            if (_config.spawnConfigs != null)
            {
                foreach (var cfg in _config.spawnConfigs)
                {
                    if (cfg == null || string.IsNullOrEmpty(cfg.nodeId)) continue;
                    if (!nodeById.TryGetValue(cfg.nodeId, out var node) || node == null) continue;
                    if (cfg.entities == null) continue;

                    for (int i = 0; i < cfg.entities.Count; i++)
                    {
                        var entry = cfg.entities[i];
                        var prefab = entry?.data?.prefab;
                        if (prefab == null) continue;

                        var offset = cfg.offsets != null && i < cfg.offsets.Count ? cfg.offsets[i] : Vector2.zero;
                        var spawnPos = node.transform.position + new Vector3(offset.x, offset.y, 0f);
                        var instance = CreatePreviewInstance(prefab, root.transform, spawnPos);
                        if (instance == null) continue;

                        instance.name = $"PREVIEW_{cfg.nodeId}_{i}_{prefab.name}";
                        ApplyPreviewFacing(instance, cfg.faceRight);
                        spawnedCount++;
                    }
                }
            }

            if (_previewPlayerOnAllNodes && _playerPreviewPrefab != null)
                spawnedCount += SpawnPlayerPreviewsForAllNodes(root.transform, nodeById, configByNodeId);

            SetDontSaveRecursive(root);
            _previewConfigHash = ComputePreviewHash();
            SceneView.RepaintAll();

            Debug.Log($"[LevelPreview] Built prefab preview: {spawnedCount} object(s).");
        }

        private static GameObject CreatePreviewInstance(GameObject prefab, Transform parent, Vector3 position)
        {
            GameObject instance = null;

            if (PrefabUtility.IsPartOfPrefabAsset(prefab))
                instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;

            if (instance == null)
                instance = Instantiate(prefab);

            if (instance == null) return null;

            instance.transform.SetParent(parent, true);
            instance.transform.position = position;
            instance.transform.rotation = prefab.transform.rotation;
            instance.transform.localScale = prefab.transform.localScale;
            SetDontSaveRecursive(instance);
            return instance;
        }

        private static void ApplyPreviewFacing(GameObject target, bool faceRight)
        {
            if (target == null) return;

            var entity = target.GetComponentInChildren<BaseEntity>(true);
            if (entity != null)
            {
                entity.SetFacing(faceRight);
                return;
            }

            var scale = target.transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (faceRight ? -1f : 1f);
            target.transform.localScale = scale;
        }

        private Dictionary<string, NodeSpawnConfig> BuildSpawnConfigLookup()
        {
            var dict = new Dictionary<string, NodeSpawnConfig>();
            if (_config?.spawnConfigs == null) return dict;

            foreach (var cfg in _config.spawnConfigs)
            {
                if (cfg == null || string.IsNullOrEmpty(cfg.nodeId)) continue;
                if (!dict.ContainsKey(cfg.nodeId))
                    dict.Add(cfg.nodeId, cfg);
            }

            return dict;
        }

        private int SpawnPlayerPreviewsForAllNodes(
            Transform root,
            Dictionary<string, MapNode> nodeById,
            Dictionary<string, NodeSpawnConfig> configByNodeId)
        {
            var nodes = GetSortedNodes(nodeById);
            var spawnedCount = 0;

            foreach (var node in nodes)
            {
                if (node == null || string.IsNullOrEmpty(node.NodeId)) continue;

                configByNodeId.TryGetValue(node.NodeId, out var cfg);
                var playerPreviewPos = GetPlayerPreviewPosition(node, cfg);
                var playerPreview = CreatePreviewInstance(_playerPreviewPrefab, root, playerPreviewPos);
                if (playerPreview == null) continue;

                playerPreview.name = GetPreviewPlayerName(node.NodeId);
                ApplyPreviewFacing(playerPreview, GetPlayerPreviewFacing(cfg));
                spawnedCount++;
            }

            return spawnedCount;
        }

        private bool GetPlayerPreviewFacing(NodeSpawnConfig cfg)
        {
            if (cfg?.entities != null && cfg.entities.Count > 0)
                return !cfg.faceRight;

            return _config == null || _config.isPlayerFaceRight;
        }

        private static Vector3 GetPlayerPreviewPosition(MapNode node, NodeSpawnConfig cfg)
        {
            var nodePos = node.transform.position;
            var offset = CalculatePreviewStopOffset(node, cfg);
            if (offset <= 0f) return nodePos;

            var side = cfg.faceRight ? 1f : -1f;
            return nodePos + Vector3.right * (offset * side);
        }

        private static float CalculatePreviewStopOffset(MapNode node, NodeSpawnConfig cfg)
        {
            if (cfg?.entities == null || cfg.entities.Count == 0) return 0f;

            var baseOffset = 0f;
            var entityCount = 0;

            foreach (var entry in cfg.entities)
            {
                if (entry?.data == null) continue;

                baseOffset = Mathf.Max(baseOffset, entry.data.stopOffset);
                entityCount++;
            }

            if (entityCount == 0) return 0f;

            var clusterStep = node != null ? node.ClusterStep : 0.15f;
            var clusterBonus = Mathf.Max(0, entityCount - 1) * clusterStep;
            return baseOffset + clusterBonus;
        }

        private static List<MapNode> GetSortedNodes(Dictionary<string, MapNode> nodeById)
        {
            var nodes = new List<MapNode>();
            if (nodeById == null) return nodes;

            foreach (var pair in nodeById)
                if (pair.Value != null)
                    nodes.Add(pair.Value);

            nodes.Sort((a, b) => CompareNodeIds(a.NodeId, b.NodeId));
            return nodes;
        }

        private static int CompareNodeIds(string a, string b)
        {
            var aNumber = ExtractTrailingNumber(a);
            var bNumber = ExtractTrailingNumber(b);
            if (aNumber.HasValue && bNumber.HasValue && aNumber.Value != bNumber.Value)
                return aNumber.Value.CompareTo(bNumber.Value);

            return string.CompareOrdinal(a, b);
        }

        private static int? ExtractTrailingNumber(string value)
        {
            if (string.IsNullOrEmpty(value)) return null;

            var end = value.Length - 1;
            while (end >= 0 && char.IsDigit(value[end]))
                end--;

            if (end == value.Length - 1) return null;

            var numberText = value.Substring(end + 1);
            return int.TryParse(numberText, out var result) ? result : null;
        }

        private static string GetPreviewPlayerName(string nodeId) => $"PREVIEW_PLAYER_NODE_{nodeId}";

        private void HandlePreviewHotkeys(Event e)
        {
            if (e == null || e.type != EventType.KeyDown) return;

            var index = -1;
            if (e.keyCode == KeyCode.Alpha1 || e.keyCode == KeyCode.Keypad1) index = 0;
            else if (e.keyCode == KeyCode.Alpha2 || e.keyCode == KeyCode.Keypad2) index = 1;
            else if (e.keyCode == KeyCode.Alpha3 || e.keyCode == KeyCode.Keypad3) index = 2;
            else if (e.keyCode == KeyCode.Alpha4 || e.keyCode == KeyCode.Keypad4) index = 3;

            if (index < 0) return;

            var nodeIds = GetSortedPreviewPlayerNodeIds();
            if (index >= nodeIds.Count) return;

            FollowPreviewPlayer(nodeIds[index]);
            e.Use();
        }

        private List<string> GetSortedPreviewPlayerNodeIds()
        {
            var result = new List<string>();
            var root = FindPrefabPreviewRoot();
            if (root == null) return result;

            const string prefix = "PREVIEW_PLAYER_NODE_";
            foreach (Transform child in root.transform)
            {
                if (child == null || !child.name.StartsWith(prefix)) continue;
                result.Add(child.name.Substring(prefix.Length));
            }

            result.Sort(CompareNodeIds);
            return result;
        }

        private void FollowPreviewPlayer(string nodeId)
        {
            if (_previewVirtualCamera == null)
            {
                Debug.LogWarning("[LevelPreview] Assign Preview Virtual Camera before using Follow.");
                return;
            }

            var player = FindPreviewPlayer(nodeId);
            if (player == null)
            {
                Debug.LogWarning($"[LevelPreview] Preview player for node '{nodeId}' not found. Build/Refresh Preview first.");
                return;
            }

            _previewVirtualCamera.Follow = player.transform;
            _previewVirtualCamera.PreviousStateIsValid = false;
            Selection.activeGameObject = player;

            if (SceneView.lastActiveSceneView != null)
                SceneView.lastActiveSceneView.FrameSelected();
        }

        private static GameObject FindPreviewPlayer(string nodeId)
        {
            var root = FindPrefabPreviewRoot();
            if (root == null || string.IsNullOrEmpty(nodeId)) return null;

            var playerName = GetPreviewPlayerName(nodeId);
            foreach (Transform child in root.transform)
            {
                if (child != null && child.name == playerName)
                    return child.gameObject;
            }

            return null;
        }

        private static void SetDontSaveRecursive(GameObject go)
        {
            if (go == null) return;

            go.hideFlags = HideFlags.DontSave;
            foreach (Transform child in go.transform)
                SetDontSaveRecursive(child.gameObject);
        }

        private static GameObject FindPrefabPreviewRoot()
        {
            var roots = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (var root in roots)
            {
                if (root == null || root.name != PreviewRootName) continue;
                if (EditorUtility.IsPersistent(root)) continue;
                return root;
            }

            return null;
        }

        private void ClearPrefabPreview()
        {
            var root = FindPrefabPreviewRoot();
            if (root == null) return;

            DestroyImmediate(root);
            SceneView.RepaintAll();
        }

        private void TryAutoRefreshPrefabPreview()
        {
            if (FindPrefabPreviewRoot() == null) return;

            int currentHash = ComputePreviewHash();
            if (currentHash == _previewConfigHash) return;

            BuildPrefabPreview();
        }

        private int ComputePreviewHash()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + (_config != null ? _config.GetInstanceID() : 0);
                hash = hash * 31 + (_playerPreviewPrefab != null ? _playerPreviewPrefab.GetInstanceID() : 0);
                hash = hash * 31 + (_previewPlayerOnAllNodes ? 1 : 0);
                hash = hash * 31 + (_config != null && _config.isPlayerFaceRight ? 1 : 0);
                hash = hash * 31 + (_config?.playerStartNodeId?.GetHashCode() ?? 0);

                if (_config?.spawnConfigs == null) return hash;

                foreach (var cfg in _config.spawnConfigs)
                {
                    hash = hash * 31 + (cfg?.nodeId?.GetHashCode() ?? 0);
                    hash = hash * 31 + (cfg != null && cfg.faceRight ? 1 : 0);

                    if (cfg?.entities != null)
                    {
                        foreach (var entry in cfg.entities)
                        {
                            hash = hash * 31 + (entry?.data != null ? entry.data.GetInstanceID() : 0);
                            hash = hash * 31 + (entry?.powerOverride ?? 0);
                            hash = hash * 31 + (entry != null && entry.useItemTypeOverride ? 1 : 0);
                            hash = hash * 31 + (entry != null ? (int)entry.itemTypeOverride : 0);
                            hash = hash * 31 + (entry != null && entry.requireRewardedAd ? 1 : 0);
                        }
                    }

                    if (cfg?.offsets == null) continue;
                    foreach (var offset in cfg.offsets)
                    {
                        hash = hash * 31 + Mathf.RoundToInt(offset.x * 1000f);
                        hash = hash * 31 + Mathf.RoundToInt(offset.y * 1000f);
                    }
                }

                return hash;
            }
        }

        private Texture2D GetIconTexture(EntityDataSO data)
        {
            if (data?.icon == null) return null;
            if (_iconCache.TryGetValue(data, out var cached)) return cached;

            var tex = AssetPreview.GetAssetPreview(data.icon)
                   ?? AssetPreview.GetMiniThumbnail(data.icon);
            if (tex != null) _iconCache[data] = tex;
            return tex;
        }

        private void ClearIconCache() => _iconCache.Clear();

        private static Color GetEntityColor(EntityDataSO data) => data switch
        {
            BossEntityDataSO => ColorBoss,
            EnemyDataSO      => ColorEnemy,
            ItemDataSO       => ColorItem,
            PrincessDataSO   => ColorPrincess,
            _                => Color.white
        };
    }
}
#endif
