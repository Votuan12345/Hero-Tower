#if UNITY_EDITOR
using System.Collections.Generic;
using HeroTower.Map;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor
{
    public class MapComposerEditorWindow : EditorWindow
    {
        private enum ToolMode
        {
            Paint,
            Erase,
            Select
        }

        private const string RootName = "Map_Composer_Root";

        [SerializeField] private MapLayoutSO _layout;
        [SerializeField] private ThemeBlockPaletteSO _palette;
        [SerializeField] private MapBlockDataSO _selectedBlock;
        [SerializeField] private Transform _targetRoot;
        private ToolMode _toolMode = ToolMode.Paint;
        private MapBlockType _paletteFilter = MapBlockType.Floor;
        private Vector2 _scroll;
        private bool _showGrid = true;
        private bool _enableSceneEdit = true;
        private bool _restrictToBounds = true;
        private bool _drawBoundsOutline = true;
        private bool _autoSortByWorldY = true;
        private int _sortYMultiplier = 100;
        private int _gridPadding = 4;
        private string _defaultSortingLayerName = "Default";
        private int _defaultSortingOrder;
        private Vector2 _paintExtraOffset;
        private bool _paintFlipX;
        private bool _paintFlipY;
        private float _paintRotationZ;
        private Vector2Int _hoverCell;
        private bool _hasHoverCell;
        private Vector2Int _lastPaintedCell;
        private bool _hasLastPaintedCell;

        private readonly Dictionary<Vector2Int, GameObject> _instances = new();
        private GameObject _previewInstance;

        [MenuItem("HeroTower/Map Composer")]
        public static void Open()
        {
            var w = GetWindow<MapComposerEditorWindow>("Map Composer");
            w.minSize = new Vector2(460f, 500f);
        }

        private void OnEnable()
        {
            SceneView.duringSceneGui += OnSceneGUI;
            RebuildCacheFromRoot();
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            DestroyPreviewInstance();
            _instances.Clear();
        }

        private void OnGUI()
        {
            DrawHeader();
            if (_layout == null) return;

            DrawToolRow();
            DrawPalette();
            DrawActions();
            DrawTips();
        }

        private void DrawHeader()
        {
            EditorGUILayout.LabelField("Map Composer (V1)", EditorStyles.boldLabel);
            EditorGUILayout.Space(4);

            _layout = (MapLayoutSO)EditorGUILayout.ObjectField("Map Layout", _layout, typeof(MapLayoutSO), false);
            _palette = (ThemeBlockPaletteSO)EditorGUILayout.ObjectField("Theme Palette", _palette, typeof(ThemeBlockPaletteSO), false);
            _targetRoot = (Transform)EditorGUILayout.ObjectField("Target Root", _targetRoot, typeof(Transform), true);

            if (_layout == null)
            {
                EditorGUILayout.HelpBox("Assign MapLayoutSO to start painting.", MessageType.Info);
                return;
            }

            _showGrid = EditorGUILayout.Toggle("Show Grid", _showGrid);
            _enableSceneEdit = EditorGUILayout.Toggle("Enable Scene Edit", _enableSceneEdit);
            _restrictToBounds = EditorGUILayout.Toggle("Restrict To Bounds", _restrictToBounds);
            _drawBoundsOutline = EditorGUILayout.Toggle("Draw Bounds Outline", _drawBoundsOutline);
            _gridPadding = Mathf.Max(0, EditorGUILayout.IntField("Grid Padding", _gridPadding));
            DrawSortingLayerField();
            _autoSortByWorldY = EditorGUILayout.Toggle("Auto Sort By WorldY", _autoSortByWorldY);
            _sortYMultiplier = Mathf.Max(1, EditorGUILayout.IntField("Sort Y Multiplier", _sortYMultiplier));
            _defaultSortingOrder = EditorGUILayout.IntField("Sorting Order", _defaultSortingOrder);
            _paintExtraOffset = EditorGUILayout.Vector2Field("Extra Offset", _paintExtraOffset);
            EditorGUILayout.BeginHorizontal();
            _paintFlipX = GUILayout.Toggle(_paintFlipX, "Flip X", "Button");
            _paintFlipY = GUILayout.Toggle(_paintFlipY, "Flip Y", "Button");
            EditorGUILayout.EndHorizontal();
            _paintRotationZ = EditorGUILayout.Slider("Rotation Z", _paintRotationZ, 0f, 360f);
            if (GUILayout.Button("Snap Rotation 45°", GUILayout.Width(140)))
                _paintRotationZ = Mathf.Round(_paintRotationZ / 45f) * 45f;
            _layout.paintBounds = EditorGUILayout.RectIntField("Paint Bounds", _layout.paintBounds);
        }

        private void DrawToolRow()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Tool", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            _toolMode = GUILayout.Toggle(_toolMode == ToolMode.Paint, "Paint", "Button") ? ToolMode.Paint : _toolMode;
            _toolMode = GUILayout.Toggle(_toolMode == ToolMode.Erase, "Erase", "Button") ? ToolMode.Erase : _toolMode;
            _toolMode = GUILayout.Toggle(_toolMode == ToolMode.Select, "Select", "Button") ? ToolMode.Select : _toolMode;
            EditorGUILayout.EndHorizontal();
        }

        private void DrawPalette()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Palette", EditorStyles.boldLabel);

            _paletteFilter = (MapBlockType)EditorGUILayout.EnumPopup("Filter", _paletteFilter);

            if (_palette == null)
            {
                EditorGUILayout.HelpBox("Assign ThemeBlockPaletteSO to choose blocks.", MessageType.None);
                return;
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.MaxHeight(220));
            foreach (var block in _palette.GetByType(_paletteFilter))
            {
                if (block == null) continue;
                EditorGUILayout.BeginHorizontal("box");

                var icon = AssetPreview.GetAssetPreview(block.sprite) ?? AssetPreview.GetMiniThumbnail(block.sprite);
                GUILayout.Label(icon, GUILayout.Width(40), GUILayout.Height(40));

                EditorGUILayout.BeginVertical();
                EditorGUILayout.LabelField(block.name, EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"{block.blockType} | {block.edgeType}", EditorStyles.miniLabel);
                EditorGUILayout.EndVertical();

                GUILayout.FlexibleSpace();
                var selected = _selectedBlock == block;
                if (GUILayout.Button(selected ? "Selected" : "Use", GUILayout.Width(70)))
                    _selectedBlock = block;

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawActions()
        {
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Actions", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Create/Bind Root")) EnsureRoot();
            if (GUILayout.Button("Rebuild From Layout")) RebuildAllInstances();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Clear Root Objects")) ClearRootInstancesOnly();
            if (GUILayout.Button("Clear Layout Data"))
            {
                Undo.RecordObject(_layout, "Clear layout placements");
                _layout.placements.Clear();
                EditorUtility.SetDirty(_layout);
                ClearRootInstancesOnly();
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawTips()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.HelpBox(
                "Scene Controls:\n" +
                "- Left Click + Drag: Paint/Erase liên tục\n" +
                "- Shift + Left Click: Erase nhanh\n" +
                "- Tắt 'Enable Scene Edit' để pan/rotate Scene bình thường\n" +
                "- Layout dùng grid isometric (cellWidth, cellHeight trong MapLayoutSO)",
                MessageType.None);
        }

        private void OnSceneGUI(SceneView sceneView)
        {
            if (_layout == null) return;

            EnsureRoot();
            DrawGridGizmos();
            UpdateHoverCell();
            DrawHoverCellOutline();
            UpdatePreviewInstance();
            if (!_enableSceneEdit) return;
            HandleSceneInput();
        }

        private void DrawGridGizmos()
        {
            if (!_showGrid) return;
            Handles.color = new Color(0.3f, 0.8f, 1f, 0.45f);

            var bounds = _layout.paintBounds;
            if (bounds.width <= 0 || bounds.height <= 0) return;

            var minX = bounds.xMin - _gridPadding;
            var maxX = bounds.xMax - 1 + _gridPadding;
            var minY = bounds.yMin - _gridPadding;
            var maxY = bounds.yMax - 1 + _gridPadding;

            for (var x = minX; x <= maxX; x++)
            {
                for (var y = minY; y <= maxY; y++)
                {
                    var center = CellToWorld(new Vector2Int(x, y));
                    var right = CellToWorld(new Vector2Int(x + 1, y));
                    var up = CellToWorld(new Vector2Int(x, y + 1));
                    Handles.DrawLine(center, right);
                    Handles.DrawLine(center, up);
                }
            }

            if (_drawBoundsOutline)
                DrawBoundsOutline(bounds);
        }

        private void HandleSceneInput()
        {
            var e = Event.current;
            if (e == null) return;
            if (e.type == EventType.MouseUp && e.button == 0)
            {
                _hasLastPaintedCell = false;
                return;
            }

            var isPaintEvent = e.type == EventType.MouseDown || e.type == EventType.MouseDrag;
            if (!isPaintEvent || e.button != 0) return;
            if (e.alt) return;

            var ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            if (!TryGetHitOnMapPlane(ray, out var hit)) return;

            var cell = WorldToCell(hit);
            var eraseMode = e.shift || _toolMode == ToolMode.Erase;

            if (eraseMode)
            {
                if (_hasLastPaintedCell && _lastPaintedCell == cell) return;
                EraseAt(e.mousePosition, cell);
                _lastPaintedCell = cell;
                _hasLastPaintedCell = true;
                e.Use();
                return;
            }

            if (_toolMode == ToolMode.Select)
            {
                if (e.type != EventType.MouseDown) return;
                SelectAt(e.mousePosition, cell);
                e.Use();
                return;
            }

            if (_restrictToBounds && !_layout.paintBounds.Contains(cell))
            {
                e.Use();
                return;
            }

            if (_hasLastPaintedCell && _lastPaintedCell == cell) return;
            PaintAt(cell);
            _lastPaintedCell = cell;
            _hasLastPaintedCell = true;
            e.Use();
        }

        private void PaintAt(Vector2Int cell)
        {
            if (_selectedBlock == null)
            {
                Debug.LogWarning("[MapComposer] Chưa chọn block để paint.");
                return;
            }

            var placement = new MapBlockPlacement
            {
                cell = cell,
                blockData = _selectedBlock,
                sortingLayerName = _defaultSortingLayerName,
                sortingOrder = ComputeSortingOrder(cell, _selectedBlock, _paintExtraOffset),
                extraOffset = _paintExtraOffset,
                flipX = _paintFlipX,
                flipY = _paintFlipY,
                rotationZ = _paintRotationZ
            };

            Undo.RecordObject(_layout, "Paint map block");
            _layout.SetPlacement(placement);
            EditorUtility.SetDirty(_layout);

            SpawnOrUpdateInstance(placement);
        }

        private void EraseAt(Vector2 mousePos, Vector2Int fallbackCell)
        {
            var cell = TryPickCellFromSceneObject(mousePos, out var pickedCell) ? pickedCell : fallbackCell;
            Undo.RecordObject(_layout, "Erase map block");
            if (!_layout.RemovePlacement(cell)) return;
            EditorUtility.SetDirty(_layout);

            if (!_instances.TryGetValue(cell, out var go)) return;
            _instances.Remove(cell);
            if (go != null) Undo.DestroyObjectImmediate(go);
        }

        private void SelectAt(Vector2 mousePos, Vector2Int fallbackCell)
        {
            var cell = TryPickCellFromSceneObject(mousePos, out var pickedCell) ? pickedCell : fallbackCell;
            if (!_layout.TryGetPlacement(cell, out var placement)) return;
            _selectedBlock = placement.blockData;
            _defaultSortingOrder = placement.sortingOrder;
            _paintExtraOffset = placement.extraOffset;
            _defaultSortingLayerName = string.IsNullOrEmpty(placement.sortingLayerName)
                ? "Default"
                : placement.sortingLayerName;
            _paintFlipX = placement.flipX;
            _paintFlipY = placement.flipY;
            _paintRotationZ = placement.rotationZ;

            if (_instances.TryGetValue(cell, out var go) && go != null)
                Selection.activeGameObject = go;
        }

        private void EnsureRoot()
        {
            if (_targetRoot != null) return;
            var existingMarkers = Resources.FindObjectsOfTypeAll<MapBlockInstanceMarker>();
            foreach (var marker in existingMarkers)
            {
                if (marker == null) continue;
                var candidateRoot = marker.transform.parent;
                if (candidateRoot != null && candidateRoot.name == RootName)
                {
                    _targetRoot = candidateRoot;
                    return;
                }
            }

            var transforms = Resources.FindObjectsOfTypeAll<Transform>();
            foreach (var t in transforms)
            {
                if (t == null || t.name != RootName) continue;
                if (t.hideFlags != HideFlags.None) continue;
                _targetRoot = t;
                return;
            }

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Create map composer root");
            _targetRoot = root.transform;
        }

        private void RebuildAllInstances()
        {
            EnsureRoot();
            ClearRootInstancesOnly();
            _instances.Clear();

            foreach (var placement in _layout.placements)
            {
                if (placement == null || placement.blockData == null) continue;
                SpawnOrUpdateInstance(placement);
            }
        }

        private void ClearRootInstancesOnly()
        {
            DestroyPreviewInstance();
            if (_targetRoot == null) return;
            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Clear map block instances");
            for (var i = _targetRoot.childCount - 1; i >= 0; i--)
            {
                var child = _targetRoot.GetChild(i);
                if (child.name == "__MapComposerPreview") continue;
                Undo.DestroyObjectImmediate(child.gameObject);
            }
            Undo.CollapseUndoOperations(undoGroup);
            _instances.Clear();
        }

        private void RebuildCacheFromRoot()
        {
            _instances.Clear();
            if (_targetRoot == null) return;

            for (var i = 0; i < _targetRoot.childCount; i++)
            {
                var child = _targetRoot.GetChild(i);
                var marker = child.GetComponent<MapBlockInstanceMarker>();
                if (marker == null) continue;
                _instances[marker.cell] = child.gameObject;
            }
        }

        private void SpawnOrUpdateInstance(MapBlockPlacement placement)
        {
            EnsureRoot();

            if (_instances.TryGetValue(placement.cell, out var existing) && existing != null)
                Undo.DestroyObjectImmediate(existing);

            var go = new GameObject($"Block_{placement.cell.x}_{placement.cell.y}_{placement.blockData.name}");
            Undo.RegisterCreatedObjectUndo(go, "Create map block instance");
            go.transform.SetParent(_targetRoot, false);
            go.transform.position = GetPlacementWorldPosition(placement);
            go.transform.rotation = Quaternion.Euler(0f, 0f, placement.rotationZ);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = placement.blockData.sprite;
            sr.sortingLayerName = string.IsNullOrEmpty(placement.sortingLayerName)
                ? "Default"
                : placement.sortingLayerName;
            sr.sortingOrder = _autoSortByWorldY
                ? ComputeSortingOrder(placement.cell, placement.blockData, placement.extraOffset)
                : placement.sortingOrder;
            sr.flipX = placement.flipX;
            sr.flipY = placement.flipY;

            var marker = go.AddComponent<MapBlockInstanceMarker>();
            marker.cell = placement.cell;

            _instances[placement.cell] = go;
        }

        private Vector3 GetPlacementWorldPosition(MapBlockPlacement placement)
        {
            return CellToWorldWithOffset(placement.cell, placement.blockData, placement.extraOffset);
        }

        private Vector3 CellToWorldWithOffset(Vector2Int cell, MapBlockDataSO block, Vector2 extraOffset)
        {
            var basePos = CellToWorld(cell);
            if (block == null || block.sprite == null)
                return basePos + new Vector3(extraOffset.x, extraOffset.y, 0f);

            var spriteSize = block.sprite.bounds.size;
            var anchorWorldOffset = new Vector3(
                Mathf.Clamp01(block.anchorOffset.x) * spriteSize.x,
                Mathf.Clamp01(block.anchorOffset.y) * spriteSize.y,
                0f);

            var visual = block.visualOffset + extraOffset;
            return basePos - anchorWorldOffset + new Vector3(visual.x, visual.y, 0f);
        }

        private Vector3 CellToWorld(Vector2Int cell)
        {
            var halfW = _layout.cellWidth * 0.5f;
            var halfH = _layout.cellHeight * 0.5f;
            return new Vector3(
                (cell.x - cell.y) * halfW,
                (cell.x + cell.y) * halfH,
                0f);
        }

        private Vector3 CellToWorldWithCellOffset(Vector2Int originCell, float offsetX, float offsetY)
        {
            var halfW = _layout.cellWidth * 0.5f;
            var halfH = _layout.cellHeight * 0.5f;
            var x = originCell.x + offsetX;
            var y = originCell.y + offsetY;
            return new Vector3((x - y) * halfW, (x + y) * halfH, 0f);
        }

        private Vector2Int WorldToCell(Vector3 world)
        {
            var halfW = _layout.cellWidth * 0.5f;
            var halfH = _layout.cellHeight * 0.5f;
            if (halfW <= 0.0001f || halfH <= 0.0001f) return Vector2Int.zero;

            var sx = world.x / halfW;
            var sy = world.y / halfH;

            var x = Mathf.RoundToInt((sx + sy) * 0.5f);
            var y = Mathf.RoundToInt((sy - sx) * 0.5f);
            return new Vector2Int(x, y);
        }

        private static bool TryGetHitOnMapPlane(Ray ray, out Vector3 hit)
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

        private void UpdateHoverCell()
        {
            _hasHoverCell = false;
            if (_layout == null) return;

            var e = Event.current;
            if (e == null) return;

            var ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            if (!TryGetHitOnMapPlane(ray, out var hit)) return;

            var cell = WorldToCell(hit);
            if (_restrictToBounds && !_layout.paintBounds.Contains(cell)) return;

            _hoverCell = cell;
            _hasHoverCell = true;
        }

        private void DrawHoverCellOutline()
        {
            if (!_hasHoverCell) return;
            var width = _selectedBlock != null ? Mathf.Max(0.1f, _selectedBlock.blockWidth) : 1f;
            var depth = _selectedBlock != null ? Mathf.Max(0.1f, _selectedBlock.blockDepth) : 1f;

            var p1 = CellToWorldWithCellOffset(_hoverCell, 0f, 0f);
            var p2 = CellToWorldWithCellOffset(_hoverCell, width, 0f);
            var p3 = CellToWorldWithCellOffset(_hoverCell, width, depth);
            var p4 = CellToWorldWithCellOffset(_hoverCell, 0f, depth);

            Handles.DrawSolidRectangleWithOutline(
                new[] { p1, p2, p3, p4 },
                new Color(1f, 0.9f, 0.2f, 0.10f),
                new Color(1f, 0.9f, 0.2f, 1f));
            Handles.DrawAAPolyLine(4f, p1, p2, p3, p4, p1);
            Handles.Label(p4 + Vector3.up * 0.18f, $"Preview {width:0.##}x{depth:0.##} @ {_hoverCell.x},{_hoverCell.y}");

            if (_previewInstance != null)
                DrawPreviewSpriteBounds();
        }

        private void UpdatePreviewInstance()
        {
            if (!_enableSceneEdit || _toolMode != ToolMode.Paint || _selectedBlock == null || !_hasHoverCell)
            {
                DestroyPreviewInstance();
                return;
            }

            EnsureRoot();
            if (_previewInstance == null)
            {
                _previewInstance = new GameObject("__MapComposerPreview");
                _previewInstance.transform.SetParent(_targetRoot, false);
                var previewRenderer = _previewInstance.AddComponent<SpriteRenderer>();
                previewRenderer.color = new Color(1f, 1f, 1f, 0.6f);
            }

            var sr = _previewInstance.GetComponent<SpriteRenderer>();
            sr.sprite = _selectedBlock.sprite;
            sr.sortingLayerName = _defaultSortingLayerName;
            sr.sortingOrder = ComputeSortingOrder(_hoverCell, _selectedBlock, _paintExtraOffset);
            sr.flipX = _paintFlipX;
            sr.flipY = _paintFlipY;
            _previewInstance.transform.rotation = Quaternion.Euler(0f, 0f, _paintRotationZ);
            _previewInstance.transform.position = CellToWorldWithOffset(_hoverCell, _selectedBlock, _paintExtraOffset);
        }

        private void DestroyPreviewInstance()
        {
            if (_previewInstance == null) return;
            DestroyImmediate(_previewInstance);
            _previewInstance = null;
        }

        private int ComputeSortingOrder(Vector2Int cell, MapBlockDataSO block, Vector2 extraOffset)
        {
            if (!_autoSortByWorldY || _layout == null || block == null)
                return _defaultSortingOrder;

            var world = CellToWorldWithOffset(cell, block, extraOffset);
            var heightBonus = Mathf.RoundToInt(Mathf.Max(0f, block.blockHeight - 1f) * _sortYMultiplier);
            return _defaultSortingOrder + Mathf.RoundToInt(-world.y * _sortYMultiplier) + heightBonus;
        }

        private void DrawPreviewSpriteBounds()
        {
            var sr = _previewInstance.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) return;

            var b = sr.bounds;
            var a = new Vector3(b.min.x, b.min.y, 0f);
            var c = new Vector3(b.max.x, b.min.y, 0f);
            var d = new Vector3(b.max.x, b.max.y, 0f);
            var e = new Vector3(b.min.x, b.max.y, 0f);

            Handles.color = new Color(0.1f, 1f, 0.4f, 0.95f);
            Handles.DrawAAPolyLine(2.5f, a, c, d, e, a);
        }

        private bool TryPickCellFromSceneObject(Vector2 mousePos, out Vector2Int cell)
        {
            var go = HandleUtility.PickGameObject(mousePos, false);
            if (go != null)
            {
                var marker = go.GetComponent<MapBlockInstanceMarker>();
                if (marker != null)
                {
                    cell = marker.cell;
                    return true;
                }
            }

            cell = default;
            return false;
        }

        private void DrawSortingLayerField()
        {
            var layers = SortingLayer.layers;
            if (layers == null || layers.Length == 0)
            {
                _defaultSortingLayerName = "Default";
                return;
            }

            var names = new string[layers.Length];
            var selected = 0;
            for (var i = 0; i < layers.Length; i++)
            {
                names[i] = layers[i].name;
                if (names[i] == _defaultSortingLayerName)
                    selected = i;
            }

            var newSelected = EditorGUILayout.Popup("Sorting Layer", selected, names);
            _defaultSortingLayerName = names[Mathf.Clamp(newSelected, 0, names.Length - 1)];
        }

        private void DrawBoundsOutline(RectInt bounds)
        {
            Handles.color = new Color(1f, 0.75f, 0.2f, 0.95f);
            var min = new Vector2Int(bounds.xMin, bounds.yMin);
            var max = new Vector2Int(bounds.xMax - 1, bounds.yMax - 1);
            var a = CellToWorldWithCellOffset(min, 0f, 0f);
            var b = CellToWorldWithCellOffset(min, bounds.width, 0f);
            var c = CellToWorldWithCellOffset(min, bounds.width, bounds.height);
            var d = CellToWorldWithCellOffset(min, 0f, bounds.height);

            Handles.DrawAAPolyLine(4f, a, b, c, d, a);
            Handles.DrawSolidDisc(a, Vector3.forward, 0.03f);
            Handles.Label(a + Vector3.up * 0.35f, $"Bounds: {min.x},{min.y} -> {max.x},{max.y}");
        }
    }

    public class MapBlockInstanceMarker : MonoBehaviour
    {
        public Vector2Int cell;
    }
}
#endif
