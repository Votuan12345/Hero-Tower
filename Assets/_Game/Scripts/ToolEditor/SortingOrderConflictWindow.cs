#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HeroTower.ToolEditor
{
    /// <summary>
    /// Scans the currently open Prefab Mode stage for Renderers sharing the same
    /// (sortingLayerName, sortingOrder) pair and lists them for quick inspection/fixing.
    /// Standalone tool, deliberately decoupled from LevelAuthoringWindow.
    /// </summary>
    public class SortingOrderConflictWindow : OdinEditorWindow
    {
        [MenuItem("HeroTower/Tools/Sorting Order Conflict Checker")]
        private static void Open()
        {
            var window = GetWindow<SortingOrderConflictWindow>();
            window.titleContent = new GUIContent("Sorting Conflicts");
            window.minSize = new Vector2(440, 320);
        }

        [PropertyOrder(-2)]
        [InfoBox("Mở một prefab trong Prefab Mode rồi bấm Rescan.", InfoMessageType.Warning, "@!HasPrefabStage")]
        [ShowInInspector, HideLabel, DisplayAsString]
        private string StatusLabel => HasPrefabStage
            ? $"Prefab: {_currentStage.prefabContentsRoot.name}   |   {_conflictGroups.Count} conflict group(s)"
            : "Không có Prefab Mode nào đang mở.";

        [PropertyOrder(-1)]
        [Button("Rescan", ButtonSizes.Large)]
        private void Rescan()
        {
            RefreshStageReference();
            _conflictGroups.Clear();
            _highlightedInstanceIds.Clear();

            if (HasPrefabStage)
                BuildConflictGroups();

            EditorApplication.RepaintHierarchyWindow();
        }

        [ShowInInspector]
        [ListDrawerSettings(IsReadOnly = true, ShowPaging = false)]
        private readonly List<ConflictGroup> _conflictGroups = new List<ConflictGroup>();

        private PrefabStage _currentStage;
        private readonly HashSet<int> _highlightedInstanceIds = new HashSet<int>();

        private bool HasPrefabStage => _currentStage != null;

        protected override void OnEnable()
        {
            base.OnEnable();
            RefreshStageReference();
            EditorApplication.hierarchyWindowItemOnGUI += HandleHierarchyItemGUI;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            EditorApplication.hierarchyWindowItemOnGUI -= HandleHierarchyItemGUI;
        }

        protected override void OnImGUI()
        {
            // Auto-clear stale results when the user switches/leaves Prefab Mode,
            // so the list never silently shows conflicts from a different prefab.
            var previousStage = _currentStage;
            RefreshStageReference();
            if (previousStage != _currentStage)
            {
                _conflictGroups.Clear();
                _highlightedInstanceIds.Clear();
                EditorApplication.RepaintHierarchyWindow();
            }

            base.OnImGUI();
        }

        private void RefreshStageReference()
        {
            _currentStage = PrefabStageUtility.GetCurrentPrefabStage();
        }

        private void BuildConflictGroups()
        {
            var renderers = _currentStage.prefabContentsRoot.GetComponentsInChildren<Renderer>(true);
            var byKey = new Dictionary<(string layer, int order), List<Renderer>>();

            foreach (var renderer in renderers)
            {
                var key = (renderer.sortingLayerName, renderer.sortingOrder);
                if (!byKey.TryGetValue(key, out var list))
                {
                    list = new List<Renderer>();
                    byKey[key] = list;
                }
                list.Add(renderer);
            }

            foreach (var kvp in byKey)
            {
                if (kvp.Value.Count < 2)
                    continue;

                var entries = kvp.Value
                    .Select(BuildEntry)
                    .OrderBy(e => e.HierarchyPath, StringComparer.Ordinal)
                    .ToList();

                _conflictGroups.Add(new ConflictGroup
                {
                    SortingLayerName = kvp.Key.layer,
                    SortingOrder = kvp.Key.order,
                    Entries = entries
                });

                foreach (var renderer in kvp.Value)
                    _highlightedInstanceIds.Add(renderer.gameObject.GetInstanceID());
            }

            _conflictGroups.Sort((a, b) =>
            {
                var byLayer = string.Compare(a.SortingLayerName, b.SortingLayerName, StringComparison.Ordinal);
                return byLayer != 0 ? byLayer : a.SortingOrder.CompareTo(b.SortingOrder);
            });
        }

        private ConflictEntry BuildEntry(Renderer renderer)
        {
            // TerrainCellMarker is optional here on purpose — this tool checks every
            // Renderer (terrain + entities), and only terrain tiles carry the marker.
            var marker = renderer.GetComponent<TerrainCellMarker>();
            return new ConflictEntry
            {
                Renderer = renderer,
                HierarchyPath = GetRelativePath(renderer.transform, _currentStage.prefabContentsRoot.transform),
                CellLabel = marker != null ? $"({marker.cell.x}, {marker.cell.y})" : "-"
            };
        }

        private static string GetRelativePath(Transform target, Transform root)
        {
            if (target == root)
                return target.name;

            var segments = new Stack<string>();
            for (var current = target; current != null && current != root; current = current.parent)
                segments.Push(current.name);

            return string.Join("/", segments);
        }

        private void HandleHierarchyItemGUI(int instanceId, Rect selectionRect)
        {
            if (!_highlightedInstanceIds.Contains(instanceId))
                return;

            EditorGUI.DrawRect(selectionRect, new Color(1f, 0f, 0f, 0.18f));
        }

        [Serializable]
        private class ConflictGroup
        {
            [ShowInInspector, ReadOnly, HorizontalGroup("Header", 0.5f), LabelText("Layer")]
            public string SortingLayerName;

            [ShowInInspector, ReadOnly, HorizontalGroup("Header"), LabelText("Order")]
            public int SortingOrder;

            [ShowInInspector, ListDrawerSettings(IsReadOnly = true, ShowFoldout = false)]
            public List<ConflictEntry> Entries;
        }

        [Serializable]
        private class ConflictEntry
        {
            [ShowInInspector, ReadOnly, HideLabel, HorizontalGroup("Row", 0.55f)]
            public string HierarchyPath;

            [ShowInInspector, ReadOnly, HideLabel, HorizontalGroup("Row", 0.2f)]
            public string CellLabel;

            [HideInInspector]
            public Renderer Renderer;

            [Button("Ping"), HorizontalGroup("Row", 0.25f)]
            private void PingObject()
            {
                if (Renderer == null)
                    return;

                Selection.activeGameObject = Renderer.gameObject;
                EditorGUIUtility.PingObject(Renderer.gameObject);
            }
        }
    }
}
#endif
