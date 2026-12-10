#if UNITY_EDITOR
using HeroTower.Entities;
using HeroTower.Level;
using HeroTower.Map;
using HeroTower.Shared;
using Sirenix.Serialization;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Purchasing;
using static HeroTower.Entities.FogArea;

namespace HeroTower.Editor
{
    public partial class LevelAuthoringWindow : EditorWindow
    {
        private enum AuthoringTab
        {
            Terrain,
            Entities,
            Player,
            Fog,
            ThemeSwap,
            Validate,
            QuickCreate,
            Test
        }

        private enum TerrainTool
        {
            None,
            Paint,
            Erase,
            Line
        }

        private enum TerrainSortMode
        {
            Manual,
            TopLeft,
            BottomRight,
            ChunkLike
        }

        private enum TerrainLayerSlot
        {
            Layer1 = 0,
            Layer2 = 1,
            Layer3 = 2,
            Layer4 = 3,
            Layer5 = 4
        }

        private enum EntityTool
        {
            None,
            Place,
            ClearNode
        }

        private enum FogTool { None, Paint, Erase }

        [SerializeField] private LevelConfigSO _levelConfig;
        [SerializeField] private ThemeBlockPaletteSO _themePalette;
        [SerializeField] private ThemeBlockPaletteSO _targetThemePalette;
        [SerializeField] private MapLayoutSO _mapLayout;
        [SerializeField] private Transform _terrainRoot;
        [SerializeField] private AuthoringTab _tab;
        [SerializeField] private bool _enableSceneTool = true;

        [SerializeField] private MapBlockType _terrainFilter = MapBlockType.Wall;
        [SerializeField] private TerrainTool _terrainTool;
        [SerializeField] private MapBlockDataSO _selectedBlock;
        [SerializeField] private string _terrainSortingLayer = "Default";
        [SerializeField] private int _terrainSortingOrder;
        [SerializeField] private TerrainSortMode _terrainSortMode = TerrainSortMode.TopLeft;
        [SerializeField] private TerrainLayerSlot _terrainLayerSlot = TerrainLayerSlot.Layer1;
        [SerializeField] private bool _showGrid = true;
        [SerializeField] private bool _showHoverOutline = true;
        [SerializeField] private bool _restrictToBounds = true;
        [SerializeField] private int _gridPadding = 3;
        [SerializeField] private bool _useCustomGridSize;
        [SerializeField] private float _customCellWidth = 1f;
        [SerializeField] private float _customCellHeight = 0.5f;
        [SerializeField] private float _mapScale = 5f;
        [SerializeField] private float _nudgeStep = 0.02f;
        [SerializeField] private Vector2Int _selectedTerrainCell;
        [SerializeField] private bool _hasSelectedTerrainCell;
        [SerializeField] private bool _showGridSettingsFoldout = true;

        [SerializeField] private EntityTool _entityTool;
        [SerializeField] private EntityDataSO _selectedEntityData;
        [SerializeField] private int _powerOverride = -1;
        [SerializeField] private bool _faceRight = true;
        [SerializeField] private bool _useItemTypeOverride;
        [SerializeField] private ItemType _itemTypeOverride;
        [SerializeField] private bool _requireRewardedAd;
        [SerializeField] private string _selectedNodeId;
        [SerializeField] private bool _showSceneNodeLabels = true;

        [SerializeField] private EnemyThemeConversionMapSO _enemyConversionMap;
        [SerializeField] private EnemyTheme _targetEnemyTheme;

        [SerializeField] private ThemeConversionMapSO _conversionMap;

        [SerializeField] private FogTool _fogTool;
        [SerializeField] private MapBlockDataSO _selectedFogBlock;
        [SerializeField] private List<int> _selectedLeverIds = new();
        [SerializeField] private float _fogScale = 1f;

        private Vector2Int _lastEditedFogCell;
        private bool _hasLastEditedFogCell;

        private readonly List<ThemeBlockPaletteSO> _themePaletteCatalog = new();
        private bool _themePaletteCatalogLoaded;

        private int _playerStartPower = 2;
        private bool _setPlayerStartMode;
        private string _playerStartNodeIdDraft;
        private bool _isPlayerFaceRight = true;

        private Vector2 _scroll;
        private Vector2 _entityCatalogScroll;
        private Vector2 _nodeEntityScroll;
        private readonly Dictionary<string, GameObject> _terrainInstances = new();
        private readonly List<EntityDataSO> _entityCatalog = new();
        private bool _entityCatalogLoaded;
        private Vector2Int _hoverCell;
        private bool _hasHoverCell;
        private Vector2Int _lastEditedCell;
        private bool _hasLastEditedCell;

        private const string TerrainRootName = "GD_Terrain_Root";
        private const string PrefPrefix = "HeroTower.LevelAuthoring.";
        private const string PrefMapScale = PrefPrefix + "MapScale";
        private const string PrefGridPadding = PrefPrefix + "GridPadding";
        private const string PrefUseCustomGridSize = PrefPrefix + "UseCustomGridSize";
        private const string PrefCustomCellWidth = PrefPrefix + "CustomCellWidth";
        private const string PrefCustomCellHeight = PrefPrefix + "CustomCellHeight";
        private const string PrefFlipX = PrefPrefix + "FlipX";
        private bool _flipX;

        private Dictionary<MapBlockDataSO, BlockConversionGroup> _cachedLookup;
        private ThemeConversionMapSO _cachedLookupSource;

        private Dictionary<Sprite, MapBlockDataSO> _cachedSpriteLookup;
        private ThemeBlockPaletteSO _cachedSpriteLookupSource;

        private static readonly List<LevelAuthoringWindow> _openWindows = new();

        private QuickCreateTab _quickCreate;
        private readonly LevelTestTab _levelTestTab = new();

        private QuickCreateTab QuickCreate
        {
            get
            {
                if (_quickCreate != null) return _quickCreate;
                _quickCreate = new QuickCreateTab();
                _quickCreate.Created += r =>
                {
                    UseCreatedLevel(r.Config, r.Layout);
                    if (r.Prefab != null) Selection.activeGameObject = QuickLevelCreator.PlaceInScene(r.Prefab);
                };
                return _quickCreate;
            }
        }

        public void UseCreatedLevel(LevelConfigSO config, MapLayoutSO layout)
        {
            if (config != null) _levelConfig = config;
            if (layout != null) _mapLayout = layout;
            Repaint();
        }

        [MenuItem("HeroTower/Level Authoring Tool")]
        public static void Open()
        {
            var w = GetWindow<LevelAuthoringWindow>("Level Authoring");
            w.minSize = new Vector2(560f, 520f);
        }

        private void OnEnable()
        {
            LoadEditorPrefs();
            SceneView.duringSceneGui += OnSceneGUI;
            RebuildTerrainCache();
            EditorApplication.hierarchyChanged += HandleHierarchyChanged;
            EditorApplication.hierarchyWindowItemOnGUI += HandleHierarchyItemGUI;
            _openWindows.Add(this);
        }

        private void OnDisable()
        {
            ClearLineDrag();
            SaveEditorPrefs();
            SceneView.duringSceneGui -= OnSceneGUI;
            EditorApplication.hierarchyChanged -= HandleHierarchyChanged;
            EditorApplication.hierarchyWindowItemOnGUI -= HandleHierarchyItemGUI;
            _openWindows.Remove(this);
        }

        private void OnFocus()
        {
            _entityCatalogLoaded = false;
            _themePaletteCatalogLoaded = false;
            RebuildTerrainCache();
            Repaint();
        }

        private void HandleHierarchyChanged()
        {
            if (_terrainRoot == null)
                RebuildTerrainCache();

            Repaint();
        }

        public static void InvalidateAllOpenWindows()
        {
            foreach (var w in _openWindows)
            {
                if (w == null) continue;
                w._entityCatalogLoaded = false;
                w._themePaletteCatalogLoaded = false;
                w.Repaint();
            }
        }

        private void LoadEditorPrefs()
        {
            _mapScale = Mathf.Max(0.1f, EditorPrefs.GetFloat(PrefMapScale, _mapScale));
            _gridPadding = Mathf.Max(0, EditorPrefs.GetInt(PrefGridPadding, _gridPadding));
            _useCustomGridSize = EditorPrefs.GetBool(PrefUseCustomGridSize, _useCustomGridSize);
            _customCellWidth = Mathf.Max(0.1f, EditorPrefs.GetFloat(PrefCustomCellWidth, _customCellWidth));
            _customCellHeight = Mathf.Max(0.05f, EditorPrefs.GetFloat(PrefCustomCellHeight, _customCellHeight));
            _flipX = EditorPrefs.GetBool(PrefFlipX, false);
        }

        private void SaveEditorPrefs()
        {
            EditorPrefs.SetFloat(PrefMapScale, Mathf.Max(0.1f, _mapScale));
            EditorPrefs.SetInt(PrefGridPadding, Mathf.Max(0, _gridPadding));
            EditorPrefs.SetBool(PrefUseCustomGridSize, _useCustomGridSize);
            EditorPrefs.SetFloat(PrefCustomCellWidth, Mathf.Max(0.1f, _customCellWidth));
            EditorPrefs.SetFloat(PrefCustomCellHeight, Mathf.Max(0.05f, _customCellHeight));
            EditorPrefs.SetBool(PrefFlipX, _flipX);
        }

