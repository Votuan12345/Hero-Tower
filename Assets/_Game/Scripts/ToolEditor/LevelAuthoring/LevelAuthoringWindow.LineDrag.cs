#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using HeroTower.Map;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor
{
    public partial class LevelAuthoringWindow
    {
        private static readonly Color LinePreviewColor = new(1f, 1f, 1f, 0.5f);

        private bool _lineActive;
        private bool _lineHasRealStart;
        private bool _lineFlipX;
        private Vector2Int _lineStartCell;
        private MapBlockDataSO _lineBlock;
        private int _lineSlot;
        private int _lineSortDelta;
        private string _lineSortingLayer;
        private Vector2 _lineExtraOffset;
        private List<LineStep> _lineSteps = new();
        private readonly List<SpriteRenderer> _linePreview = new();

        private void HandleLineDragInput(Event e)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive);
            var type = e.GetTypeForControl(id);
            if (type == EventType.Layout)
                HandleUtility.AddDefaultControl(id);

            if (_lineActive && ((type == EventType.KeyDown && e.keyCode == KeyCode.Escape) || (type == EventType.MouseDown && e.button == 1)))
            {
                if (GUIUtility.hotControl == id) GUIUtility.hotControl = 0;
                ClearLineDrag();
                e.Use();
                return;
            }

            if (type == EventType.Repaint && _lineActive && _lineSteps.Count > 0)
            {
                var last = _linePreview[_lineSteps.Count - 1];
                if (last != null) Handles.Label(last.transform.position, $"{_lineSteps.Count} viên", EditorStyles.boldLabel);
            }

            if (e.button != 0) return;
            switch (type)
            {
                case EventType.MouseDown when !e.alt:
                    if (_lineActive) ClearLineDrag();
                    if (TryBeginLineDrag(e.mousePosition))
                    {
                        GUIUtility.hotControl = id;
                        e.Use();
                    }
                    break;
                case EventType.MouseDrag when _lineActive:
                    UpdateLineDrag(e.mousePosition);
                    e.Use();
                    break;
                case EventType.MouseUp when _lineActive:
                    if (GUIUtility.hotControl == id) GUIUtility.hotControl = 0;
                    CommitLineDrag();
                    e.Use();
                    break;
            }
        }

        private SpriteRenderer PickTerrainSprite(Vector2 mousePos)
        {
            var ignore = new List<GameObject>();
            for (int i = 0; i < 8; i++)
            {
                var go = HandleUtility.PickGameObject(mousePos, false, ignore.ToArray());
                if (go == null) return null;
                var sr = go.GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null && _terrainRoot != null && sr.transform.IsChildOf(_terrainRoot)) return sr;
                ignore.Add(go);
            }
            return null;
        }

        private Vector2Int AnchorCellOf(Transform brick, MapBlockDataSO block, int slot)
        {
            var anchorShift = GetTerrainPlacementWorld(new MapBlockPlacement { cell = Vector2Int.zero, layerSlot = slot, blockData = block }) - CellToWorld(Vector2Int.zero);
            return WorldToCell(brick.position - anchorShift);
        }

        private void ClearLineDragIfLeft()
        {
            if (_lineActive && (_tab != AuthoringTab.Terrain || _terrainTool != TerrainTool.Line))
                ClearLineDrag();
        }

        private bool TryBeginLineDrag(Vector2 mousePos)
        {
            if (!TryHitMapPlane(HandleUtility.GUIPointToWorldRay(mousePos), out var world)) return false;
            EnsureTerrainRoot();

            var sr = PickTerrainSprite(mousePos);
            bool real = sr != null;

            if (real)
            {
                var marker = sr.GetComponent<TerrainCellMarker>();
                var block = marker != null ? marker.blockData : null;
                bool sameSprite = true;
                if (block == null)
                {
                    EnsureSpriteLookupCache();
                    if (_cachedSpriteLookup == null || !_cachedSpriteLookup.TryGetValue(sr.sprite, out block))
                    {
                        block = _selectedBlock;
                        sameSprite = false;
                    }
                }
                if (block == null) return false;
                if (!sameSprite)
                    Debug.LogWarning($"[LevelAuthoring] Kéo dòng: sprite '{sr.sprite.name}' không có trong Theme Palette — dùng block đang chọn, không chép độ lệch.");

                _lineBlock = block;
                _lineSlot = marker != null ? marker.layerSlot : (int)_terrainLayerSlot;
                _lineStartCell = marker != null ? marker.cell : AnchorCellOf(sr.transform, block, _lineSlot);
                var standard = GetTerrainPlacementWorld(new MapBlockPlacement { cell = _lineStartCell, layerSlot = _lineSlot, blockData = block });
                _lineExtraOffset = sameSprite ? TerrainLineDrag.ExtraOffset(sr.transform.position, standard, _mapScale) : Vector2.zero;
                _lineFlipX = sr.flipX;
                _lineSortDelta = TerrainLineDrag.ManualDelta(sr.sortingOrder, ComputeTerrainSortingOrder(_lineStartCell, _lineSlot));
                _lineSortingLayer = sr.sortingLayerName;
            }
            else
            {
                var cell = WorldToCell(world);
                if (_selectedBlock == null) return false;
                if (_restrictToBounds && !_mapLayout.paintBounds.Contains(cell)) return false;
                _lineBlock = _selectedBlock;
                _lineSlot = (int)_terrainLayerSlot;
                _lineStartCell = cell;
                _lineExtraOffset = Vector2.zero;
                _lineFlipX = _flipX;
                _lineSortDelta = 0;
                _lineSortingLayer = string.IsNullOrEmpty(_terrainSortingLayer) ? "Default" : _terrainSortingLayer;
            }

            _lineHasRealStart = real;
            _lineActive = true;
            UpdateLineDrag(mousePos);
            return true;
        }

        private void UpdateLineDrag(Vector2 mousePos)
        {
            if (!TryHitMapPlane(HandleUtility.GUIPointToWorldRay(mousePos), out var world)) return;
            var steps = TerrainLineDrag.Steps(_lineStartCell, WorldToCell(world), _lineBlock.dragStepCells, !_lineHasRealStart).steps;
            _lineSteps = _restrictToBounds ? steps.TakeWhile(s => _mapLayout.paintBounds.Contains(s.cell)).ToList() : steps;
            RefreshLinePreview();
            SceneView.RepaintAll();
        }

        private MapBlockPlacement LinePlacement(LineStep step)
        {
            var (cw, ch) = GetGridSize();
            var remainderWorld = (Vector2)TerrainLineDrag.CellDeltaToWorld(step.remainder, cw, ch);
            return new MapBlockPlacement
            {
                cell = step.cell,
                layerSlot = _lineSlot,
                blockData = _lineBlock,
                sortingLayerName = _lineSortingLayer,
                sortingOrder = TerrainLineDrag.SortingFor(ComputeTerrainSortingOrder(step.cell, _lineSlot), _lineSortDelta),
                flipX = _lineFlipX,
                extraOffset = _lineExtraOffset + remainderWorld / Mathf.Max(0.1f, _mapScale)
            };
        }

        private void RefreshLinePreview()
        {
            while (_linePreview.Count < _lineSteps.Count)
            {
                var go = new GameObject("__LineDragPreview") { hideFlags = HideFlags.HideAndDontSave };
                _linePreview.Add(go.AddComponent<SpriteRenderer>());
            }

            for (int i = 0; i < _linePreview.Count; i++)
            {
                var sr = _linePreview[i];
                bool on = i < _lineSteps.Count;
                sr.gameObject.SetActive(on);
                if (!on) continue;
                var p = LinePlacement(_lineSteps[i]);
                sr.sprite = _lineBlock.sprite;
                sr.color = LinePreviewColor;
                sr.flipX = p.flipX;
                sr.sortingLayerName = p.sortingLayerName;
                sr.sortingOrder = p.sortingOrder;
                sr.transform.position = GetTerrainPlacementWorld(p);
                sr.transform.localScale = Vector3.one * _mapScale;
            }
        }

        private void CommitLineDrag()
        {
            if (_lineSteps.Count == 0)
            {
                ClearLineDrag();
                return;
            }

            EnsureTerrainRoot();
            // Cache có thể trỏ object đã bị Undo huỷ/khôi phục → dựng lại để thay đúng viên cũ, không nhân đôi.
            RebuildTerrainCache();
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.RecordObject(_mapLayout, "Kéo dòng terrain");
            var unmarked = _terrainRoot.GetComponentsInChildren<SpriteRenderer>(true)
                .Where(r => r.GetComponent<TerrainCellMarker>() == null && !_linePreview.Contains(r)).ToList();
            foreach (var step in _lineSteps)
            {
                var placement = LinePlacement(step);
                var pos = GetTerrainPlacementWorld(placement);
                foreach (var old in unmarked.Where(r => r != null && r.sprite == _lineBlock.sprite && (r.transform.position - pos).sqrMagnitude < 0.01f).ToList())
                {
                    unmarked.Remove(old);
                    Undo.DestroyObjectImmediate(old.gameObject);
                }
                _mapLayout.SetPlacement(placement);
                SpawnTerrainInstance(placement);
            }
            EditorUtility.SetDirty(_mapLayout);
            Undo.SetCurrentGroupName("Kéo dòng terrain");
            Undo.CollapseUndoOperations(group);
            ClearLineDrag();
        }

        private void ClearLineDrag()
        {
            _lineActive = false;
            _lineSteps.Clear();
            foreach (var sr in _linePreview)
                if (sr != null) DestroyImmediate(sr.gameObject);
            _linePreview.Clear();
            SceneView.RepaintAll();
        }
    }
}
#endif
