#if UNITY_EDITOR
using System.Collections.Generic;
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

        // ─── State ───────────────────────────────────────────────────────────────

        private float _minScaleCollider = 4f;
        private LevelConfigSO _config;
        private Vector2       _scrollPos;
        private bool          _showOffsetHandles = true;
        private bool          _showIcons         = true;
        private bool          _showPowerLabels   = true;
        private bool          _showStopOffset    = true;
        private float _stopOffsetRingOffsetY = 0f;
        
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
            EditorApplication.delayCall = null;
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
            EditorGUILayout.EndHorizontal();

            if (newIcons != _showIcons || newPower != _showPowerLabels || newHandles != _showOffsetHandles || newStop != _showStopOffset)
            {
                _showIcons         = newIcons;
                _showPowerLabels   = newPower;
                _showOffsetHandles = newHandles;
                _showStopOffset    = newStop;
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
            EditorGUILayout.EndVertical();
        }

        // ─── Scene View GUI ──────────────────────────────────────────────────────

        private void OnSceneGUI(SceneView sceneView)
        {
            if (_config?.spawnConfigs == null) return;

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

        private static Dictionary<string, MapNode> BuildNodeLookup()
        {
            var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            MapNode[] nodes = prefabStage != null
                ? prefabStage.prefabContentsRoot.GetComponentsInChildren<MapNode>(true)
                : Object.FindObjectsByType<MapNode>(FindObjectsSortMode.None);

            var dict = new Dictionary<string, MapNode>();
            foreach (var n in nodes)
                if (!string.IsNullOrEmpty(n.NodeId))
                    dict[n.NodeId] = n;
            return dict;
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