        private void OnGUI()
        {
            DrawHeader();
            ClearLineDragIfLeft();
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            switch (_tab)
            {
                case AuthoringTab.Terrain:
                    DrawTerrainTab();
                    break;
                case AuthoringTab.Entities:
                    DrawEntitiesTabV2();
                    break;
                case AuthoringTab.Player:
                    DrawPlayerTabV2();
                    break;
                case AuthoringTab.Fog:
                    DrawFogTab();
                    break;
                case AuthoringTab.ThemeSwap:
                    DrawThemeSwapTab();
                    break;
                case AuthoringTab.Validate:
                    DrawValidateTab();
                    break;
                case AuthoringTab.QuickCreate:
                    QuickCreate.Draw();
                    break;
                case AuthoringTab.Test:
                    _levelTestTab.Draw(_levelConfig);
                    break;
            }

            if (GUILayout.Button("Refresh", GUILayout.Width(70)))
            {
                _entityCatalogLoaded = false;
                _themePaletteCatalogLoaded = false;
                RebuildTerrainCache();
                Repaint();
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawHeader()
        {
            EditorGUILayout.LabelField("Level Authoring Tool", EditorStyles.boldLabel);
            _levelConfig = (LevelConfigSO)EditorGUILayout.ObjectField("Level Config", _levelConfig, typeof(LevelConfigSO), false);
            if (_levelConfig != null)
            {
                var nextLevelType = (LevelType)EditorGUILayout.EnumPopup("Level Type", _levelConfig.levelType);
                if (nextLevelType != _levelConfig.levelType)
                {
                    Undo.RecordObject(_levelConfig, "Change level type");
                    _levelConfig.levelType = nextLevelType;
                    EditorUtility.SetDirty(_levelConfig);
                }

                var nextLevelTheme = (EnemyTheme)EditorGUILayout.EnumPopup("Level Theme", _levelConfig.enemyTheme);
                if (nextLevelTheme != _levelConfig.enemyTheme)
                {
                    Undo.RecordObject(_levelConfig, "Change level theme");
                    _levelConfig.enemyTheme = nextLevelTheme;
                    EditorUtility.SetDirty(_levelConfig);
                }

                var nextMapType = (MapType)EditorGUILayout.EnumPopup("Map Type", _levelConfig.mapType);
                if (nextMapType != _levelConfig.mapType)
                {
                    Undo.RecordObject(_levelConfig, "Change map type");
                    _levelConfig.mapType = nextMapType;
                    EditorUtility.SetDirty(_levelConfig);
                }

                var nextLevelTimer = EditorGUILayout.FloatField("Timer Seconds", _levelConfig.timerSeconds);
                if (!Mathf.Approximately(nextLevelTimer, _levelConfig.timerSeconds))
                {
                    Undo.RecordObject(_levelConfig, "Change timer seconds");
                    _levelConfig.timerSeconds = nextLevelTimer;
                    EditorUtility.SetDirty(_levelConfig);
                }
            }
            _mapLayout = (MapLayoutSO)EditorGUILayout.ObjectField("Map Layout", _mapLayout, typeof(MapLayoutSO), false);
            _themePalette = (ThemeBlockPaletteSO)EditorGUILayout.ObjectField("Theme Palette", _themePalette, typeof(ThemeBlockPaletteSO), false);
            _terrainRoot = (Transform)EditorGUILayout.ObjectField("Terrain Root", _terrainRoot, typeof(Transform), true);
            _enableSceneTool = EditorGUILayout.Toggle("Enable Scene Tool", _enableSceneTool);
            _tab = (AuthoringTab)GUILayout.Toolbar((int)_tab, new[] { "Terrain", "Entities", "Player", "Fog", "Theme Swap", "Validate", "Tạo nhanh", "Test" });
            GUILayout.Space(8);
        }

        private void DrawTerrainTab()
        {
            EditorGUILayout.HelpBox("GD: chọn block rồi click scene để đặt/xóa.", MessageType.Info);
            DrawTerrainFilterPopup();
            _terrainTool = (TerrainTool)GUILayout.Toolbar((int)_terrainTool, new[] { "None", "Paint", "Erase", "Kéo dòng" });
            if (_terrainTool == TerrainTool.Line)
                EditorGUILayout.HelpBox("Kéo dòng: nhấn vào viên có sẵn (kéo tiếp, chép lệch/flip/sorting) hoặc ô trống, kéo theo 1 trục iso, thả để đặt. Esc / chuột phải để huỷ.", MessageType.None);
            _flipX = EditorGUILayout.Toggle("Flip X", _flipX);
            _terrainLayerSlot = (TerrainLayerSlot)EditorGUILayout.EnumPopup("Layer Slot", _terrainLayerSlot);
            DrawSortingLayerPopup(ref _terrainSortingLayer);
            _terrainSortingOrder = EditorGUILayout.IntField("Sorting Order", _terrainSortingOrder);
            _terrainSortMode = (TerrainSortMode)EditorGUILayout.EnumPopup("Sort Mode", _terrainSortMode);
            _showGridSettingsFoldout = EditorGUILayout.BeginFoldoutHeaderGroup(_showGridSettingsFoldout, "Grid Settings");
            if (_showGridSettingsFoldout)
            {
                DrawGridScaleControls();
                _showGrid = EditorGUILayout.Toggle("Show Grid", _showGrid);
                _showHoverOutline = EditorGUILayout.Toggle("Show Hover Outline", _showHoverOutline);
                _restrictToBounds = EditorGUILayout.Toggle("Restrict To Bounds", _restrictToBounds);
                _gridPadding = Mathf.Max(0, EditorGUILayout.IntField("Grid Padding", _gridPadding));
                _useCustomGridSize = EditorGUILayout.Toggle("Override Cell Spacing", _useCustomGridSize);
                if (_useCustomGridSize)
                {
                    _customCellWidth = Mathf.Max(0.1f, EditorGUILayout.FloatField("Spacing Width", _customCellWidth));
                    _customCellHeight = Mathf.Max(0.05f, EditorGUILayout.FloatField("Spacing Height", _customCellHeight));
                    EditorGUILayout.HelpBox("Giảm spacing nếu các block cùng scale nhưng khoảng cách snap đang bị thưa.", MessageType.None);
                }
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
            DrawSelectedBlockPlacementControls();
            EditorGUILayout.HelpBox("Paint: click từng ô. Erase: click hoặc kéo. Kéo dài: dùng Kéo dòng.\n" + ShortcutHint, MessageType.None);
            DrawNudgeTools();

            if (_themePalette != null)
            {
                foreach (var block in _themePalette.GetByType(_terrainFilter))
                {
                    if (block == null) continue;
                    EditorGUILayout.BeginHorizontal("box");
                    DrawBlockIcon(block.sprite, 24f);
                    EditorGUILayout.LabelField(block.name);
                    if (GUILayout.Button(_selectedBlock == block ? "Selected" : "Use", GUILayout.Width(80)))
                    {
                        _selectedBlock = block;
                        _tab = AuthoringTab.Terrain;
                        if (_terrainTool != TerrainTool.Line) _terrainTool = TerrainTool.Paint;
                        Repaint();
                        SceneView.RepaintAll();
                    }
                    EditorGUILayout.EndHorizontal();
                }
            }

            if (_selectedBlock != null && _selectedBlock.sprite == null && !_selectedBlock.HasSpine)
                EditorGUILayout.HelpBox($"Block '{_selectedBlock.name}' chưa có sprite.", MessageType.Warning);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Create/Bind Terrain Root")) EnsureTerrainRoot();
            if (GUILayout.Button("Rebuild Terrain From Layout")) RebuildTerrainFromLayout();
            EditorGUILayout.EndHorizontal();
            if (GUILayout.Button("Apply Scale To Existing Terrain"))
                ApplyScaleToExistingTerrain();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Sync Layout From Scene"))
                SyncLayoutFromSceneRoot();
            if (GUILayout.Button("Clear Layout Placements"))
                ClearLayoutPlacements();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawEntitiesTab()
        {
            DrawEntitiesTabV2();
            if (_tab == AuthoringTab.Entities) return;
            EditorGUILayout.HelpBox("GD: chọn quái/vật thể, click vào node để đặt.", MessageType.Info);
            EnsureEntityCatalog();
            _showSceneNodeLabels = EditorGUILayout.Toggle("Show Node Labels", _showSceneNodeLabels);

            _entityTool = (EntityTool)GUILayout.Toolbar((int)_entityTool, new[] { "None", "Place", "Clear Node" });
            _faceRight = EditorGUILayout.Toggle("Face Right", _faceRight);
            _powerOverride = EditorGUILayout.IntField($"{GetOverrideLabel(_selectedEntityData)} (-1 = default)", _powerOverride);

            var idx = Mathf.Max(0, _entityCatalog.IndexOf(_selectedEntityData));
            var names = new string[_entityCatalog.Count];
            for (var i = 0; i < _entityCatalog.Count; i++) names[i] = _entityCatalog[i] ? _entityCatalog[i].name : "None";
            if (_entityCatalog.Count > 0)
            {
                idx = EditorGUILayout.Popup("Entity", idx, names);
                _selectedEntityData = _entityCatalog[idx];
            }

            _useItemTypeOverride = EditorGUILayout.Toggle("Use ItemType Override", _useItemTypeOverride);
            if (_useItemTypeOverride)
                _itemTypeOverride = (ItemType)EditorGUILayout.EnumPopup("ItemType Override", _itemTypeOverride);
            if (CanRequireRewardedAd(_selectedEntityData))
                _requireRewardedAd = EditorGUILayout.Toggle("Require Rewarded Ad", _requireRewardedAd);
            else
                _requireRewardedAd = false;

            GUILayout.Space(8);
            EditorGUILayout.LabelField("Selected Node", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(string.IsNullOrEmpty(_selectedNodeId) ? "(none)" : _selectedNodeId);
            DrawSelectedNodeSpawnEditor();
        }

        private void DrawEntitiesTabV2()
        {
            EditorGUILayout.HelpBox("GD: choose Node Id, choose entity, then Add. Scene click is no longer required for adding entities.", MessageType.Info);
            EnsureEntityCatalog();
            _showSceneNodeLabels = EditorGUILayout.Toggle("Show Node Labels", _showSceneNodeLabels);

            DrawEntityNodeSelector();

            if (_levelConfig != null && !string.IsNullOrEmpty(_selectedNodeId) &&
                _selectedNodeId == _levelConfig.playerStartNodeId)
            {
                EditorGUILayout.HelpBox("Selected node is Player Start. Avoid placing enemies/items here unless intentional.", MessageType.Warning);
            }

            DrawEntityNodeActions();

            GUILayout.Space(8);
            DrawSelectedNodeSpawnEditorV2();
        }

        private void DrawEntityNodeSelector()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Node Selection", EditorStyles.boldLabel);

            var nodeIds = GetEditableNodeIds();
            if (nodeIds.Count > 0)
            {
                if (string.IsNullOrEmpty(_selectedNodeId) || !nodeIds.Contains(_selectedNodeId))
                    _selectedNodeId = nodeIds[0];

                var currentIndex = Mathf.Max(0, nodeIds.IndexOf(_selectedNodeId));
                var nextIndex = EditorGUILayout.Popup("Node Id", currentIndex, nodeIds.ToArray());
                _selectedNodeId = nodeIds[Mathf.Clamp(nextIndex, 0, nodeIds.Count - 1)];
            }
            else
            {
                _selectedNodeId = EditorGUILayout.TextField("Node Id", _selectedNodeId);
                EditorGUILayout.HelpBox("No MapNode found in Scene. You can still type Node Id manually.", MessageType.Warning);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawEntityAddPanel()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Add Entity", EditorStyles.boldLabel);
            _faceRight = EditorGUILayout.Toggle("Face Right", _faceRight);
            _powerOverride = EditorGUILayout.IntField($"{GetOverrideLabel(_selectedEntityData)} (-1 = default)", _powerOverride);

            DrawGroupedEntityMenu("Entity", _selectedEntityData, data =>
            {
                _selectedEntityData = data;
                Repaint();
            });

            _useItemTypeOverride = EditorGUILayout.Toggle("Use ItemType Override", _useItemTypeOverride);
            if (_useItemTypeOverride)
                _itemTypeOverride = (ItemType)EditorGUILayout.EnumPopup("ItemType Override", _itemTypeOverride);
            if (CanRequireRewardedAd(_selectedEntityData))
                _requireRewardedAd = EditorGUILayout.Toggle("Require Rewarded Ad", _requireRewardedAd);
            else
                _requireRewardedAd = false;

            GUILayout.Space(8);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginDisabledGroup(_levelConfig == null || string.IsNullOrEmpty(_selectedNodeId) || _selectedEntityData == null);
                if (GUILayout.Button("Add Entity To Node", GUILayout.Height(28)))
                    AddEntityToNode(_selectedNodeId);
                EditorGUI.EndDisabledGroup();

                EditorGUI.BeginDisabledGroup(_levelConfig == null || string.IsNullOrEmpty(_selectedNodeId));
                if (GUILayout.Button("Clear Node", GUILayout.Height(28), GUILayout.Width(110)))
                    ClearNodeSpawn(_selectedNodeId);
                EditorGUI.EndDisabledGroup();
            }

            GUILayout.Space(4);
            EditorGUILayout.LabelField("Entity Catalog", EditorStyles.miniBoldLabel);
            _entityCatalogScroll = EditorGUILayout.BeginScrollView(_entityCatalogScroll, GUILayout.MinHeight(70), GUILayout.MaxHeight(130));
            foreach (var data in _entityCatalog)
            {
                if (data == null) continue;
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.ObjectField(data, typeof(EntityDataSO), false);
                    if (GUILayout.Button("Use", GUILayout.Width(58)))
                        _selectedEntityData = data;
                }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawEntityNodeActions()
        {
            EditorGUILayout.BeginVertical("box");
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginDisabledGroup(_levelConfig == null || string.IsNullOrEmpty(_selectedNodeId));
                if (GUILayout.Button("Add Entity", GUILayout.Height(28)))
                    AddEmptyEntityToNode(_selectedNodeId);
                if (GUILayout.Button("Clear Node", GUILayout.Height(28), GUILayout.Width(110)))
                    ClearNodeSpawn(_selectedNodeId);
                EditorGUI.EndDisabledGroup();
            }
            EditorGUILayout.EndVertical();
        }

        private void DrawGroupedEntityMenu(string label, EntityDataSO current, System.Action<EntityDataSO> onSelected)
        {
            if (_entityCatalog.Count == 0)
            {
                EditorGUILayout.Popup(label, 0, new[] { "No EntityDataSO found" });
                return;
            }

            var rect = EditorGUILayout.GetControlRect();
            var fieldRect = EditorGUI.PrefixLabel(rect, new GUIContent(label));
            var buttonLabel = current != null ? current.name : "(None)";

            if (GUI.Button(fieldRect, buttonLabel, EditorStyles.popup))
            {
                var countByCategory = new Dictionary<string, int>();
                foreach (var data in _entityCatalog)
                {
                    if (data == null) continue;
                    var cat = GetEntityCategory(data);
                    countByCategory.TryGetValue(cat, out var c);
                    countByCategory[cat] = c + 1;
                }

                var menu = new GenericMenu();
                foreach (var data in _entityCatalog)
                {
                    if (data == null) continue;
                    var cat = GetEntityCategory(data);

                    var path = countByCategory[cat] > 1
                        ? $"{cat}/{data.name}"
                        : data.name;

                    var target = data;
                    menu.AddItem(new GUIContent(path), data == current, () => onSelected(target));
                }
                menu.ShowAsContext();
            }
        }

        private void DrawEntityDataPopup(ref EntityDataSO selected, string label)
        {
            if (_entityCatalog.Count == 0)
            {
                EditorGUILayout.Popup(label, 0, new[] { "No EntityDataSO found" });
                return;
            }

            var idx = Mathf.Max(0, _entityCatalog.IndexOf(selected));
            var names = new string[_entityCatalog.Count];
            for (var i = 0; i < _entityCatalog.Count; i++)
                names[i] = _entityCatalog[i] ? _entityCatalog[i].name : "None";

            idx = EditorGUILayout.Popup(label, idx, names);
            selected = _entityCatalog[Mathf.Clamp(idx, 0, _entityCatalog.Count - 1)];
        }

        private void HandleHierarchyItemGUI(int instanceID, Rect selectionRect)
        {
            if (_conversionMap == null || _targetThemePalette == null) return;

            var obj = EditorUtility.InstanceIDToObject(instanceID) as GameObject;
            if (obj == null) return;

            if (NeedsConversionHighlight(obj))
                EditorGUI.DrawRect(selectionRect, new Color(1f, 0.2f, 0.2f, 0.3f));
        }

        private bool NeedsConversionHighlight(GameObject go)
        {
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) return false;

            var marker = go.GetComponent<TerrainCellMarker>();
            var sourceBlock = marker != null ? marker.blockData : null;

            if (sourceBlock == null && sr.sprite != null)
            {
                EnsureSpriteLookupCache();
                _cachedSpriteLookup.TryGetValue(sr.sprite, out sourceBlock);
            }

            if (sourceBlock == null)
                return true; // case 1

            if (sourceBlock.isSharedAcrossThemes)
                return false; // case 2 — không phải lỗi

            EnsureGroupLookupCache();
            return ResolveConversionTarget(sourceBlock, _cachedLookup, _targetThemePalette) == null; // case 3/4
        }

        private void EnsureGroupLookupCache()
        {
            if (_cachedLookup != null && _cachedLookupSource == _conversionMap) return;
            _cachedLookup = BuildBlockToGroupLookup(_conversionMap);
            _cachedLookupSource = _conversionMap;
        }

        private void EnsureSpriteLookupCache()
        {
            if (_cachedSpriteLookup != null && _cachedSpriteLookupSource == _themePalette) return;
            _cachedSpriteLookup = BuildSpriteLookup(_themePalette);
            _cachedSpriteLookupSource = _themePalette;
        }

        private static MapBlockDataSO ResolveConversionTarget(
            MapBlockDataSO sourceBlock,
            Dictionary<MapBlockDataSO, BlockConversionGroup> lookup,
            ThemeBlockPaletteSO targetTheme)
        {
            if (sourceBlock == null || sourceBlock.isSharedAcrossThemes) return null;
            if (!lookup.TryGetValue(sourceBlock, out var group)) return null;
            return FindFirstVariantForTheme(group, targetTheme);
        }

        private static string GetEntityCategory(EntityDataSO data)
        {
            if (data == null) return "Other";
            return data switch
            {
                BossEntityDataSO => "Boss",
                PrincessDataSO => "Princess",
                CoinEntityDataSO => "Coin",
                EndRoomDataSO => "EndRoom",
                RewardRoomDataSO => "RewardRoom",
                TeleportGateDataSO => "Teleport",
                EnemyDataSO => "Enemy",
                ItemDataSO => "Item",
                _ => GetCategoryFromNamePrefix(data.name)
            };
        }

        private static string GetCategoryFromNamePrefix(string assetName)
        {
            var idx = assetName.IndexOf('_');
            return idx > 0 ? assetName[..idx] : "Other";
        }

        private static string DrawNodeIdPopup(string label, string currentNodeId, List<string> nodeIds)
        {
            if (nodeIds == null || nodeIds.Count == 0)
                return EditorGUILayout.TextField(label, currentNodeId);

            var options = new List<string>(nodeIds);
            if (!string.IsNullOrEmpty(currentNodeId) && !options.Contains(currentNodeId))
                options.Add(currentNodeId);

            options.Sort();
            var currentIndex = Mathf.Max(0, options.IndexOf(currentNodeId));
            var nextIndex = EditorGUILayout.Popup(label, currentIndex, options.ToArray());
            return options[Mathf.Clamp(nextIndex, 0, options.Count - 1)];
        }

        private static bool CanRequireRewardedAd(EntityDataSO data)
        {
            return data is ItemDataSO item && item.IsEquipment;
        }

        private static string GetOverrideLabel(EntityDataSO data)
        {
            return data switch
            {
                EndRoomDataSO => "Coin Reward Override",
                CoinEntityDataSO => "Coin Override",
                ItemDataSO => "Value Override",
                EnemyDataSO => "Power Override",
                _ => "Power Override"
            };
        }

        private void DrawPlayerTabV2()
        {
            if (_levelConfig == null)
            {
                EditorGUILayout.HelpBox("Assign LevelConfig first.", MessageType.Warning);
                return;
            }

            var nodeIds = GetEditableNodeIds();
            var nextStartNodeId = _levelConfig.playerStartNodeId;
            if (nodeIds.Count > 0)
            {
                if (string.IsNullOrEmpty(nextStartNodeId) || !nodeIds.Contains(nextStartNodeId))
                    nextStartNodeId = nodeIds[0];

                var currentIndex = Mathf.Max(0, nodeIds.IndexOf(nextStartNodeId));
                var nextIndex = EditorGUILayout.Popup("Start Node Id", currentIndex, nodeIds.ToArray());
                nextStartNodeId = nodeIds[Mathf.Clamp(nextIndex, 0, nodeIds.Count - 1)];
            }
            else
            {
                nextStartNodeId = EditorGUILayout.TextField("Start Node Id", nextStartNodeId);
            }

            var nextStartPower = Mathf.Max(1, EditorGUILayout.IntField("Start Power", _levelConfig.playerStartPower));
            var nextFaceRight = EditorGUILayout.Toggle("Is Player Face Right", _levelConfig.isPlayerFaceRight);

            if (nextStartNodeId != _levelConfig.playerStartNodeId ||
                nextStartPower != _levelConfig.playerStartPower ||
                nextFaceRight != _levelConfig.isPlayerFaceRight)
            {
                Undo.RecordObject(_levelConfig, "Edit player start");
                _levelConfig.playerStartNodeId = nextStartNodeId;
                _levelConfig.playerStartPower = nextStartPower;
                _levelConfig.isPlayerFaceRight = nextFaceRight;
                EditorUtility.SetDirty(_levelConfig);
            }
        }

        private void DrawThemeSwapTab()
        {
            EditorGUILayout.LabelField("Map Theme", EditorStyles.boldLabel);
            _conversionMap = (ThemeConversionMapSO)EditorGUILayout.ObjectField("Conversion Map", _conversionMap, typeof(ThemeConversionMapSO), false);
            DrawThemePaletteMenu("Target Theme", _targetThemePalette, picked =>
            {
                _targetThemePalette = picked;
                Repaint();
            });
            EditorGUI.BeginDisabledGroup(_conversionMap == null || _targetThemePalette == null);
            if (GUILayout.Button("Convert Map To Target Theme"))
                ConvertThemeBlocks();
            EditorGUI.EndDisabledGroup();

            GUILayout.Space(12);
            EditorGUILayout.LabelField("Enemy Theme", EditorStyles.boldLabel);
            _enemyConversionMap = (EnemyThemeConversionMapSO)EditorGUILayout.ObjectField("Conversion Enemy Theme", _enemyConversionMap, typeof(EnemyThemeConversionMapSO), false);
            _targetEnemyTheme = (EnemyTheme)EditorGUILayout.EnumPopup("Target Enemy Theme", _targetEnemyTheme);
            EditorGUI.BeginDisabledGroup(_enemyConversionMap == null || _levelConfig == null);
            if (GUILayout.Button("Convert Enemies To Target Theme"))
                ConvertEnemyTheme();
            EditorGUI.EndDisabledGroup();
        }

        private void DrawPlayerTab()
        {
            EditorGUILayout.HelpBox("GD: bật Set Start Mode rồi click node để đặt vị trí spawn player.", MessageType.Info);
            _setPlayerStartMode = EditorGUILayout.Toggle("Set Start Mode", _setPlayerStartMode);
            _playerStartPower = Mathf.Max(1, EditorGUILayout.IntField("Start Power", _playerStartPower));
            _isPlayerFaceRight = EditorGUILayout.Toggle("Is Player Face Right", _isPlayerFaceRight);

            if (_levelConfig != null)
            {
                if (string.IsNullOrEmpty(_playerStartNodeIdDraft))
                    _playerStartNodeIdDraft = _levelConfig.playerStartNodeId;

                var nodeIds = GetSceneNodeIds();
                if (nodeIds.Count > 0)
                {
                    var currentIndex = Mathf.Max(0, nodeIds.IndexOf(_playerStartNodeIdDraft));
                    var nextIndex = EditorGUILayout.Popup("Start Node (Dropdown)", currentIndex, nodeIds.ToArray());
                    _playerStartNodeIdDraft = nodeIds[Mathf.Clamp(nextIndex, 0, nodeIds.Count - 1)];
                }
                _playerStartNodeIdDraft = EditorGUILayout.TextField("Start Node Id", _playerStartNodeIdDraft);

                EditorGUILayout.LabelField("Current Start Node", string.IsNullOrEmpty(_levelConfig.playerStartNodeId) ? "(none)" : _levelConfig.playerStartNodeId);
                if (GUILayout.Button("Apply Player Start To Level"))
                {
                    Undo.RecordObject(_levelConfig, "Set player start");
                    _levelConfig.playerStartNodeId = _playerStartNodeIdDraft;
                    _levelConfig.playerStartPower = _playerStartPower;
                    _levelConfig.isPlayerFaceRight = _isPlayerFaceRight;
                    EditorUtility.SetDirty(_levelConfig);
                }
            }
        }

        private void DrawValidateTab()
        {
            if (_levelConfig == null)
            {
                EditorGUILayout.HelpBox("Assign LevelConfig trước.", MessageType.Warning);
                return;
            }

            if (GUILayout.Button("Quick Validate"))
                QuickValidate();

            if (GUILayout.Button("Save Assets"))
            {
                EditorUtility.SetDirty(_levelConfig);
                if (_mapLayout != null) EditorUtility.SetDirty(_mapLayout);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
        }

        private void OnSceneGUI(SceneView sceneView)
        {
            ClearLineDragIfLeft();
            if (!_enableSceneTool) return;
            UpdateHoverCell();
            DrawGridOverlay();
            DrawHoverOutline();
            DrawSceneNodeOverlays();
            DrawPlayerSpawnOverlay();

            if (_tab == AuthoringTab.Terrain)
                HandleTerrainSceneInput();

            if (_tab == AuthoringTab.Entities)
                DrawSelectedNodeTeleportOffsetHandles();

            if (_tab == AuthoringTab.Fog)
            {
                HandleFogSceneInput();
            }
        }

        private void HandleTerrainSceneInput()
        {
            if (_terrainTool == TerrainTool.None || _mapLayout == null) return;
            var e = Event.current;
            if (e == null) return;
            if (_terrainTool == TerrainTool.Line)
            {
                HandleLineDragInput(e);
                return;
            }
            if (e.alt) return;
            if (e.type == EventType.MouseUp && e.button == 0)
            {
                _hasLastEditedCell = false;
                return;
            }

            // Paint chỉ đặt theo click (kéo dài dùng chế độ Kéo dòng); Erase vẫn cho kéo.
            var allowDrag = _terrainTool == TerrainTool.Erase;
            var isPaintEvent = (e.type == EventType.MouseDown || (allowDrag && e.type == EventType.MouseDrag)) && e.button == 0;
            if (!isPaintEvent)
            {
                if (e.type == EventType.MouseDrag && e.button == 0) e.Use();
                return;
            }

            var ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            if (!TryHitMapPlane(ray, out var world)) return;
            var cell = WorldToCell(world);
            if (_restrictToBounds && _mapLayout != null && !_mapLayout.paintBounds.Contains(cell))
            {
                e.Use();
                return;
            }
            if (_hasLastEditedCell && _lastEditedCell == cell) return;

            if (_terrainTool == TerrainTool.Paint)
            {
                if (_selectedBlock == null) return;
                PaintTerrainCell(cell, _selectedBlock);
            }
            else if (_terrainTool == TerrainTool.Erase)
            {
                var marker = PickTerrainMarkerAtMouse(e.mousePosition);
                if (marker != null)
                {
                    if (marker.layerSlot == (int)_terrainLayerSlot)
                    {
                        EraseTerrainCellHard(marker);
                        cell = marker.cell;
                    }
                    else
                    {
                        // Clicked a different layer: do not erase.
                        e.Use();
                        return;
                    }
                }
                else
                {
                    EraseTerrainCell(cell, (int)_terrainLayerSlot);
                }
            }

            _lastEditedCell = cell;
            _hasLastEditedCell = true;
            _selectedTerrainCell = cell;
            _hasSelectedTerrainCell = true;
            e.Use();
        }

        private void HandleEntitySceneInput()
        {
            if (_entityTool == EntityTool.None || _levelConfig == null) return;
            var e = Event.current;
            if (e == null || e.alt) return;
            if (e.type != EventType.MouseDown || e.button != 0) return;

            var node = PickNodeAtMouse(e.mousePosition);
            if (node == null) return;
            _selectedNodeId = node.NodeId;

            if (_entityTool == EntityTool.ClearNode)
            {
                ClearNodeSpawn(node.NodeId);
                e.Use();
                return;
            }

            if (_selectedEntityData == null) return;
            AddEntityToNode(node.NodeId);
            e.Use();
        }

        private void HandlePlayerSceneInput()
        {
            if (!_setPlayerStartMode || _levelConfig == null) return;
            var e = Event.current;
            if (e == null || e.alt) return;
            if (e.type != EventType.MouseDown || e.button != 0) return;

            var node = PickNodeAtMouse(e.mousePosition);
            if (node == null) return;

            Undo.RecordObject(_levelConfig, "Set player start node");
            _levelConfig.playerStartNodeId = node.NodeId;
            _levelConfig.playerStartPower = Mathf.Max(1, _playerStartPower);
            _levelConfig.isPlayerFaceRight = _isPlayerFaceRight;
            EditorUtility.SetDirty(_levelConfig);
            e.Use();
        }

        private void PaintTerrainCell(Vector2Int cell, MapBlockDataSO block)
        {
            EnsureTerrainRoot();
            Undo.RecordObject(_mapLayout, "Paint terrain");

            var placement = new MapBlockPlacement
            {
                cell = cell,
                layerSlot = (int)_terrainLayerSlot,
                blockData = block,
                sortingLayerName = string.IsNullOrEmpty(_terrainSortingLayer) ? "Default" : _terrainSortingLayer,
                sortingOrder = ComputeTerrainSortingOrder(cell),
                flipX = _flipX
            };
            _mapLayout.SetPlacement(placement);
            EditorUtility.SetDirty(_mapLayout);
            SpawnTerrainInstance(placement);
        }

        private void EraseTerrainCell(Vector2Int cell, int layerSlot)
        {
            Undo.RecordObject(_mapLayout, "Erase terrain");
            var removedAny = RemoveAllPlacementsAt(cell, layerSlot);
            if (removedAny) EditorUtility.SetDirty(_mapLayout);

            var key = BuildTerrainKey(cell, layerSlot);
            if (_terrainInstances.TryGetValue(key, out var go) && go != null)
            {
                _terrainInstances.Remove(key);
                Undo.DestroyObjectImmediate(go);
            }
            else
            {
                // Cache may be stale after long editor sessions/sync. Fallback: scan scene root.
                EnsureTerrainRoot();
                if (_terrainRoot != null)
                {
                    for (var i = _terrainRoot.childCount - 1; i >= 0; i--)
                    {
                        var child = _terrainRoot.GetChild(i);
                        var marker = child.GetComponent<TerrainCellMarker>();
                        if (marker == null) continue;
                        if (marker.layerSlot != layerSlot || marker.cell != cell) continue;
                        Undo.DestroyObjectImmediate(child.gameObject);
                    }
                    RebuildTerrainCache();
                }
            }
        }

        private void EraseTerrainCellHard(TerrainCellMarker marker)
        {
            if (marker == null) return;
            var cell = marker.cell;
            var layer = marker.layerSlot;

            Undo.DestroyObjectImmediate(marker.gameObject);
            RebuildTerrainCache();

            // Then sanitize data source (remove all duplicates of same cell+layer).
            Undo.RecordObject(_mapLayout, "Erase terrain hard");
            var removedAny = RemoveAllPlacementsAt(cell, layer);
            if (removedAny) EditorUtility.SetDirty(_mapLayout);
        }

        private bool RemoveAllPlacementsAt(Vector2Int cell, int layerSlot)
        {
            if (_mapLayout == null || _mapLayout.placements == null) return false;
            var removed = false;
            for (var i = _mapLayout.placements.Count - 1; i >= 0; i--)
            {
                var p = _mapLayout.placements[i];
                if (p == null) continue;
                if (p.cell != cell || p.layerSlot != layerSlot) continue;
                _mapLayout.placements.RemoveAt(i);
                removed = true;
            }
            return removed;
        }

        private void SpawnTerrainInstance(MapBlockPlacement placement)
        {
            EnsureTerrainRoot();
            var key = BuildTerrainKey(placement.cell, placement.layerSlot);
            if (_terrainInstances.TryGetValue(key, out var old) && old != null)
                Undo.DestroyObjectImmediate(old);

            var go = new GameObject($"Terrain_{placement.cell.x}_{placement.cell.y}_L{placement.layerSlot + 1}_{placement.blockData.name}");
            Undo.RegisterCreatedObjectUndo(go, "Create terrain block");
            go.transform.SetParent(_terrainRoot, false);
            go.transform.position = GetTerrainPlacementWorld(placement);
            go.transform.localScale = Vector3.one * _mapScale;

            if (placement.blockData.HasSpine)
            {
                AddSpineDecor(go, placement);
            }
            else
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = placement.blockData.sprite;
                sr.sortingLayerName = string.IsNullOrEmpty(placement.sortingLayerName) ? "Default" : placement.sortingLayerName;
                sr.sortingOrder = placement.sortingOrder;
                sr.flipX = placement.flipX;
                sr.flipY = placement.flipY;
            }

            var marker = go.AddComponent<TerrainCellMarker>();
            marker.cell = placement.cell;
            marker.layerSlot = placement.layerSlot;
            marker.blockData = placement.blockData;
            _terrainInstances[key] = go;
        }

        private void EnsureTerrainRoot()
        {
            if (_terrainRoot != null) return;
            var existing = GameObject.Find(TerrainRootName);
            if (existing != null)
            {
                _terrainRoot = existing.transform;
                return;
            }

            var root = new GameObject(TerrainRootName);
            Undo.RegisterCreatedObjectUndo(root, "Create terrain root");
            _terrainRoot = root.transform;
        }

        private void RebuildTerrainFromLayout()
        {
            if (_mapLayout == null) return;
            EnsureTerrainRoot();

            for (var i = _terrainRoot.childCount - 1; i >= 0; i--)
                Undo.DestroyObjectImmediate(_terrainRoot.GetChild(i).gameObject);
            _terrainInstances.Clear();

            foreach (var p in _mapLayout.placements)
            {
                if (p == null || p.blockData == null) continue;
                SpawnTerrainInstance(p);
            }
        }

        private void RebuildTerrainCache()
        {
            _terrainInstances.Clear();
            if (_terrainRoot == null) return;
            var markers = _terrainRoot.GetComponentsInChildren<TerrainCellMarker>(true);
            foreach (var marker in markers)
            {
                if (marker == null) continue;
                _terrainInstances[BuildTerrainKey(marker.cell, marker.layerSlot)] = marker.gameObject;
            }
        }

        private void ApplyScaleToExistingTerrain()
        {
            EnsureTerrainRoot();
            if (_terrainRoot == null) return;
            Undo.IncrementCurrentGroup();
            var g = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Apply terrain scale");
            for (var i = 0; i < _terrainRoot.childCount; i++)
            {
                var child = _terrainRoot.GetChild(i);
                Undo.RecordObject(child, "Apply terrain scale");
                child.localScale = Vector3.one * _mapScale;
            }
            Undo.CollapseUndoOperations(g);
        }

        private void DrawGridScaleControls()
        {
            EditorGUILayout.BeginVertical("box");
            _mapScale = Mathf.Max(0.1f, EditorGUILayout.FloatField("Cell Scale", _mapScale));

            var (cellWidth, cellHeight) = GetGridSize();
            EditorGUILayout.LabelField("Effective Cell Size", $"{cellWidth:0.###} x {cellHeight:0.###}");

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel("Quick Scale");
            if (GUILayout.Button("1x", EditorStyles.miniButtonLeft)) _mapScale = 1f;
            if (GUILayout.Button("2x", EditorStyles.miniButtonMid)) _mapScale = 2f;
            if (GUILayout.Button("5x", EditorStyles.miniButtonRight)) _mapScale = 5f;
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void DrawSelectedBlockPlacementControls()
        {
            if (_selectedBlock == null) return;

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Selected Block Placement", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            var nextOffset = EditorGUILayout.Vector2Field("Default Visual Offset", _selectedBlock.visualOffset);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(_selectedBlock, "Edit block placement");
                _selectedBlock.visualOffset = nextOffset;
                EditorUtility.SetDirty(_selectedBlock);
                RebuildTerrainFromLayout();
                SceneView.RepaintAll();
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset Block Offset"))
                ResetSelectedBlockOffset();
            if (GUILayout.Button("Bake Selected Nudge To Block"))
                BakeSelectedNudgeToBlock();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginChangeCheck();
            var nextStep = EditorGUILayout.Vector2Field("Bước kéo (ô)", _selectedBlock.dragStepCells);
            if (EditorGUI.EndChangeCheck())
                SetSelectedBlockDragStep(nextStep);
            if (GUILayout.Button("Đo từ sprite", GUILayout.Width(90)) && _selectedBlock.sprite != null)
            {
                var step = TerrainLineDrag.SuggestStep(_selectedBlock.sprite.bounds.size.x, GetGridSize().cellWidth / Mathf.Max(0.1f, _mapScale), _selectedBlock.edgeType);
                SetSelectedBlockDragStep(new Vector2(step, step));
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void SetSelectedBlockDragStep(Vector2 step)
        {
            Undo.RecordObject(_selectedBlock, "Edit block drag step");
            _selectedBlock.dragStepCells = new Vector2(Mathf.Max(1f, step.x), Mathf.Max(1f, step.y));
            EditorUtility.SetDirty(_selectedBlock);
        }

        private void SyncLayoutFromSceneRoot()
        {
            if (_mapLayout == null)
            {
                Debug.LogWarning("[LevelAuthoring] Missing MapLayoutSO.");
                return;
            }
            EnsureTerrainRoot();
            if (_terrainRoot == null)
            {
                Debug.LogWarning("[LevelAuthoring] Missing Terrain Root.");
                return;
            }

            Undo.RecordObject(_mapLayout, "Sync layout from scene");
            _mapLayout.placements.Clear();

            var markers = _terrainRoot.GetComponentsInChildren<TerrainCellMarker>(true);
            foreach (var marker in markers)
            {
                if (marker == null || marker.blockData == null) continue;
                var renderer = marker.GetComponent<Renderer>();
                if (renderer == null) continue;
                var sr = renderer as SpriteRenderer;

                var p = new MapBlockPlacement
                {
                    cell = marker.cell,
                    layerSlot = marker.layerSlot,
                    blockData = marker.blockData,
                    sortingLayerName = renderer.sortingLayerName,
                    sortingOrder = renderer.sortingOrder,
                    flipX = sr != null ? sr.flipX : IsSpineFlipX(marker.gameObject),
                    flipY = sr != null && sr.flipY,
                    rotationZ = marker.transform.eulerAngles.z
                };
                // Giữ độ lệch thật (Nudge, bước lẻ của Kéo dòng) thay vì ép về 0.
                p.extraOffset = TerrainLineDrag.ExtraOffset(marker.transform.position, GetTerrainPlacementWorld(p), _mapScale);

                _mapLayout.SetPlacement(p);
            }

            EditorUtility.SetDirty(_mapLayout);
            RebuildTerrainCache();
            Debug.Log($"[LevelAuthoring] Synced {_mapLayout.placements.Count} placements from scene root.");
        }

        private void ConvertThemeBlocks()
        {
            if (_conversionMap == null || _targetThemePalette == null) return;

            EnsureTerrainRoot();
            if (_terrainRoot == null)
            {
                Debug.LogWarning("[LevelAuthoring] Missing Terrain Root.");
                return;
            }

            if (!EditorUtility.DisplayDialog(
                "Convert Theme",
                $"Đổi sprite toàn bộ terrain trong '{_terrainRoot.name}' sang theme '{_targetThemePalette.themeId}'?",
                "Convert", "Cancel"))
                return;

            var lookup = BuildBlockToGroupLookup(_conversionMap);
            var spriteLookup = BuildSpriteLookup(_themePalette);

            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Convert theme sprites");

            var converted = 0;
            var sharedKept = 0;
            var skippedNoMarker = 0;
            var skippedNoMapping = 0;
            var repairedMarkers = 0;

            var allSprites = _terrainRoot.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var sr in allSprites)
            {
                if (sr == null) continue;

                var marker = sr.GetComponent<TerrainCellMarker>();
                var sourceBlock = marker != null ? marker.blockData : null;

                if (sourceBlock == null && sr.sprite != null)
                    spriteLookup.TryGetValue(sr.sprite, out sourceBlock);

                if (sourceBlock == null)
                {
                    skippedNoMarker++;
                    continue;
                }

                if (sourceBlock.isSharedAcrossThemes)
                {
                    if (marker == null)
                    {
                        marker = Undo.AddComponent<TerrainCellMarker>(sr.gameObject);
                        marker.cell = WorldToCell(sr.transform.position);
                        marker.layerSlot = (int)_terrainLayerSlot;
                        repairedMarkers++;
                    }
                    if (marker.blockData != sourceBlock)
                    {
                        Undo.RecordObject(marker, "Repair terrain marker");
                        marker.blockData = sourceBlock;
                        EditorUtility.SetDirty(marker);
                    }
                    sharedKept++;
                    continue;
                }

                var target = ResolveConversionTarget(sourceBlock, lookup, _targetThemePalette);
                if (target == null || target.sprite == null)
                {
                    skippedNoMapping++;
                    continue;
                }

                Undo.RecordObject(sr, "Convert theme sprite");
                sr.sprite = target.sprite;
                EditorUtility.SetDirty(sr);

                if (marker == null)
                {
                    marker = Undo.AddComponent<TerrainCellMarker>(sr.gameObject);
                    marker.cell = WorldToCell(sr.transform.position);
                    marker.layerSlot = (int)_terrainLayerSlot;
                }
                Undo.RecordObject(marker, "Update terrain marker");
                marker.blockData = target;
                EditorUtility.SetDirty(marker);
                converted++;
            }

            if (_mapLayout != null)
                SyncLayoutFromSceneRoot();

            Undo.CollapseUndoOperations(undoGroup);
            _themePalette = _targetThemePalette;
            Debug.Log($"[LevelAuthoring] Theme convert done. Converted={converted}, SharedKept={sharedKept}, RepairedMarkers={repairedMarkers}, SkippedNoMarker={skippedNoMarker}, SkippedNoMapping={skippedNoMapping}.");
            EditorApplication.RepaintHierarchyWindow();
        }

        private void ConvertEnemyTheme()
        {
            if (_enemyConversionMap == null || _levelConfig == null) return;

            if (!EditorUtility.DisplayDialog(
                "Convert Enemy Theme",
                $"Đổi toàn bộ Enemy/Boss + rương phục kích trong LevelConfig sang theme '{_targetEnemyTheme}'?",
                "Convert", "Cancel"))
                return;

            var lookup = BuildEnemyGroupLookup(_enemyConversionMap);
            var roomLookup = BuildRewardRoomGroupLookup(_enemyConversionMap);

            Undo.RecordObject(_levelConfig, "Convert enemy theme");

            var converted = 0;
            var skipped = 0;

            if (_levelConfig.spawnConfigs != null)
            {
                foreach (var cfg in _levelConfig.spawnConfigs)
                {
                    if (cfg?.entities == null) continue;

                    foreach (var entry in cfg.entities)
                    {
                        if (entry == null) continue;

                        if (entry.data is EnemyDataSO sourceEnemy)
                        {
                            var target = ResolveEnemyConversionTarget(sourceEnemy, lookup, _targetEnemyTheme);
                            if (target == null)
                            {
                                Debug.LogError($"[LevelAuthoring] Node '{cfg.nodeId}': không có mapping cho '{sourceEnemy.name}' sang theme {_targetEnemyTheme}.");
                                skipped++;
                            }
                            else
                            {
                                entry.data = target;
                                converted++;
                            }
                        }
                        else if (entry.data is RewardRoomDataSO room && room.HasAmbushEnemy)
                        {
                            var targetRoom = ResolveRewardRoomConversionTarget(room, roomLookup, _targetEnemyTheme);
                            if (targetRoom == null)
                            {
                                Debug.LogError($"[LevelAuthoring] Node '{cfg.nodeId}': không có mapping rương phục kích cho '{room.name}' sang theme {_targetEnemyTheme} (EnemyThemeConversionMap → Reward Room Groups).");
                                skipped++;
                            }
                            else
                            {
                                entry.data = targetRoom;
                                converted++;
                            }
                        }

                        if (entry.rewardRoomAmbushEnemyDataOverride != null)
                        {
                            var ambushTarget = ResolveEnemyConversionTarget(entry.rewardRoomAmbushEnemyDataOverride, lookup, _targetEnemyTheme);
                            if (ambushTarget == null)
                            {
                                Debug.LogError($"[LevelAuthoring] Node '{cfg.nodeId}': không có mapping cho quái phục kích override '{entry.rewardRoomAmbushEnemyDataOverride.name}' sang theme {_targetEnemyTheme}.");
                                skipped++;
                            }
                            else
                            {
                                entry.rewardRoomAmbushEnemyDataOverride = ambushTarget;
                                converted++;
                            }
                        }
                    }
                }
            }

            _levelConfig.enemyTheme = _targetEnemyTheme;
            EditorUtility.SetDirty(_levelConfig);
            Debug.Log($"[LevelAuthoring] Enemy theme convert done. Converted={converted}, Skipped={skipped}.");
        }

        private static Dictionary<EnemyDataSO, EnemyConversionGroup> BuildEnemyGroupLookup(EnemyThemeConversionMapSO map)
        {
            var lookup = new Dictionary<EnemyDataSO, EnemyConversionGroup>();

            foreach (var group in map.groups)
            {
                if (group?.variants == null) continue;

                foreach (var variant in group.variants)
                {
                    if (variant?.data == null) continue;

                    if (lookup.TryGetValue(variant.data, out var existingGroup) && existingGroup != group)
                    {
                        Debug.LogWarning($"[LevelAuthoring] Enemy '{variant.data.name}' xuất hiện ở nhiều group ('{existingGroup.label}' và '{group.label}'). Dùng group đầu tiên tìm được.");
                        continue;
                    }

                    lookup[variant.data] = group;
                }
            }

            return lookup;
        }

        private static EnemyDataSO ResolveEnemyConversionTarget(
            EnemyDataSO sourceEnemy,
            Dictionary<EnemyDataSO, EnemyConversionGroup> lookup,
            EnemyTheme targetTheme)
        {
            if (sourceEnemy == null) return null;
            if (!lookup.TryGetValue(sourceEnemy, out var group)) return null;

            foreach (var variant in group.variants)
            {
                if (variant?.theme == targetTheme && variant.data != null)
                    return variant.data;
            }
            return null;
        }

        private static Dictionary<RewardRoomDataSO, RewardRoomConversionGroup> BuildRewardRoomGroupLookup(EnemyThemeConversionMapSO map)
        {
            var lookup = new Dictionary<RewardRoomDataSO, RewardRoomConversionGroup>();
            if (map.rewardRoomGroups == null) return lookup;

            foreach (var group in map.rewardRoomGroups)
            {
                if (group?.variants == null) continue;

                foreach (var variant in group.variants)
                {
                    if (variant?.data == null) continue;
                    if (!lookup.TryAdd(variant.data, group) && lookup[variant.data] != group)
                        Debug.LogWarning($"[LevelAuthoring] Rương '{variant.data.name}' xuất hiện ở nhiều group ('{lookup[variant.data].label}' và '{group.label}'). Dùng group đầu tiên tìm được.");
                }
            }

            return lookup;
        }

        private static RewardRoomDataSO ResolveRewardRoomConversionTarget(
            RewardRoomDataSO sourceRoom,
            Dictionary<RewardRoomDataSO, RewardRoomConversionGroup> lookup,
            EnemyTheme targetTheme)
        {
            if (!lookup.TryGetValue(sourceRoom, out var group)) return null;

            foreach (var variant in group.variants)
            {
                if (variant?.theme == targetTheme && variant.data != null)
                    return variant.data;
            }
            return null;
        }

        private static Dictionary<Sprite, MapBlockDataSO> BuildSpriteLookup(ThemeBlockPaletteSO theme)
        {
            var map = new Dictionary<Sprite, MapBlockDataSO>();
            if (theme == null) return map;

            foreach (var block in theme.GetAll())
            {
                if (block?.sprite == null) continue;
                if (!map.ContainsKey(block.sprite))
                    map[block.sprite] = block;
            }
            return map;
        }

        private static Dictionary<MapBlockDataSO, BlockConversionGroup> BuildBlockToGroupLookup(ThemeConversionMapSO map)
        {
            var lookup = new Dictionary<MapBlockDataSO, BlockConversionGroup>();

            foreach (var group in map.groups)
            {
                if (group?.variants == null) continue;

                foreach (var variant in group.variants)
                {
                    if (variant?.block == null) continue;

                    if (lookup.TryGetValue(variant.block, out var existingGroup) && existingGroup != group)
                    {
                        Debug.LogWarning($"[LevelAuthoring] Block '{variant.block.name}' xuất hiện ở nhiều group ('{existingGroup.label}' và '{group.label}'). Dùng group đầu tiên tìm được.");
                        continue;
                    }

                    lookup[variant.block] = group;
                }
            }

            return lookup;
        }

        private static MapBlockDataSO FindFirstVariantForTheme(BlockConversionGroup group, ThemeBlockPaletteSO theme)
        {
            foreach (var variant in group.variants)
            {
                if (variant?.theme == theme && variant.block != null)
                    return variant.block;
            }
            return null;
        }

        private void ClearLayoutPlacements()
        {
            if (_mapLayout == null) return;
            Undo.RecordObject(_mapLayout, "Clear layout placements");
            _mapLayout.placements.Clear();
            EditorUtility.SetDirty(_mapLayout);
        }

        private void DrawNudgeTools()
        {
            GUILayout.Space(8);
            EditorGUILayout.LabelField("Visual Nudge", EditorStyles.boldLabel);
            _nudgeStep = Mathf.Clamp(EditorGUILayout.FloatField("Nudge Step", _nudgeStep), 0.001f, 1f);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Pick From Scene"))
                PickSelectedTerrainFromScene();
            if (GUILayout.Button("Clear Selection"))
                _hasSelectedTerrainCell = false;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.LabelField("Selected Cell", _hasSelectedTerrainCell ? $"{_selectedTerrainCell.x}, {_selectedTerrainCell.y}" : "(none)");

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("←")) NudgeSelectedTerrainIso(-_nudgeStep, 0f);
            if (GUILayout.Button("→")) NudgeSelectedTerrainIso(_nudgeStep, 0f);
            if (GUILayout.Button("↑")) NudgeSelectedTerrainIso(0f, _nudgeStep);
            if (GUILayout.Button("↓")) NudgeSelectedTerrainIso(0f, -_nudgeStep);
            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button("Reset Nudge To Zero"))
                ResetSelectedTerrainNudge();
        }

        private void PickSelectedTerrainFromScene()
        {
            if (Selection.activeGameObject == null) return;
            var marker = Selection.activeGameObject.GetComponentInParent<TerrainCellMarker>();
            if (marker == null) return;
            _selectedTerrainCell = marker.cell;
            _terrainLayerSlot = (TerrainLayerSlot)Mathf.Clamp(marker.layerSlot, 0, 4);
            _hasSelectedTerrainCell = true;
        }

        private void NudgeSelectedTerrainIso(float axisX, float axisY)
        {
            if (!_hasSelectedTerrainCell || _mapLayout == null) return;
            var placement = FindPlacement(_selectedTerrainCell);
            if (placement == null) return;
            var delta = GetIsoNudgeDelta(axisX, axisY);

            Undo.RecordObject(_mapLayout, "Nudge terrain visual");
            placement.extraOffset += delta;
            EditorUtility.SetDirty(_mapLayout);

            var key = BuildTerrainKey(_selectedTerrainCell, (int)_terrainLayerSlot);
            if (_terrainInstances.TryGetValue(key, out var go) && go != null)
                go.transform.position = GetTerrainPlacementWorld(placement);
        }

        private void ResetSelectedTerrainNudge()
        {
            if (!_hasSelectedTerrainCell || _mapLayout == null) return;
            var placement = FindPlacement(_selectedTerrainCell);
            if (placement == null) return;

            Undo.RecordObject(_mapLayout, "Reset terrain visual nudge");
            placement.extraOffset = Vector2.zero;
            EditorUtility.SetDirty(_mapLayout);

            var key = BuildTerrainKey(_selectedTerrainCell, (int)_terrainLayerSlot);
            if (_terrainInstances.TryGetValue(key, out var go) && go != null)
                go.transform.position = GetTerrainPlacementWorld(placement);
        }

        private void ResetSelectedBlockOffset()
        {
            if (_selectedBlock == null) return;
            Undo.RecordObject(_selectedBlock, "Reset block visual offset");
            _selectedBlock.visualOffset = Vector2.zero;
            EditorUtility.SetDirty(_selectedBlock);
            RebuildTerrainFromLayout();
            SceneView.RepaintAll();
        }

        private void BakeSelectedNudgeToBlock()
        {
            if (!_hasSelectedTerrainCell || _mapLayout == null) return;
            var placement = FindPlacement(_selectedTerrainCell);
            if (placement == null || placement.blockData == null) return;

            Undo.RecordObject(placement.blockData, "Bake terrain nudge to block");
            Undo.RecordObject(_mapLayout, "Reset baked terrain nudge");
            placement.blockData.visualOffset += placement.extraOffset;
            placement.extraOffset = Vector2.zero;
            EditorUtility.SetDirty(placement.blockData);
            EditorUtility.SetDirty(_mapLayout);

            _selectedBlock = placement.blockData;
            RebuildTerrainFromLayout();
            SceneView.RepaintAll();
        }

        private MapBlockPlacement FindPlacement(Vector2Int cell)
        {
            if (_mapLayout == null || _mapLayout.placements == null) return null;
            for (var i = 0; i < _mapLayout.placements.Count; i++)
            {
                var p = _mapLayout.placements[i];
                if (p == null) continue;
                if (p.cell == cell && p.layerSlot == (int)_terrainLayerSlot) return p;
            }
            return null;
        }

        private TerrainCellMarker PickTerrainMarkerAtMouse(Vector2 mousePos)
        {
            var go = HandleUtility.PickGameObject(mousePos, false);
            if (go == null) return null;
            return go.GetComponentInParent<TerrainCellMarker>();
        }

        private void AddEntityToNode(string nodeId)
        {
            var cfg = GetOrCreateNodeSpawn(nodeId);
            Undo.RecordObject(_levelConfig, "Add entity to node");

            if (cfg.entities == null) cfg.entities = new List<EntityEntry>();
            if (cfg.offsets == null) cfg.offsets = new List<Vector2>();
            if (cfg.entities.Count >= 3)
            {
                Debug.LogWarning($"[LevelAuthoring] Node {nodeId} đã đủ 3 entity.");
                return;
            }

            cfg.faceRight = _faceRight;
            var entry = new EntityEntry
            {
                data = _selectedEntityData,
                powerOverride = _powerOverride,
                useItemTypeOverride = _useItemTypeOverride,
                itemTypeOverride = _itemTypeOverride,
                requireRewardedAd = _requireRewardedAd
            };
            cfg.entities.Add(entry);
            cfg.offsets.Add(Vector2.zero);
            _selectedNodeId = nodeId;
            EditorUtility.SetDirty(_levelConfig);
        }

        private void AddEmptyEntityToNode(string nodeId)
        {
            EnsureEntityCatalog();

            var cfg = GetOrCreateNodeSpawn(nodeId);
            Undo.RecordObject(_levelConfig, "Add entity to node");

            if (cfg.entities == null) cfg.entities = new List<EntityEntry>();
            if (cfg.offsets == null) cfg.offsets = new List<Vector2>();
            if (cfg.entities.Count >= 3)
            {
                Debug.LogWarning($"[LevelAuthoring] Node {nodeId} đã đủ 3 entity.");
                return;
            }

            cfg.entities.Add(new EntityEntry
            {
                data = _entityCatalog.Count > 0 ? _entityCatalog[0] : null,
                powerOverride = -1
            });
            cfg.offsets.Add(Vector2.zero);
            _selectedNodeId = nodeId;
            EditorUtility.SetDirty(_levelConfig);
        }

        private void ClearNodeSpawn(string nodeId)
        {
            if (_levelConfig == null || _levelConfig.spawnConfigs == null) return;
            Undo.RecordObject(_levelConfig, "Clear node spawn");
            _levelConfig.spawnConfigs.RemoveAll(x => x.nodeId == nodeId);
            if (_selectedNodeId == nodeId) _selectedNodeId = nodeId;
            EditorUtility.SetDirty(_levelConfig);
        }

        private NodeSpawnConfig GetOrCreateNodeSpawn(string nodeId)
        {
            _levelConfig.spawnConfigs ??= new List<NodeSpawnConfig>();
            var cfg = _levelConfig.spawnConfigs.Find(x => x.nodeId == nodeId);
            if (cfg != null) return cfg;

            cfg = new NodeSpawnConfig
            {
                nodeId = nodeId,
                entities = new List<EntityEntry>(),
                offsets = new List<Vector2>()
            };
            _levelConfig.spawnConfigs.Add(cfg);
            return cfg;
        }

        private NodeSpawnConfig FindNodeSpawn(string nodeId)
        {
            if (_levelConfig == null || _levelConfig.spawnConfigs == null || string.IsNullOrEmpty(nodeId))
                return null;

            return _levelConfig.spawnConfigs.Find(x => x.nodeId == nodeId);
        }

        private void RemoveEmptyNodeSpawn(NodeSpawnConfig cfg)
        {
            if (_levelConfig == null || _levelConfig.spawnConfigs == null || cfg == null) return;
            if (cfg.entities != null && cfg.entities.Count > 0) return;
            _levelConfig.spawnConfigs.Remove(cfg);
        }

        private void EnsureEntityCatalog()
        {
            if (_entityCatalogLoaded) return;
            _entityCatalogLoaded = true;
            _entityCatalog.Clear();

            AddEntityAssetsToCatalog("t:EnemyDataSO");
            AddEntityAssetsToCatalog("t:BossEntityDataSO");
            AddEntityAssetsToCatalog("t:ItemDataSO");
            AddEntityAssetsToCatalog("t:PrincessDataSO");
            AddEntityAssetsToCatalog("t:CoinEntityDataSO");
            AddEntityAssetsToCatalog("t:EndRoomDataSO");
            AddEntityAssetsToCatalog("t:RewardRoomDataSO");
            AddEntityAssetsToCatalog("t:EntityDataSO");

            _entityCatalog.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            if (_selectedEntityData == null && _entityCatalog.Count > 0)
                _selectedEntityData = _entityCatalog[0];
        }

        private void AddEntityAssetsToCatalog(string filter)
        {
            var guids = AssetDatabase.FindAssets(filter);
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var data = AssetDatabase.LoadAssetAtPath<EntityDataSO>(path);
                if (data == null || _entityCatalog.Contains(data)) continue;
                _entityCatalog.Add(data);
            }
        }

        private MapNode PickNodeAtMouse(Vector2 mousePos)
        {
            var go = HandleUtility.PickGameObject(mousePos, false);
            if (go == null) return null;
            return go.GetComponentInParent<MapNode>();
        }

        private void QuickValidate()
        {
            var errors = new List<string>();
            if (_levelConfig == null)
            {
                Debug.LogError("LevelConfig is null.");
                return;
            }

            if (_levelConfig.mapGraphSO == null) errors.Add("Missing mapGraphSO.");
            if (string.IsNullOrEmpty(_levelConfig.playerStartNodeId)) errors.Add("Missing playerStartNodeId.");
            if (_levelConfig.playerStartPower < 1) errors.Add("playerStartPower must be >= 1.");

            if (_levelConfig.spawnConfigs != null)
            {
                foreach (var cfg in _levelConfig.spawnConfigs)
                {
                    if (string.IsNullOrEmpty(cfg.nodeId))
                        errors.Add("Spawn config has empty nodeId.");
                    if (cfg.entities == null || cfg.entities.Count == 0)
                        errors.Add($"Node {cfg.nodeId}: no entities.");

                    if (cfg.offsets.Count > 1)
                    {
                        HashSet<Vector2> checkedOffsets = new HashSet<Vector2>();

                        foreach (var offset in cfg.offsets)
                        {
                            if (!checkedOffsets.Add(offset))
                            {
                                errors.Add($"Có offset bị trùng {offset}, {cfg.nodeId}");
                                break;
                            }
                        }
                    }

                    if (cfg.entities == null || cfg.entities.Count == 0) continue;

                    foreach (var entry in cfg.entities)
                    {
                        if (entry?.data is not ItemDataSO itemData) continue;

                        if (itemData.itemType == ItemType.DeBuff || itemData.itemType == ItemType.Buff || itemData.itemType == ItemType.Multiplier)
                        {
                            if (entry.useItemTypeOverride && entry.powerOverride < 0)
                            {
                                Debug.LogWarning($"[Node {cfg.nodeId}]: Power Override < 0 => Auto Set > 0");
                                entry.powerOverride = Mathf.Abs(entry.powerOverride);
                                EditorUtility.SetDirty(_levelConfig);
                            }
                        }
                    }
                }
            }

            if (_levelConfig.spawnConfigs != null)
            {
                var levelType = _levelConfig.levelType;
                var spawnConfigs = _levelConfig.spawnConfigs;

                if (levelType == LevelType.Normal)
                {
                    bool hasEndRoom = spawnConfigs.Exists(c =>
                        c.entities.Exists((e => e?.data is EndRoomDataSO)));

                    if (!hasEndRoom)
                    {
                        errors.Add("Normal level nhưng không có EndRoomDataSO!");
                    }
                }

                if (levelType == LevelType.SaveTheGirl)
                {
                    bool hasPrincess = spawnConfigs.Exists(c =>
                        c.entities.Exists(e => e?.data is PrincessDataSO));
                    if (!hasPrincess)
                    {
                        errors.Add($"SaveTheGirl nhưng không có PrincessDataSO!");
                    }
                }

                if (levelType == LevelType.Boss)
                {
                    bool hasBoss = spawnConfigs.Exists(c =>
                        c.entities.Exists(e => e?.data is BossEntityDataSO));
                    if (!hasBoss)
                    {
                        errors.Add($"Boss level nhưng không có BossEntityDataSO!");
                    }
                }
            }

            if (errors.Count == 0)
                Debug.Log("[LevelAuthoring] Quick validate passed.");
            else
                Debug.LogError("[LevelAuthoring] Validate errors:\n- " + string.Join("\n- ", errors));
        }

        private void DrawSelectedNodeSpawnEditor()
        {
            if (_levelConfig == null || string.IsNullOrEmpty(_selectedNodeId))
            {
                EditorGUILayout.HelpBox("Click một node trong Scene để chỉnh spawn.", MessageType.None);
                return;
            }

            var cfg = GetOrCreateNodeSpawn(_selectedNodeId);
            cfg.faceRight = EditorGUILayout.Toggle("Node Face Right", cfg.faceRight);

            if (cfg.entities == null) cfg.entities = new List<EntityEntry>();
            if (cfg.offsets == null) cfg.offsets = new List<Vector2>();
            while (cfg.offsets.Count < cfg.entities.Count) cfg.offsets.Add(Vector2.zero);

            for (var i = 0; i < cfg.entities.Count; i++)
            {
                var entry = cfg.entities[i] ?? (cfg.entities[i] = new EntityEntry());
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"Entity {i + 1}", EditorStyles.boldLabel);
                if (GUILayout.Button("Remove", GUILayout.Width(70)))
                {
                    Undo.RecordObject(_levelConfig, "Remove entity from node");
                    cfg.entities.RemoveAt(i);
                    if (i < cfg.offsets.Count) cfg.offsets.RemoveAt(i);
                    EditorUtility.SetDirty(_levelConfig);
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                    break;
                }
                EditorGUILayout.EndHorizontal();

                entry.data = (EntityDataSO)EditorGUILayout.ObjectField("Data", entry.data, typeof(EntityDataSO), false);

                if (entry.data is EnemyDataSO or BossEntityDataSO or ItemDataSO or CoinEntityDataSO)
                    entry.powerOverride = EditorGUILayout.IntField(GetOverrideLabel(entry.data), entry.powerOverride);

                entry.useItemTypeOverride = EditorGUILayout.Toggle("Use ItemType Override", entry.useItemTypeOverride);
                if (entry.useItemTypeOverride)
                    entry.itemTypeOverride = (ItemType)EditorGUILayout.EnumPopup("ItemType", entry.itemTypeOverride);
                if (CanRequireRewardedAd(entry.data))
                    entry.requireRewardedAd = EditorGUILayout.Toggle("Require Rewarded Ad", entry.requireRewardedAd);
                else
                    entry.requireRewardedAd = false;
                cfg.offsets[i] = EditorGUILayout.Vector2Field("Offset", cfg.offsets[i]);
                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginDisabledGroup(cfg.entities.Count >= 3 || _selectedEntityData == null);
            if (GUILayout.Button("Add Selected Entity"))
            {
                Undo.RecordObject(_levelConfig, "Add selected entity to node");
                cfg.entities.Add(new EntityEntry
                {
                    data = _selectedEntityData,
                    powerOverride = _powerOverride,
                    useItemTypeOverride = _useItemTypeOverride,
                    itemTypeOverride = _itemTypeOverride,
                    requireRewardedAd = _requireRewardedAd
                });
                cfg.offsets.Add(Vector2.zero);
                EditorUtility.SetDirty(_levelConfig);
            }
            EditorGUI.EndDisabledGroup();
            if (GUILayout.Button("Clear Node Spawn"))
            {
                ClearNodeSpawn(_selectedNodeId);
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawSelectedNodeSpawnEditorV2()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Entities In Selected Node", EditorStyles.boldLabel);

            if (_levelConfig == null || string.IsNullOrEmpty(_selectedNodeId))
            {
                EditorGUILayout.HelpBox("Select a Node Id first.", MessageType.None);
                EditorGUILayout.EndVertical();
                return;
            }

            var cfg = FindNodeSpawn(_selectedNodeId);
            if (cfg == null || cfg.entities == null || cfg.entities.Count == 0)
            {
                EditorGUILayout.HelpBox($"Node '{_selectedNodeId}' has no entities.", MessageType.None);
                EditorGUILayout.EndVertical();
                return;
            }

            if (cfg.offsets == null) cfg.offsets = new List<Vector2>();
            while (cfg.offsets.Count < cfg.entities.Count) cfg.offsets.Add(Vector2.zero);

            bool nextFaceRight;
            if (NodeHasTeleportGate(cfg))
            {
                var index = cfg.faceRight ? 1 : 0;
                var nextIndex = GUILayout.Toolbar(index, new[] { "Horizontal", "Vertical" });
                nextFaceRight = nextIndex == 1;
            }
            else
            {
                nextFaceRight = EditorGUILayout.Toggle("NodeFaceRight", cfg.faceRight);
            }

            if (nextFaceRight != cfg.faceRight)
            {
                Undo.RecordObject(_levelConfig, "Edit node face direction");
                cfg.faceRight = nextFaceRight;
                EditorUtility.SetDirty(_levelConfig);
            }

            _nodeEntityScroll = EditorGUILayout.BeginScrollView(_nodeEntityScroll, GUILayout.MinHeight(130), GUILayout.MaxHeight(280));
            for (var i = 0; i < cfg.entities.Count; i++)
            {
                var entry = cfg.entities[i] ?? (cfg.entities[i] = new EntityEntry());
                EditorGUILayout.BeginVertical("box");
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField($"Entity {i + 1}", EditorStyles.boldLabel);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("Remove", GUILayout.Width(76)))
                    {
                        Undo.RecordObject(_levelConfig, "Remove entity from node");
                        cfg.entities.RemoveAt(i);
                        if (i < cfg.offsets.Count) cfg.offsets.RemoveAt(i);
                        RemoveEmptyNodeSpawn(cfg);
                        EditorUtility.SetDirty(_levelConfig);
                        EditorGUILayout.EndVertical();
                        break;
                    }
                }

                var nextData = entry.data;
                var nextPowerOverride = entry.powerOverride;
                var nextUseItemTypeOverride = entry.useItemTypeOverride;
                var nextItemTypeOverride = entry.itemTypeOverride;
                var nextRequireRewardedAd = entry.requireRewardedAd;
                var nextOffset = cfg.offsets[i];
                var nextTeleportPairId = entry.teleportPairId;
                var nextTeleportOffset = entry.teleportOffset;
                var nextLeverTriggerId = entry.leverTriggerId;
                var nextStopOffset = entry.stopOffsetOverride;
                var nextExplosionRadiusOverride = entry.explosionRadiusOverride;
                var nextRangeAttackDamageOverride = entry.rangeAttackDamageOverride;

                DrawGroupedEntityMenu("Entity", entry.data, picked =>
                {
                    Undo.RecordObject(_levelConfig, "Edit node entity");
                    entry.data = picked;
                    EditorUtility.SetDirty(_levelConfig);
                    Repaint();
                });

                if (nextData is EnemyDataSO or BossEntityDataSO or ItemDataSO or CoinEntityDataSO)
                {
                    nextPowerOverride = EditorGUILayout.IntField(GetOverrideLabel(nextData), nextPowerOverride);
                }

                nextStopOffset = EditorGUILayout.FloatField("Stop Offset Override", nextStopOffset);

                if (nextData is ItemDataSO)
                {
                    nextUseItemTypeOverride = EditorGUILayout.Toggle("Use ItemType Override", nextUseItemTypeOverride);
                    if (nextUseItemTypeOverride)
                        nextItemTypeOverride = (ItemType)EditorGUILayout.EnumPopup("ItemType", nextItemTypeOverride);
                }
                else
                {
                    nextUseItemTypeOverride = false;
                }

                if (nextData is TeleportGateDataSO)
                {
                    nextTeleportPairId = EditorGUILayout.IntField("Pair Id Override (-1 = mặc định SO)", nextTeleportPairId);
                    nextTeleportOffset = EditorGUILayout.Vector2Field("Teleport Offset", nextTeleportOffset);
                }

                if (nextData is LeverDataSO)
                {
                    nextLeverTriggerId = EditorGUILayout.IntField("Lever Trigger Id", nextLeverTriggerId);
                }

                if (nextData is BomberDataSO)
                {
                    nextExplosionRadiusOverride = EditorGUILayout.FloatField(
                    "Explosion Radius Override (-1 = default)", nextExplosionRadiusOverride);
                }

                if(nextData is RangeEnemyDataSO)
                {
                    nextRangeAttackDamageOverride = EditorGUILayout.IntField(
                        "Range Attack Damage Override (-1 = default)", nextRangeAttackDamageOverride);
                }

                if (nextData is DoorDataSO)
                {
                    DrawRequiredTriggerIdsEditor(entry);
                }

                if (nextData is RewardRoomDataSO)
                    DrawRewardRoomContentOverrideEditor(entry);

                if (CanRequireRewardedAd(nextData))
                {
                    nextRequireRewardedAd = EditorGUILayout.Toggle("Require Rewarded Ad", nextRequireRewardedAd);
                }
                else
                {
                    nextRequireRewardedAd = false;
                }
                nextOffset = EditorGUILayout.Vector2Field("Offset", nextOffset);
                if (nextData is EndRoomDataSO endRoomData)
                {
                    EditorGUILayout.LabelField("Coin Reward", endRoomData.GetTotalCoinReward().ToString(), EditorStyles.miniLabel);
                }
                else if (nextData is TeleportGateDataSO gateDataForLabel)
                {
                    var effectivePairId = nextTeleportPairId >= 0 ? nextTeleportPairId : gateDataForLabel.teleportPairId;
                    EditorGUILayout.LabelField("Teleport Pair Id", nextTeleportPairId.ToString(), EditorStyles.miniLabel);
                }
                else if (nextData is LeverDataSO leverDataForLabel)
                {
                    EditorGUILayout.LabelField("Lever Trigger Id", nextLeverTriggerId.ToString(), EditorStyles.miniLabel);
                }
                else if (nextData is RewardRoomDataSO rewardRoomDataForLabel)
                {
                    var previewLabel = entry.overrideRewardRoomContent
                        ? $"Override: {entry.rewardRoomContentModeOverride}"
                        : rewardRoomDataForLabel.GetPreviewPowerLabel();
                    EditorGUILayout.LabelField("Reward Room", previewLabel, EditorStyles.miniLabel);
                }
                else
                {
                    EditorGUILayout.LabelField("Effective Power", entry.GetEffectivePower().ToString(), EditorStyles.miniLabel);
                }

                if (nextData is BomberDataSO)
                {
                    EditorGUILayout.LabelField("Effective Explosion Radius", entry.GetEffectiveExplosionRadius().ToString("0.##"), EditorStyles.miniLabel);
                }
                else if (nextData is DoorDataSO)
                {
                    var ids = entry.GetEffectiveRequiredTriggerIds();
                    var label = ids.Count == 0 ? "(chưa set — Door sẽ không bao giờ mở!)" : string.Join(", ", ids);
                    EditorGUILayout.LabelField("Required Trigger Ids", label, EditorStyles.miniLabel);
                }

                if (nextData != entry.data ||
                    nextPowerOverride != entry.powerOverride ||
                    nextUseItemTypeOverride != entry.useItemTypeOverride ||
                    nextItemTypeOverride != entry.itemTypeOverride ||
                    !Mathf.Approximately(nextStopOffset, entry.stopOffsetOverride) ||
                    nextRequireRewardedAd != entry.requireRewardedAd ||
                    nextTeleportPairId != entry.teleportPairId ||
                    nextTeleportOffset != entry.teleportOffset ||
                    nextLeverTriggerId != entry.leverTriggerId ||
                    !Mathf.Approximately(nextExplosionRadiusOverride, entry.explosionRadiusOverride) ||
                    !Mathf.Approximately(nextRangeAttackDamageOverride, entry.rangeAttackDamageOverride) ||
                    nextOffset != cfg.offsets[i])
                {
                    Undo.RecordObject(_levelConfig, "Edit node entity");
                    entry.data = nextData;
                    entry.powerOverride = nextPowerOverride;
                    entry.stopOffsetOverride = nextStopOffset;
                    entry.useItemTypeOverride = nextUseItemTypeOverride;
                    entry.itemTypeOverride = nextItemTypeOverride;
                    entry.requireRewardedAd = nextRequireRewardedAd;
                    entry.teleportPairId = nextTeleportPairId;
                    entry.teleportOffset = nextTeleportOffset;
                    entry.leverTriggerId = nextLeverTriggerId;
                    entry.explosionRadiusOverride = nextExplosionRadiusOverride;
                    entry.rangeAttackDamageOverride = nextRangeAttackDamageOverride;
                    cfg.offsets[i] = nextOffset;
                    EditorUtility.SetDirty(_levelConfig);
                }
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndScrollView();

            EditorGUILayout.LabelField("Total Power", cfg.GetEffectivePower().ToString(), EditorStyles.boldLabel);
            EditorGUILayout.EndVertical();
        }

        private static bool NodeHasTeleportGate(NodeSpawnConfig cfg)
        {
            return cfg?.entities != null && cfg.entities.Exists(e => e?.data is TeleportGateDataSO);
        }

        private void DrawSelectedNodeTeleportOffsetHandles()
        {
            if (_levelConfig == null || string.IsNullOrEmpty(_selectedNodeId)) return;

            var cfg = FindNodeSpawn(_selectedNodeId);
            if (cfg?.entities == null || cfg.entities.Count == 0) return;
            if (!NodeHasTeleportGate(cfg)) return;

            var node = FindNodeById(_selectedNodeId);
            if (node == null) return;

            var nodePos = node.transform.position;

            for (var i = 0; i < cfg.entities.Count; i++)
            {
                var entry = cfg.entities[i];
                if (entry?.data is not TeleportGateDataSO) continue;

                var offset = entry.teleportOffset;
                var current = nodePos + new Vector3(offset.x, offset.y, 0f);
                var hSize = HandleUtility.GetHandleSize(current) * 0.15f;

                Handles.color = new Color(1f, 0.55f, 0.1f, 1f);
                EditorGUI.BeginChangeCheck();
                var newPos = Handles.FreeMoveHandle(current, hSize, Vector3.zero, Handles.SphereHandleCap);

                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(_levelConfig, "Move Teleport Offset");
                    entry.teleportOffset = new Vector2(newPos.x - nodePos.x, newPos.y - nodePos.y);
                    EditorUtility.SetDirty(_levelConfig);
                    Repaint();
                }

                Handles.Label(current + Vector3.up * (hSize * 1.6f), $"Teleport Offset [{i}]",
                    new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = new Color(1f, 0.7f, 0.3f) } });

                Handles.color = Color.white;
            }
        }

        private void DrawRequiredTriggerIdsEditor(EntityEntry entry)
        {
            entry.requiredTriggerIds ??= new List<int>();

            EditorGUILayout.LabelField("Required Trigger Ids (AND — cần đủ hết)", EditorStyles.miniBoldLabel);

            var availableIds = GetAvailableLeverIds();
            var removeIndex = -1;

            for (var i = 0; i < entry.requiredTriggerIds.Count; i++)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    var currentId = entry.requiredTriggerIds[i];
                    var nextId = currentId;

                    if (availableIds.Count > 0)
                    {
                        var idx = Mathf.Max(0, availableIds.IndexOf(currentId));
                        var names = availableIds.ConvertAll(x => x.ToString()).ToArray();
                        var nextIdx = EditorGUILayout.Popup($"[{i}]", idx, names);
                        nextId = availableIds[Mathf.Clamp(nextIdx, 0, availableIds.Count - 1)];
                    }
                    else
                    {
                        nextId = EditorGUILayout.IntField($"[{i}]", currentId);
                    }

                    if (nextId != currentId)
                    {
                        Undo.RecordObject(_levelConfig, "Edit door required trigger id");
                        entry.requiredTriggerIds[i] = nextId;
                        EditorUtility.SetDirty(_levelConfig);
                    }

                    if (GUILayout.Button("X", GUILayout.Width(24)))
                        removeIndex = i;
                }
            }

            if (removeIndex >= 0)
            {
                Undo.RecordObject(_levelConfig, "Remove door required trigger id");
                entry.requiredTriggerIds.RemoveAt(removeIndex);
                EditorUtility.SetDirty(_levelConfig);
            }

            if (GUILayout.Button("+ Add Trigger Id"))
            {
                Undo.RecordObject(_levelConfig, "Add door required trigger id");
                entry.requiredTriggerIds.Add(availableIds.Count > 0 ? availableIds[0] : 0);
                EditorUtility.SetDirty(_levelConfig);
            }

            if (availableIds.Count == 0)
                EditorGUILayout.HelpBox("Chưa có Lever nào trong Level Config — đặt Lever trước khi gán Door.", MessageType.Warning);
        }

        private Vector3 CellToWorld(Vector2Int cell)
        {
            var (cw, ch) = GetGridSize();
            var halfW = cw * 0.5f;
            var halfH = ch * 0.5f;
            return new Vector3((cell.x - cell.y) * halfW, (cell.x + cell.y) * halfH, 0f);
        }

        private Vector3 GetTerrainPlacementWorld(MapBlockPlacement placement)
        {
            var basePos = CellToWorld(placement.cell);
            var block = placement.blockData;
            if (block == null)
                return basePos;
            if (block.sprite == null)
            {
                var offset = (block.visualOffset + placement.extraOffset) * _mapScale;
                return basePos + new Vector3(offset.x, offset.y, 0f);
            }

            var sprite = block.sprite;
            var spriteSize = sprite.bounds.size;
            var anchorNorm = new Vector2(Mathf.Clamp01(block.anchorOffset.x), Mathf.Clamp01(block.anchorOffset.y));
            var pivotNorm = new Vector2(
                sprite.rect.width > 0f ? sprite.pivot.x / sprite.rect.width : 0.5f,
                sprite.rect.height > 0f ? sprite.pivot.y / sprite.rect.height : 0.5f);
            var pivotToAnchor = new Vector3(
                (pivotNorm.x - anchorNorm.x) * spriteSize.x,
                (pivotNorm.y - anchorNorm.y) * spriteSize.y,
                0f) * _mapScale;

            var extra = placement.extraOffset;
            var visual = (block.visualOffset + extra) * _mapScale;
            return basePos + pivotToAnchor + new Vector3(visual.x, visual.y, 0f);
        }

        private Vector2Int WorldToCell(Vector3 world)
        {
            var (cw, ch) = GetGridSize();
            var halfW = cw * 0.5f;
            var halfH = ch * 0.5f;
            if (halfW <= 0.0001f || halfH <= 0.0001f) return Vector2Int.zero;

            var sx = world.x / halfW;
            var sy = world.y / halfH;
            var x = Mathf.RoundToInt((sx + sy) * 0.5f);
            var y = Mathf.RoundToInt((sy - sx) * 0.5f);
            return new Vector2Int(x, y);
        }

        private Vector2 GetIsoNudgeDelta(float axisX, float axisY)
        {
            var origin = CellToWorld(Vector2Int.zero);
            var axisWorldX = (CellToWorld(new Vector2Int(1, 0)) - origin).normalized;
            var axisWorldY = (CellToWorld(new Vector2Int(0, 1)) - origin).normalized;
            var delta3 = axisWorldX * axisX + axisWorldY * axisY;
            return new Vector2(delta3.x, delta3.y);
        }

        private static bool TryHitMapPlane(Ray ray, out Vector3 hit)
        {
            var plane = new Plane(Vector3.forward, Vector3.zero);
            if (plane.Raycast(ray, out var distance))
            {
                hit = ray.GetPoint(distance);
                return true;
            }

            hit = default;
            return false;
        }

        private void DrawSceneNodeOverlays()
        {
            if (!_showSceneNodeLabels) return;
            var nodes = Object.FindObjectsByType<MapNode>(FindObjectsSortMode.None);
            Handles.color = new Color(0.95f, 0.95f, 0.95f, 1f);
            foreach (var node in nodes)
            {
                if (node == null) continue;
                var cfg = _levelConfig?.spawnConfigs?.Find(x => x.nodeId == node.NodeId);
                var count = cfg?.entities?.Count ?? 0;
                var total = cfg?.GetEffectivePower() ?? 0;
                Handles.Label(node.transform.position + Vector3.up * 0.28f, $"{node.NodeId}\nE:{count} P:{total}");
            }
        }

        private void DrawPlayerSpawnOverlay()
        {
            if (_levelConfig == null || string.IsNullOrEmpty(_levelConfig.playerStartNodeId)) return;
            var node = FindNodeById(_levelConfig.playerStartNodeId);
            if (node == null) return;

            Handles.color = new Color(0.2f, 1f, 0.2f, 0.9f);
            Handles.DrawWireDisc(node.transform.position, Vector3.forward, 0.24f);
            Handles.Label(node.transform.position + Vector3.up * 0.48f, $"PLAYER START\nP:{_levelConfig.playerStartPower}");
        }

        private void EnsureThemePaletteCatalog()
        {
            if (_themePaletteCatalogLoaded) return;
            _themePaletteCatalogLoaded = true;
            _themePaletteCatalog.Clear();

            var guids = AssetDatabase.FindAssets("t:ThemeBlockPaletteSO");
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var theme = AssetDatabase.LoadAssetAtPath<ThemeBlockPaletteSO>(path);
                if (theme == null || _themePaletteCatalog.Contains(theme)) continue;
                _themePaletteCatalog.Add(theme);
            }
            _themePaletteCatalog.Sort((a, b) => string.CompareOrdinal(a.themeId, b.themeId));
        }

        private void DrawThemePaletteMenu(string label, ThemeBlockPaletteSO current, System.Action<ThemeBlockPaletteSO> onSelected)
        {
            EnsureThemePaletteCatalog();

            if (_themePaletteCatalog.Count == 0)
            {
                EditorGUILayout.Popup(label, 0, new[] { "No ThemeBlockPaletteSO found" });
                return;
            }

            var rect = EditorGUILayout.GetControlRect();
            var fieldRect = EditorGUI.PrefixLabel(rect, new GUIContent(label));
            var buttonLabel = current != null ? current.themeId : "(None)";

            if (GUI.Button(fieldRect, buttonLabel, EditorStyles.popup))
            {
                var menu = new GenericMenu();
                foreach (var theme in _themePaletteCatalog)
                {
                    if (theme == null) continue;
                    var target = theme;
                    menu.AddItem(new GUIContent(theme.themeId), theme == current, () => onSelected(target));
                }
                menu.ShowAsContext();
            }
        }

        private static MapNode FindNodeById(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) return null;
            var nodes = Object.FindObjectsByType<MapNode>(FindObjectsSortMode.None);
            foreach (var node in nodes)
                if (node != null && node.NodeId == nodeId)
                    return node;
            return null;
        }

        private static List<string> GetSceneNodeIds()
        {
            var nodes = Object.FindObjectsByType<MapNode>(FindObjectsSortMode.None);
            var ids = new List<string>();
            foreach (var node in nodes)
            {
                if (node == null || string.IsNullOrEmpty(node.NodeId)) continue;
                ids.Add(node.NodeId);
            }
            ids.Sort();
            return ids;
        }

        private List<string> GetEditableNodeIds()
        {
            var ids = GetSceneNodeIds();

            if (_levelConfig != null)
            {
                if (!string.IsNullOrEmpty(_levelConfig.playerStartNodeId) &&
                    !ids.Contains(_levelConfig.playerStartNodeId))
                    ids.Add(_levelConfig.playerStartNodeId);

                if (_levelConfig.spawnConfigs != null)
                {
                    foreach (var cfg in _levelConfig.spawnConfigs)
                    {
                        if (cfg == null || string.IsNullOrEmpty(cfg.nodeId) || ids.Contains(cfg.nodeId))
                            continue;
                        ids.Add(cfg.nodeId);
                    }
                }
            }

            ids.Sort();
            return ids;
        }

        private static void DrawSortingLayerPopup(ref string currentName)
        {
            var layers = SortingLayer.layers;
            if (layers == null || layers.Length == 0)
            {
                currentName = "Default";
                return;
            }

            var names = new string[layers.Length];
            var selected = 0;
            for (var i = 0; i < layers.Length; i++)
            {
                names[i] = layers[i].name;
                if (names[i] == currentName) selected = i;
            }

            var next = EditorGUILayout.Popup("Sorting Layer", selected, names);
            currentName = names[Mathf.Clamp(next, 0, names.Length - 1)];
        }

        private (float cellWidth, float cellHeight) GetGridSize()
        {
            var scale = Mathf.Max(0.1f, _mapScale);
            if (_useCustomGridSize)
                return (_customCellWidth * scale, _customCellHeight * scale);
            if (_mapLayout != null)
                return (_mapLayout.cellWidth * scale, _mapLayout.cellHeight * scale);
            return (1f * scale, 0.5f * scale);
        }

        private int ComputeTerrainSortingOrder(Vector2Int cell) => ComputeTerrainSortingOrder(cell, (int)_terrainLayerSlot);

        private int ComputeTerrainSortingOrder(Vector2Int cell, int layerSlot)
        {
            // Row+col tie-break để tránh 2 cell khác nhau nhưng cùng (x+y) bị trùng sortingOrder
            // (bug cũ). Layer base giãn rộng (6000) để chứa đủ range tie-break kể cả map lớn nhất.
            const int layerBaseStart = 1000;
            const int layerBaseStep = 6000;
            var layerBase = layerBaseStart + layerSlot * layerBaseStep;
            var combined = (cell.x + cell.y) * 10 + (cell.x - cell.y) * 2;

            return _terrainSortMode switch
            {
                TerrainSortMode.TopLeft => layerBase + _terrainSortingOrder - combined,
                _ => layerBase + _terrainSortingOrder + combined // BottomRight, ChunkLike, Manual
            };
        }

        private static string BuildTerrainKey(Vector2Int cell, int layerSlot) => $"{cell.x}:{cell.y}:{layerSlot}";

        private void UpdateHoverCell()
        {
            _hasHoverCell = false;
            if (_mapLayout == null) return;
            var e = Event.current;
            if (e == null) return;
            var ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            if (!TryHitMapPlane(ray, out var world)) return;
            var cell = WorldToCell(world);
            if (_restrictToBounds && !_mapLayout.paintBounds.Contains(cell)) return;
            _hoverCell = cell;
            _hasHoverCell = true;
        }

        private void DrawGridOverlay()
        {
            if (!_showGrid || _mapLayout == null) return;
            var b = _mapLayout.paintBounds;
            if (b.width <= 0 || b.height <= 0) return;

            var minX = b.xMin - _gridPadding;
            var maxX = b.xMax - 1 + _gridPadding;
            var minY = b.yMin - _gridPadding;
            var maxY = b.yMax - 1 + _gridPadding;

            Handles.color = new Color(0.35f, 0.8f, 1f, 0.35f);
            for (var x = minX; x <= maxX; x++)
                for (var y = minY; y <= maxY; y++)
                {
                    var c = CellToWorld(new Vector2Int(x, y));
                    var r = CellToWorld(new Vector2Int(x + 1, y));
                    var u = CellToWorld(new Vector2Int(x, y + 1));
                    Handles.DrawLine(c, r);
                    Handles.DrawLine(c, u);
                }
        }

        private void DrawHoverOutline()
        {
            if (!_showHoverOutline || !_hasHoverCell) return;
            var p1 = CellToWorld(_hoverCell);
            var p2 = CellToWorld(new Vector2Int(_hoverCell.x + 1, _hoverCell.y));
            var p3 = CellToWorld(new Vector2Int(_hoverCell.x + 1, _hoverCell.y + 1));
            var p4 = CellToWorld(new Vector2Int(_hoverCell.x, _hoverCell.y + 1));
            Handles.DrawSolidRectangleWithOutline(
                new[] { p1, p2, p3, p4 },
                new Color(1f, 0.9f, 0.2f, 0.08f),
                new Color(1f, 0.9f, 0.2f, 1f));
        }

        private static void DrawBlockIcon(Sprite sprite, float size)
        {
            var rect = GUILayoutUtility.GetRect(size, size, GUILayout.Width(size), GUILayout.Height(size));
            EditorGUI.DrawRect(rect, new Color(0.15f, 0.15f, 0.15f));

            if (sprite == null || sprite.texture == null)
            {
                GUI.Label(rect, "?", EditorStyles.centeredGreyMiniLabel);
                return;
            }

            var tr = sprite.textureRect;
            var uv = new Rect(
                tr.x / sprite.texture.width,
                tr.y / sprite.texture.height,
                tr.width / sprite.texture.width,
                tr.height / sprite.texture.height);
            GUI.DrawTextureWithTexCoords(rect, sprite.texture, uv);
            Handles.color = new Color(1f, 1f, 1f, 0.25f);
            Handles.DrawAAPolyLine(1f,
                new Vector3(rect.xMin, rect.yMin),
                new Vector3(rect.xMax, rect.yMin),
                new Vector3(rect.xMax, rect.yMax),
                new Vector3(rect.xMin, rect.yMax),
                new Vector3(rect.xMin, rect.yMin));
        }

        private void DrawFogTab()
        {
            EditorGUILayout.HelpBox(
                "1) Chọn Lever(s) mở vùng Fog này (phải setup Lever trước).\n" +
                "2) Chọn Fog block theo Theme Palette đang chọn ở trên.\n" +
                "3) Paint/Erase trực tiếp trên lưới, y hệt tab Terrain.",
                MessageType.Info);

            DrawFogLeverSelector();

            GUILayout.Space(8);
            _fogTool = (FogTool)GUILayout.Toolbar((int)_fogTool, new[] { "None", "Paint", "Erase" });

            // Dùng chung field với Terrain — không tạo field Fog-riêng
            _terrainLayerSlot = (TerrainLayerSlot)EditorGUILayout.EnumPopup("Layer Slot", _terrainLayerSlot);
            DrawSortingLayerPopup(ref _terrainSortingLayer);
            _terrainSortingOrder = EditorGUILayout.IntField("Sorting Order (nudge)", _terrainSortingOrder);
            _terrainSortMode = (TerrainSortMode)EditorGUILayout.EnumPopup("Sort Mode", _terrainSortMode);
            _fogScale = Mathf.Max(0.01f, EditorGUILayout.FloatField("Fog Tile Scale", _fogScale));

            GUILayout.Space(8);

            if (_themePalette != null)
            {
                foreach (var block in _themePalette.GetByType(MapBlockType.Fog))
                {
                    if (block == null) continue;
                    EditorGUILayout.BeginHorizontal("box");
                    DrawBlockIcon(block.sprite, 24f);
                    EditorGUILayout.LabelField(block.name);
                    if (GUILayout.Button(_selectedFogBlock == block ? "Selected" : "Use", GUILayout.Width(80)))
                    {
                        _selectedFogBlock = block;
                        _fogTool = FogTool.Paint;
                        Repaint();
                        SceneView.RepaintAll();
                    }
                    EditorGUILayout.EndHorizontal();
                }
            }

            if (_selectedFogBlock != null && _selectedFogBlock.sprite == null)
                EditorGUILayout.HelpBox($"Fog block '{_selectedFogBlock.name}' chưa có sprite.", MessageType.Warning);
        }

        private void DrawFogLeverSelector()
        {
            var availableIds = GetAvailableLeverIds();
            if (availableIds.Count == 0)
            {
                EditorGUILayout.HelpBox("Chưa có Lever nào trong Level Config. Setup Lever trước.", MessageType.Warning);
                return;
            }

            EditorGUILayout.LabelField("Lever mở vùng Fog này", EditorStyles.boldLabel);
            foreach (var id in availableIds)
            {
                var isSelected = _selectedLeverIds.Contains(id);
                var next = EditorGUILayout.ToggleLeft($"Lever {id}", isSelected);
                if (next == isSelected) continue;

                if (next) _selectedLeverIds.Add(id);
                else _selectedLeverIds.Remove(id);
                _selectedLeverIds.Sort();
            }
        }

        private List<int> GetAvailableLeverIds()
        {
            var ids = new HashSet<int>();
            if (_levelConfig?.spawnConfigs == null) return new List<int>();

            foreach (var cfg in _levelConfig.spawnConfigs)
            {
                if (cfg?.entities == null) continue;
                foreach (var entry in cfg.entities)
                {
                    if (entry?.data is LeverDataSO && entry.leverTriggerId >= 0)
                        ids.Add(entry.leverTriggerId);
                }
            }

            var list = new List<int>(ids);
            list.Sort();
            return list;
        }

        private void HandleFogSceneInput()
        {
            if (_fogTool == FogTool.None) return;
            var e = Event.current;
            if (e == null || e.alt) return;
            if (e.type == EventType.MouseUp && e.button == 0) { _hasLastEditedFogCell = false; return; }

            var isPaintEvent = (e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0;
            if (!isPaintEvent) return;

            if (_fogTool == FogTool.Paint)
            {
                if (_selectedLeverIds.Count == 0)
                {
                    Debug.LogWarning("[LevelAuthoring] Chưa chọn Lever nào cho vùng Fog.");
                    return;
                }

                var ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
                if (!TryHitMapPlane(ray, out var world)) return;
                var cell = WorldToCell(world);
                if (_hasLastEditedFogCell && _lastEditedFogCell == cell) return;

                PaintFogCell(cell);
                _lastEditedFogCell = cell;
                _hasLastEditedFogCell = true;
            }
            else if (_fogTool == FogTool.Erase)
            {
                EraseFogCell(e.mousePosition);
            }

            e.Use();
        }

        private void PaintFogCell(Vector2Int cell)
        {
            if (_selectedFogBlock == null || _selectedFogBlock.sprite == null)
            {
                Debug.LogWarning("[LevelAuthoring] Fog block chưa có sprite.");
                return;
            }

            var fogArea = EnsureFogGroup(_selectedLeverIds);
            if (fogArea == null) return;

            var existingMarker = FindFogMarkerAtCell(fogArea, cell, (int)_terrainLayerSlot);
            if (existingMarker != null)
                Undo.DestroyObjectImmediate(existingMarker.gameObject);

            var tileGo = new GameObject($"FogTile_{cell.x}_{cell.y}_L{(int)_terrainLayerSlot + 1}");
            Undo.RegisterCreatedObjectUndo(tileGo, "Place fog tile");
            tileGo.transform.SetParent(fogArea.transform, false);
            tileGo.transform.position = CellToWorld(cell) + (Vector3)_selectedFogBlock.visualOffset;
            tileGo.transform.localScale = Vector3.one * _fogScale;

            var sr = tileGo.AddComponent<SpriteRenderer>();
            sr.sprite = _selectedFogBlock.sprite;
            sr.sortingLayerName = string.IsNullOrEmpty(_terrainSortingLayer) ? "Default" : _terrainSortingLayer;
            sr.sortingOrder = ComputeTerrainSortingOrder(cell);

            var marker = tileGo.AddComponent<FogCellMarker>();
            marker.cell = cell;
            marker.layerSlot = (int)_terrainLayerSlot;
            marker.blockData = _selectedFogBlock;
            marker.scale = _fogScale;

            RecomputeFogGroupCoverage(fogArea);
        }

        private void EraseFogCell(Vector2 mousePosition)
        {
            var picked = HandleUtility.PickGameObject(mousePosition, false);
            if (picked == null) return;

            var marker = picked.GetComponentInParent<FogCellMarker>();
            var fogArea = picked.GetComponentInParent<FogArea>();
            if (marker == null || fogArea == null) return;

            if (marker.layerSlot != (int)_terrainLayerSlot)
                return;

            Undo.DestroyObjectImmediate(marker.gameObject);
            RecomputeFogGroupCoverage(fogArea);
        }

        private static FogCellMarker FindFogMarkerAtCell(FogArea fogArea, Vector2Int cell, int layerSlot)
        {
            foreach (var m in fogArea.GetComponentsInChildren<FogCellMarker>(true))
                if (m != null && m.cell == cell && m.layerSlot == layerSlot)
                    return m;
            return null;
        }

        private FogArea EnsureFogGroup(List<int> leverIds)
        {
            if (leverIds == null || leverIds.Count == 0) return null;

            var groupName = BuildFogGroupName(leverIds);
            var existing = GameObject.Find(groupName);
            if (existing != null)
                return existing.GetComponent<FogArea>() ?? existing.AddComponent<FogArea>();

            var go = new GameObject(groupName);
            Undo.RegisterCreatedObjectUndo(go, "Create fog group");
            go.transform.SetParent(_terrainRoot != null ? _terrainRoot.parent : null, false);
            var fogArea = go.AddComponent<FogArea>();
            fogArea.SetRequiredTriggerIdsEditor(new List<int>(leverIds));
            return fogArea;
        }

        private static string BuildFogGroupName(List<int> leverIds) =>
            "Fog_Lever_" + string.Join("_", leverIds);

        private static FogCellMarker FindFogMarkerAtCell(FogArea fogArea, Vector2Int cell)
        {
            foreach (var m in fogArea.GetComponentsInChildren<FogCellMarker>(true))
                if (m != null && m.cell == cell)
                    return m;
            return null;
        }

        private void RecomputeFogGroupCoverage(FogArea fogArea)
        {
            var markers = fogArea.GetComponentsInChildren<FogCellMarker>(true);
            var allNodes = Object.FindObjectsByType<MapNode>(FindObjectsSortMode.None);
            var covered = new List<MapNode>();
            var visuals = new List<FogTileVisual>();

            foreach (var marker in markers)
            {
                if (marker == null) continue;

                var sr = marker.GetComponent<SpriteRenderer>();
                if (sr != null)
                    visuals.Add(new FogTileVisual { renderer = sr, cell = marker.cell });

                var radius = marker.blockData != null ? Mathf.Max(0f, marker.blockData.fogCoverageRadius) : 0f;
                radius *= Mathf.Max(0.01f, marker.scale);
                if (radius <= 0f) continue;

                var tileWorldPos = marker.transform.position;
                foreach (var node in allNodes)
                {
                    if (node == null || covered.Contains(node)) continue;
                    if (Vector3.Distance(node.transform.position, tileWorldPos) <= radius)
                        covered.Add(node);
                }
            }

            Undo.RecordObject(fogArea, "Recompute fog coverage");
            fogArea.SetCoveredNodesEditor(covered);
            fogArea.SetTileVisualsEditor(visuals);
            EditorUtility.SetDirty(fogArea);
        }

        private static readonly MapBlockType[] TerrainFilterOptions =
        {
            MapBlockType.Floor, MapBlockType.Wall, MapBlockType.Stair,
            MapBlockType.Deco, MapBlockType.Gate, MapBlockType.Bg
        };

        private void DrawTerrainFilterPopup()
        {
            var currentIndex = System.Array.IndexOf(TerrainFilterOptions, _terrainFilter);
            if (currentIndex < 0) currentIndex = 0;

            var names = new string[TerrainFilterOptions.Length];
            for (var i = 0; i < TerrainFilterOptions.Length; i++)
                names[i] = TerrainFilterOptions[i].ToString();

            var nextIndex = EditorGUILayout.Popup("Group", currentIndex, names);
            _terrainFilter = TerrainFilterOptions[nextIndex];
        }

        private void DrawRewardRoomContentOverrideEditor(EntityEntry entry)
        {
            var nextOverride = EditorGUILayout.Toggle("Override Reward Room Content", entry.overrideRewardRoomContent);
            if (nextOverride != entry.overrideRewardRoomContent)
            {
                Undo.RecordObject(_levelConfig, "Toggle reward room override");
                entry.overrideRewardRoomContent = nextOverride;
                EditorUtility.SetDirty(_levelConfig);
            }

            if (!entry.overrideRewardRoomContent) return;

            EditorGUILayout.BeginVertical("box");

            var nextContentMode = (RewardRoomContentMode)EditorGUILayout.EnumPopup("Content Mode", entry.rewardRoomContentModeOverride);
            if (nextContentMode != entry.rewardRoomContentModeOverride)
            {
                Undo.RecordObject(_levelConfig, "Edit reward room content mode override");
                entry.rewardRoomContentModeOverride = nextContentMode;
                EditorUtility.SetDirty(_levelConfig);
            }

            if (entry.rewardRoomContentModeOverride == RewardRoomContentMode.Rewards)
            {
                var nextMystery = EditorGUILayout.Toggle("Mystery", entry.rewardRoomMysteryOverride);
                if (nextMystery != entry.rewardRoomMysteryOverride)
                {
                    Undo.RecordObject(_levelConfig, "Edit reward room mystery override");
                    entry.rewardRoomMysteryOverride = nextMystery;
                    EditorUtility.SetDirty(_levelConfig);
                }

                DrawRewardRoomRewardsListEditor(entry);
            }
            else if (entry.rewardRoomContentModeOverride == RewardRoomContentMode.EnemyAmbush)
            {
                DrawRewardRoomAmbushOverrideEditor(entry);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawRewardRoomRewardsListEditor(EntityEntry entry)
        {
            entry.rewardRoomRewardsOverride ??= new List<RewardRoomRewardEntry>();

            EditorGUILayout.LabelField("Rewards", EditorStyles.miniBoldLabel);
            var removeIndex = -1;

            for (var i = 0; i < entry.rewardRoomRewardsOverride.Count; i++)
            {
                var reward = entry.rewardRoomRewardsOverride[i] ?? (entry.rewardRoomRewardsOverride[i] = new RewardRoomRewardEntry());

                EditorGUILayout.BeginVertical("box");
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField($"Reward {i + 1}", EditorStyles.boldLabel);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("X", GUILayout.Width(24)))
                        removeIndex = i;
                }

                var nextRewardType = (RewardRoomRewardType)EditorGUILayout.EnumPopup("Type", reward.rewardType);
                var nextItemData = reward.itemData;
                var nextPowerMode = reward.powerMode;
                var nextValue = reward.value;

                // Thay cho Odin [ShowIf] (không tự chạy trong custom EditorWindow) —
                // replicate đúng 3 điều kiện private trong RewardRoomRewardEntry.
                var showItemData = nextRewardType == RewardRoomRewardType.Item;
                var showPowerMode = nextRewardType is RewardRoomRewardType.Power or RewardRoomRewardType.Item;

                if (showItemData)
                    nextItemData = (ItemDataSO)EditorGUILayout.ObjectField("Item Data", nextItemData, typeof(ItemDataSO), false);

                if (showPowerMode)
                    nextPowerMode = (RewardRoomPowerMode)EditorGUILayout.EnumPopup("Power Mode", nextPowerMode);

                // showValue phụ thuộc powerMode vừa chọn ở trên -> tính lại sau khi có nextPowerMode
                var showValue = nextRewardType is RewardRoomRewardType.Coin or RewardRoomRewardType.Key || nextPowerMode != RewardRoomPowerMode.None;
                if (showValue)
                    nextValue = EditorGUILayout.IntField("Value", nextValue);

                if (nextRewardType != reward.rewardType ||
                    nextItemData != reward.itemData ||
                    nextPowerMode != reward.powerMode ||
                    nextValue != reward.value)
                {
                    Undo.RecordObject(_levelConfig, "Edit reward room reward entry");
                    reward.rewardType = nextRewardType;
                    reward.itemData = nextItemData;
                    reward.powerMode = nextPowerMode;
                    reward.value = nextValue;
                    EditorUtility.SetDirty(_levelConfig);
                }

                EditorGUILayout.EndVertical();
            }

            if (removeIndex >= 0)
            {
                Undo.RecordObject(_levelConfig, "Remove reward room reward entry");
                entry.rewardRoomRewardsOverride.RemoveAt(removeIndex);
                EditorUtility.SetDirty(_levelConfig);
            }

            if (GUILayout.Button("+ Add Reward"))
            {
                Undo.RecordObject(_levelConfig, "Add reward room reward entry");
                entry.rewardRoomRewardsOverride.Add(new RewardRoomRewardEntry());
                EditorUtility.SetDirty(_levelConfig);
            }
        }

        private void DrawRewardRoomAmbushOverrideEditor(EntityEntry entry)
        {
            EditorGUILayout.LabelField("Ambush", EditorStyles.miniBoldLabel);

            var nextAmbushEnemyData = (EnemyDataSO)EditorGUILayout.ObjectField(
                "Ambush Enemy Data", entry.rewardRoomAmbushEnemyDataOverride, typeof(EnemyDataSO), false);

            if (nextAmbushEnemyData is BossEntityDataSO)
                EditorGUILayout.HelpBox("Boss ambush chưa được hỗ trợ (giống ràng buộc trên RewardRoomDataSO gốc).", MessageType.Warning);

            var nextAmbushPower = EditorGUILayout.IntField(
                "Ambush Power Override (-1 = default)", entry.rewardRoomAmbushPowerOverride);
            var nextAmbushOffset = EditorGUILayout.Vector2Field(
                "Ambush Spawn Offset", entry.rewardRoomAmbushSpawnOffsetOverride);

            if (nextAmbushEnemyData != entry.rewardRoomAmbushEnemyDataOverride ||
                nextAmbushPower != entry.rewardRoomAmbushPowerOverride ||
                nextAmbushOffset != entry.rewardRoomAmbushSpawnOffsetOverride)
            {
                Undo.RecordObject(_levelConfig, "Edit reward room ambush override");
                entry.rewardRoomAmbushEnemyDataOverride = nextAmbushEnemyData;
                entry.rewardRoomAmbushPowerOverride = nextAmbushPower;
                entry.rewardRoomAmbushSpawnOffsetOverride = nextAmbushOffset;
                EditorUtility.SetDirty(_levelConfig);
            }
        }
    }
}

public class TerrainCellMarker : MonoBehaviour
{
    public Vector2Int cell;
    public int layerSlot;
    public MapBlockDataSO blockData;
}

public class FogCellMarker : MonoBehaviour
{
    public Vector2Int cell;
    public int layerSlot;
    public MapBlockDataSO blockData;
    public float scale = 1f;
}
#endif
