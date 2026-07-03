#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using HeroTower.Map;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor
{
    [FilePath("ProjectSettings/HeroTowerWallSortingPrefabToolSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    public class WallSortingPrefabToolSettings : ScriptableSingleton<WallSortingPrefabToolSettings>
    {
        public List<MapBlockDataSO> wallBlocks = new();
        public List<MapBlockDataSO> decoBlocks = new();
        public List<MapBlockDataSO> lampBlocks = new();
        public List<UnityEngine.Object> targets = new();
        public string sortingLayerName = GameConst.EntitySortingLayer;
        public int baseOrder = 3000;
        public int yMultiplier = 100;
        public float xTieBreakMultiplier = 10f;
        public int orderOffset;
        public string decoSortingLayerName = GameConst.EntitySortingLayer;
        public int decoSortingOrder = 5000;
        public bool includeInactive = true;
        public bool useBlockAnchorOffset = true;
        public bool logChangedRenderers;
        public bool logChangedDecoRenderers;
        public bool showWallBlockList;
        public bool showDecoBlockList;
        public bool showLampBlockList;
        public GameObject lampVfxPrefab;
        public Vector3 lampVfxLocalPosition;
        public Vector3 lampVfxLocalRotation;
        public Vector3 lampVfxLocalScale = Vector3.one;
        public bool logChangedLampVfx;
        public Vector2 nodeColliderOffset = new(0f, 2f);
        public bool logChangedNodeColliders;

        public void SaveSettings()
        {
            Save(true);
        }
    }

    public class WallSortingPrefabToolWindow : EditorWindow
    {
        private readonly List<ProcessReport> _lastReports = new();
        private Vector2 _scroll;
        private bool _showAdvanced = true;

        private WallSortingPrefabToolSettings Settings => WallSortingPrefabToolSettings.instance;

        [MenuItem("HeroTower/Map Tools/Wall Sorting Prefab Tool")]
        public static void Open()
        {
            var window = GetWindow<WallSortingPrefabToolWindow>("Wall Sorting");
            window.minSize = new Vector2(520f, 520f);
        }

        private void OnGUI()
        {
            var settings = Settings;

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Wall Sorting Prefab Tool", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Edits map prefab assets directly. It scans child SpriteRenderers, matches sprites from the configured MapBlockDataSO list, then sets Sorting Layer and isometric Sorting Order from the block anchor.",
                MessageType.Info);

            DrawSelectionShortcuts(settings);
            EditorGUILayout.Space(8);
            DrawWallBlocks(settings);
            EditorGUILayout.Space(8);
            DrawDecoBlocks(settings);
            EditorGUILayout.Space(8);
            DrawLampBlocks(settings);
            EditorGUILayout.Space(8);
            DrawTargets(settings);
            EditorGUILayout.Space(8);
            DrawNodeColliderOptions(settings);
            EditorGUILayout.Space(8);
            DrawSortingOptions(settings);
            EditorGUILayout.Space(8);
            DrawDecoSortingOptions(settings);
            EditorGUILayout.Space(8);
            DrawLampVfxOptions(settings);
            EditorGUILayout.Space(8);
            DrawActions(settings);
            DrawReports();

            EditorGUILayout.EndScrollView();

            if (GUI.changed)
                settings.SaveSettings();
        }

        private void DrawSelectionShortcuts(WallSortingPrefabToolSettings settings)
        {
            EditorGUILayout.LabelField("Selection Shortcuts", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Select multiple MapBlockDataSO assets and map prefabs/MapGraphSO assets in Project or Hierarchy, then add them in one click.",
                MessageType.None);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Add Selection As Wall/Targets", GUILayout.Height(28)))
            {
                var result = AddCurrentSelection(settings, BlockSelectionMode.Wall);
                ShowNotification(new GUIContent(
                    $"Added wall blocks: {result.addedBlocks}, targets: {result.addedTargets}, skipped: {result.skipped}"));
            }

            if (GUILayout.Button("Add Selection As Deco/Targets", GUILayout.Height(28)))
            {
                var result = AddCurrentSelection(settings, BlockSelectionMode.Deco);
                ShowNotification(new GUIContent(
                    $"Added deco blocks: {result.addedBlocks}, targets: {result.addedTargets}, skipped: {result.skipped}"));
            }

            if (GUILayout.Button("Add Selection As Lamp/Targets", GUILayout.Height(28)))
            {
                var result = AddCurrentSelection(settings, BlockSelectionMode.Lamp);
                ShowNotification(new GUIContent(
                    $"Added lamp blocks: {result.addedBlocks}, targets: {result.addedTargets}, skipped: {result.skipped}"));
            }

            if (GUILayout.Button("Clean Duplicates", GUILayout.Height(28), GUILayout.Width(130)))
            {
                var removedBlocks = RemoveDuplicateReferences(settings.wallBlocks);
                var removedDecoBlocks = RemoveDuplicateReferences(settings.decoBlocks);
                var removedLampBlocks = RemoveDuplicateReferences(settings.lampBlocks);
                var removedTargets = RemoveDuplicateReferences(settings.targets);
                ShowNotification(new GUIContent(
                    $"Removed duplicates - wall: {removedBlocks}, deco: {removedDecoBlocks}, lamp: {removedLampBlocks}, targets: {removedTargets}"));
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawWallBlocks(WallSortingPrefabToolSettings settings)
        {
            EditorGUILayout.LabelField("Wall Blocks", EditorStyles.boldLabel);
            var validCount = settings.wallBlocks.Count(x => x != null);

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.BeginHorizontal();
            settings.showWallBlockList = EditorGUILayout.Foldout(
                settings.showWallBlockList,
                $"Selected Wall Blocks ({validCount}/{settings.wallBlocks.Count})",
                true);

            if (GUILayout.Button("Clean", GUILayout.Width(62)))
            {
                settings.wallBlocks.RemoveAll(x => x == null);
                RemoveDuplicateReferences(settings.wallBlocks);
            }

            EditorGUILayout.EndHorizontal();

            if (settings.showWallBlockList)
            {
                DrawList(
                    settings.wallBlocks,
                    "Add Wall Block Slot",
                    value => (MapBlockDataSO)EditorGUILayout.ObjectField(value, typeof(MapBlockDataSO), false));
            }
            else
            {
                EditorGUILayout.LabelField(
                    "List is folded to keep the tool compact. Use the foldout to edit individual blocks.",
                    EditorStyles.miniLabel);
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Add Selected MapBlockDataSO"))
            {
                foreach (var block in Selection.objects.OfType<MapBlockDataSO>())
                    AddUnique(settings.wallBlocks, block);

                RemoveDuplicateReferences(settings.wallBlocks);
            }

            if (GUILayout.Button("Remove Null Blocks"))
                settings.wallBlocks.RemoveAll(x => x == null);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void DrawDecoBlocks(WallSortingPrefabToolSettings settings)
        {
            EditorGUILayout.LabelField("Deco Blocks", EditorStyles.boldLabel);
            var validCount = settings.decoBlocks.Count(x => x != null);

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.BeginHorizontal();
            settings.showDecoBlockList = EditorGUILayout.Foldout(
                settings.showDecoBlockList,
                $"Selected Deco Blocks ({validCount}/{settings.decoBlocks.Count})",
                true);

            if (GUILayout.Button("Clean", GUILayout.Width(62)))
            {
                settings.decoBlocks.RemoveAll(x => x == null);
                RemoveDuplicateReferences(settings.decoBlocks);
            }

            EditorGUILayout.EndHorizontal();

            if (settings.showDecoBlockList)
            {
                DrawList(
                    settings.decoBlocks,
                    "Add Deco Block Slot",
                    value => (MapBlockDataSO)EditorGUILayout.ObjectField(value, typeof(MapBlockDataSO), false));
            }
            else
            {
                EditorGUILayout.LabelField(
                    "List is folded to keep the tool compact. Use the foldout to edit individual blocks.",
                    EditorStyles.miniLabel);
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Add Selected MapBlockDataSO As Deco"))
            {
                foreach (var block in Selection.objects.OfType<MapBlockDataSO>())
                    AddUnique(settings.decoBlocks, block);

                RemoveDuplicateReferences(settings.decoBlocks);
            }

            if (GUILayout.Button("Remove Null Deco Blocks"))
                settings.decoBlocks.RemoveAll(x => x == null);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void DrawLampBlocks(WallSortingPrefabToolSettings settings)
        {
            EditorGUILayout.LabelField("Lamp Blocks", EditorStyles.boldLabel);
            var validCount = settings.lampBlocks.Count(x => x != null);

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.BeginHorizontal();
            settings.showLampBlockList = EditorGUILayout.Foldout(
                settings.showLampBlockList,
                $"Selected Lamp Blocks ({validCount}/{settings.lampBlocks.Count})",
                true);

            if (GUILayout.Button("Clean", GUILayout.Width(62)))
            {
                settings.lampBlocks.RemoveAll(x => x == null);
                RemoveDuplicateReferences(settings.lampBlocks);
            }

            EditorGUILayout.EndHorizontal();

            if (settings.showLampBlockList)
            {
                DrawList(
                    settings.lampBlocks,
                    "Add Lamp Block Slot",
                    value => (MapBlockDataSO)EditorGUILayout.ObjectField(value, typeof(MapBlockDataSO), false));
            }
            else
            {
                EditorGUILayout.LabelField(
                    "List is folded to keep the tool compact. Use the foldout to edit individual blocks.",
                    EditorStyles.miniLabel);
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Add Selected MapBlockDataSO As Lamp"))
            {
                foreach (var block in Selection.objects.OfType<MapBlockDataSO>())
                    AddUnique(settings.lampBlocks, block);

                RemoveDuplicateReferences(settings.lampBlocks);
            }

            if (GUILayout.Button("Remove Null Lamp Blocks"))
                settings.lampBlocks.RemoveAll(x => x == null);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void DrawTargets(WallSortingPrefabToolSettings settings)
        {
            EditorGUILayout.LabelField("Targets", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Accepts prefab GameObjects, MapController components, MapGraphSO assets, or prefab instances in the scene. Prefab instances resolve to their source prefab asset.",
                MessageType.None);

            DrawList(
                settings.targets,
                "Add Target Slot",
                value => EditorGUILayout.ObjectField(value, typeof(UnityEngine.Object), true));

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Add Selected Objects"))
            {
                foreach (var target in Selection.objects)
                {
                    if (IsSupportedTarget(target))
                        AddUnique(settings.targets, target);
                }
            }

            if (GUILayout.Button("Remove Null Targets"))
                settings.targets.RemoveAll(x => x == null);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawNodeColliderOptions(WallSortingPrefabToolSettings settings)
        {
            EditorGUILayout.LabelField("Node Colliders", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Scans MapNode components in the selected target prefab(s), then sets Collider2D.offset on the same GameObject as each node.",
                MessageType.None);

            settings.nodeColliderOffset = EditorGUILayout.Vector2Field("Collider Offset", settings.nodeColliderOffset);
            settings.logChangedNodeColliders = EditorGUILayout.ToggleLeft(
                "Log changed node colliders",
                settings.logChangedNodeColliders);

            var canRun = settings.targets.Any(x => x != null);
            using (new EditorGUI.DisabledScope(!canRun))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Preview Node Collider Offset"))
                    ProcessNodeColliderTargets(settings, dryRun: true);

                if (GUILayout.Button("Apply Node Collider Offset"))
                {
                    if (EditorUtility.DisplayDialog(
                            "Apply Node Collider Offset",
                            "This will edit and save prefab assets directly. Continue?",
                            "Apply",
                            "Cancel"))
                    {
                        ProcessNodeColliderTargets(settings, dryRun: false);
                    }
                }

                EditorGUILayout.EndHorizontal();
            }
        }

        private void DrawSortingOptions(WallSortingPrefabToolSettings settings)
        {
            EditorGUILayout.LabelField("Wall Sorting", EditorStyles.boldLabel);
            settings.sortingLayerName = DrawSortingLayerPopup("Sorting Layer", settings.sortingLayerName);
            settings.useBlockAnchorOffset = EditorGUILayout.ToggleLeft(
                "Use MapBlockDataSO anchorOffset for sort point",
                settings.useBlockAnchorOffset);
            settings.includeInactive = EditorGUILayout.ToggleLeft("Include inactive renderers", settings.includeInactive);
            settings.logChangedRenderers = EditorGUILayout.ToggleLeft("Log changed renderers", settings.logChangedRenderers);

            _showAdvanced = EditorGUILayout.Foldout(_showAdvanced, "Advanced Formula", true);
            if (!_showAdvanced) return;

            EditorGUI.indentLevel++;
            settings.baseOrder = EditorGUILayout.IntField("Base Order", settings.baseOrder);
            settings.yMultiplier = Mathf.Max(1, EditorGUILayout.IntField("Y Multiplier", settings.yMultiplier));
            settings.xTieBreakMultiplier = EditorGUILayout.FloatField("X Tie Break", settings.xTieBreakMultiplier);
            settings.orderOffset = EditorGUILayout.IntField("Order Offset", settings.orderOffset);
            EditorGUI.indentLevel--;
        }

        private void DrawDecoSortingOptions(WallSortingPrefabToolSettings settings)
        {
            EditorGUILayout.LabelField("Deco Sorting", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Deco sorting uses a fixed Sorting Layer and Sorting Order. It does not calculate order from world position.",
                MessageType.None);

            settings.decoSortingLayerName = DrawSortingLayerPopup("Deco Sorting Layer", settings.decoSortingLayerName);
            settings.decoSortingOrder = EditorGUILayout.IntField("Deco Sorting Order", settings.decoSortingOrder);
            settings.logChangedDecoRenderers = EditorGUILayout.ToggleLeft(
                "Log changed deco renderers",
                settings.logChangedDecoRenderers);

            var canRun = settings.decoBlocks.Any(x => x != null && x.sprite != null)
                         && settings.targets.Any(x => x != null);

            using (new EditorGUI.DisabledScope(!canRun))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Preview Deco Sorting", GUILayout.Height(28)))
                    ProcessDecoTargets(settings, dryRun: true);

                if (GUILayout.Button("Apply Deco Sorting", GUILayout.Height(28)))
                {
                    if (EditorUtility.DisplayDialog(
                            "Apply Deco Sorting",
                            "This will edit and save prefab assets directly. Continue?",
                            "Apply",
                            "Cancel"))
                    {
                        ProcessDecoTargets(settings, dryRun: false);
                    }
                }

                EditorGUILayout.EndHorizontal();
            }

            if (!canRun)
                EditorGUILayout.HelpBox("Need at least 1 Deco Block with a sprite and 1 Target.", MessageType.None);
        }

        private void DrawLampVfxOptions(WallSortingPrefabToolSettings settings)
        {
            EditorGUILayout.LabelField("Lamp VFX", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Matches Lamp Blocks by SpriteRenderer.sprite, then adds or updates a nested prefab VFX as a direct child of each matched lamp object.",
                MessageType.None);

            settings.lampVfxPrefab = (GameObject)EditorGUILayout.ObjectField(
                "VFX Prefab",
                settings.lampVfxPrefab,
                typeof(GameObject),
                false);
            settings.lampVfxLocalPosition = EditorGUILayout.Vector3Field(
                "Local Position",
                settings.lampVfxLocalPosition);
            settings.lampVfxLocalRotation = EditorGUILayout.Vector3Field(
                "Local Rotation",
                settings.lampVfxLocalRotation);
            settings.lampVfxLocalScale = EditorGUILayout.Vector3Field(
                "Local Scale",
                settings.lampVfxLocalScale);
            settings.logChangedLampVfx = EditorGUILayout.ToggleLeft(
                "Log changed lamp VFX",
                settings.logChangedLampVfx);

            var canRun = settings.lampBlocks.Any(x => x != null && x.sprite != null)
                         && settings.targets.Any(x => x != null)
                         && IsPrefabAsset(settings.lampVfxPrefab);

            using (new EditorGUI.DisabledScope(!canRun))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Preview Add VFX Lamp", GUILayout.Height(28)))
                    ProcessLampVfxTargets(settings, dryRun: true);

                if (GUILayout.Button("Apply Add VFX Lamp", GUILayout.Height(28)))
                {
                    if (EditorUtility.DisplayDialog(
                            "Apply Add VFX Lamp",
                            "This will edit and save prefab assets directly. Continue?",
                            "Apply",
                            "Cancel"))
                    {
                        ProcessLampVfxTargets(settings, dryRun: false);
                    }
                }

                EditorGUILayout.EndHorizontal();
            }

            if (!canRun)
                EditorGUILayout.HelpBox(
                    "Need at least 1 Lamp Block with a sprite, 1 Target, and a prefab asset in VFX Prefab.",
                    MessageType.None);
        }

        private void DrawActions(WallSortingPrefabToolSettings settings)
        {
            var canRun = settings.wallBlocks.Any(x => x != null && x.sprite != null)
                         && settings.targets.Any(x => x != null);

            using (new EditorGUI.DisabledScope(!canRun))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Preview", GUILayout.Height(30)))
                    ProcessTargets(settings, dryRun: true);

                if (GUILayout.Button("Apply To Prefab(s)", GUILayout.Height(30)))
                {
                    if (EditorUtility.DisplayDialog(
                            "Apply Wall Sorting",
                            "This will edit and save prefab assets directly. Continue?",
                            "Apply",
                            "Cancel"))
                    {
                        ProcessTargets(settings, dryRun: false);
                    }
                }

                EditorGUILayout.EndHorizontal();
            }

            if (!canRun)
                EditorGUILayout.HelpBox("Need at least 1 Wall Block with a sprite and 1 Target.", MessageType.Warning);
        }

        private void DrawReports()
        {
            if (_lastReports.Count == 0) return;

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Last Result", EditorStyles.boldLabel);

            foreach (var report in _lastReports)
            {
                var type = report.success ? MessageType.None : MessageType.Warning;
                EditorGUILayout.HelpBox(report.ToSummary(), type);

                if (report.messages.Count == 0) continue;

                EditorGUI.indentLevel++;
                foreach (var message in report.messages)
                    EditorGUILayout.LabelField(message, EditorStyles.miniLabel);
                EditorGUI.indentLevel--;
            }
        }

        private void ProcessTargets(WallSortingPrefabToolSettings settings, bool dryRun)
        {
            _lastReports.Clear();

            if (!SortingLayerExists(settings.sortingLayerName))
            {
                _lastReports.Add(ProcessReport.Failed(
                    "Sorting Layer",
                    $"Sorting Layer '{settings.sortingLayerName}' does not exist."));
                return;
            }

            var lookup = BuildBlockLookup(settings.wallBlocks, out var lookupMessages);
            if (lookup.Count == 0)
            {
                _lastReports.Add(ProcessReport.Failed("Wall Blocks", "No valid MapBlockDataSO with sprite."));
                return;
            }

            foreach (var target in settings.targets.Where(x => x != null))
            {
                var report = ProcessTarget(settings, lookup, target, dryRun);
                report.messages.InsertRange(0, lookupMessages);
                _lastReports.Add(report);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private void ProcessDecoTargets(WallSortingPrefabToolSettings settings, bool dryRun)
        {
            _lastReports.Clear();

            if (!SortingLayerExists(settings.decoSortingLayerName))
            {
                _lastReports.Add(ProcessReport.Failed(
                    "Deco Sorting Layer",
                    $"Sorting Layer '{settings.decoSortingLayerName}' does not exist."));
                return;
            }

            var lookup = BuildBlockLookup(settings.decoBlocks, out var lookupMessages);
            if (lookup.Count == 0)
            {
                _lastReports.Add(ProcessReport.Failed("Deco Blocks", "No valid MapBlockDataSO with sprite."));
                return;
            }

            foreach (var target in settings.targets.Where(x => x != null))
            {
                var report = ProcessDecoTarget(settings, lookup, target, dryRun);
                report.messages.InsertRange(0, lookupMessages);
                _lastReports.Add(report);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private void ProcessNodeColliderTargets(WallSortingPrefabToolSettings settings, bool dryRun)
        {
            _lastReports.Clear();

            foreach (var target in settings.targets.Where(x => x != null))
                _lastReports.Add(ProcessNodeColliderTarget(settings, target, dryRun));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private void ProcessLampVfxTargets(WallSortingPrefabToolSettings settings, bool dryRun)
        {
            _lastReports.Clear();

            if (!IsPrefabAsset(settings.lampVfxPrefab))
            {
                _lastReports.Add(ProcessReport.Failed("Lamp VFX", "VFX Prefab must be a prefab asset."));
                return;
            }

            var lookup = BuildBlockLookup(settings.lampBlocks, out var lookupMessages);
            if (lookup.Count == 0)
            {
                _lastReports.Add(ProcessReport.Failed("Lamp Blocks", "No valid Lamp MapBlockDataSO with sprite."));
                return;
            }

            foreach (var target in settings.targets.Where(x => x != null))
            {
                var report = ProcessLampVfxTarget(settings, lookup, target, dryRun);
                report.messages.InsertRange(0, lookupMessages);
                _lastReports.Add(report);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static ProcessReport ProcessTarget(
            WallSortingPrefabToolSettings settings,
            IReadOnlyDictionary<Sprite, MapBlockDataSO> blockLookup,
            UnityEngine.Object target,
            bool dryRun)
        {
            var report = new ProcessReport
            {
                operationName = "Wall Sorting",
                targetName = target != null ? target.name : "Null Target",
                success = false,
                dryRun = dryRun
            };

            if (!TryGetPrefabPath(target, out var prefabPath))
            {
                report.messages.Add("Could not resolve a prefab asset path. Select a prefab asset, prefab instance, MapController, or MapGraphSO with MapPrefabEditor.");
                return report;
            }

            report.prefabPath = prefabPath;

            GameObject prefabRoot = null;
            try
            {
                prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
                ProcessPrefabRoot(settings, blockLookup, prefabRoot, report, dryRun);

                if (!dryRun && report.changedRenderers > 0)
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);

                report.success = true;
            }
            catch (Exception ex)
            {
                report.messages.Add(ex.Message);
            }
            finally
            {
                if (prefabRoot != null)
                    PrefabUtility.UnloadPrefabContents(prefabRoot);
            }

            return report;
        }

        private static ProcessReport ProcessDecoTarget(
            WallSortingPrefabToolSettings settings,
            IReadOnlyDictionary<Sprite, MapBlockDataSO> blockLookup,
            UnityEngine.Object target,
            bool dryRun)
        {
            var report = new ProcessReport
            {
                operationName = "Deco Sorting",
                targetName = target != null ? target.name : "Null Target",
                success = false,
                dryRun = dryRun
            };

            if (!TryGetPrefabPath(target, out var prefabPath))
            {
                report.messages.Add("Could not resolve a prefab asset path. Select a prefab asset, prefab instance, MapController, or MapGraphSO with MapPrefabEditor.");
                return report;
            }

            report.prefabPath = prefabPath;

            GameObject prefabRoot = null;
            try
            {
                prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
                ProcessDecoPrefabRoot(settings, blockLookup, prefabRoot, report, dryRun);

                if (!dryRun && report.changedRenderers > 0)
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);

                report.success = true;
            }
            catch (Exception ex)
            {
                report.messages.Add(ex.Message);
            }
            finally
            {
                if (prefabRoot != null)
                    PrefabUtility.UnloadPrefabContents(prefabRoot);
            }

            return report;
        }

        private static ProcessReport ProcessNodeColliderTarget(
            WallSortingPrefabToolSettings settings,
            UnityEngine.Object target,
            bool dryRun)
        {
            var report = new ProcessReport
            {
                operationName = "Node Colliders",
                targetName = target != null ? target.name : "Null Target",
                success = false,
                dryRun = dryRun
            };

            if (!TryGetPrefabPath(target, out var prefabPath))
            {
                report.messages.Add("Could not resolve a prefab asset path. Select a prefab asset, prefab instance, MapController, or MapGraphSO with MapPrefabEditor.");
                return report;
            }

            report.prefabPath = prefabPath;

            GameObject prefabRoot = null;
            try
            {
                prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
                ProcessNodeCollidersInPrefab(settings, prefabRoot, report, dryRun);

                if (!dryRun && report.changedNodeColliders > 0)
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);

                report.success = true;
            }
            catch (Exception ex)
            {
                report.messages.Add(ex.Message);
            }
            finally
            {
                if (prefabRoot != null)
                    PrefabUtility.UnloadPrefabContents(prefabRoot);
            }

            return report;
        }

        private static ProcessReport ProcessLampVfxTarget(
            WallSortingPrefabToolSettings settings,
            IReadOnlyDictionary<Sprite, MapBlockDataSO> blockLookup,
            UnityEngine.Object target,
            bool dryRun)
        {
            var report = new ProcessReport
            {
                operationName = "Lamp VFX",
                targetName = target != null ? target.name : "Null Target",
                success = false,
                dryRun = dryRun
            };

            if (!TryGetPrefabPath(target, out var prefabPath))
            {
                report.messages.Add("Could not resolve a prefab asset path. Select a prefab asset, prefab instance, MapController, or MapGraphSO with MapPrefabEditor.");
                return report;
            }

            report.prefabPath = prefabPath;

            GameObject prefabRoot = null;
            try
            {
                prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
                ProcessLampVfxInPrefab(settings, blockLookup, prefabRoot, report, dryRun);

                if (!dryRun && report.changedLampVfx > 0)
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);

                report.success = true;
            }
            catch (Exception ex)
            {
                report.messages.Add(ex.Message);
            }
            finally
            {
                if (prefabRoot != null)
                    PrefabUtility.UnloadPrefabContents(prefabRoot);
            }

            return report;
        }

        private static void ProcessPrefabRoot(
            WallSortingPrefabToolSettings settings,
            IReadOnlyDictionary<Sprite, MapBlockDataSO> blockLookup,
            GameObject prefabRoot,
            ProcessReport report,
            bool dryRun)
        {
            var renderers = prefabRoot.GetComponentsInChildren<SpriteRenderer>(settings.includeInactive);
            report.scannedRenderers = renderers.Length;

            foreach (var renderer in renderers)
            {
                if (renderer == null || renderer.sprite == null) continue;
                if (!blockLookup.TryGetValue(renderer.sprite, out var block)) continue;

                report.matchedRenderers++;

                var sortPoint = GetSortPoint(renderer, block, settings.useBlockAnchorOffset);
                var sortingOrder = ComputeSortingOrder(settings, sortPoint);
                var shouldChange = renderer.sortingLayerName != settings.sortingLayerName
                                   || renderer.sortingOrder != sortingOrder;

                if (!shouldChange) continue;

                report.changedRenderers++;

                if (settings.logChangedRenderers)
                {
                    report.messages.Add(
                        $"{renderer.transform.GetHierarchyPath(prefabRoot.transform)} -> {settings.sortingLayerName}:{sortingOrder}");
                }

                if (dryRun) continue;

                renderer.sortingLayerName = settings.sortingLayerName;
                renderer.sortingOrder = sortingOrder;
                EditorUtility.SetDirty(renderer);
            }
        }

        private static void ProcessDecoPrefabRoot(
            WallSortingPrefabToolSettings settings,
            IReadOnlyDictionary<Sprite, MapBlockDataSO> blockLookup,
            GameObject prefabRoot,
            ProcessReport report,
            bool dryRun)
        {
            var renderers = prefabRoot.GetComponentsInChildren<SpriteRenderer>(settings.includeInactive);
            report.scannedRenderers = renderers.Length;

            foreach (var renderer in renderers)
            {
                if (renderer == null || renderer.sprite == null) continue;
                if (!blockLookup.TryGetValue(renderer.sprite, out _)) continue;

                report.matchedRenderers++;

                var shouldChange = renderer.sortingLayerName != settings.decoSortingLayerName
                                   || renderer.sortingOrder != settings.decoSortingOrder;

                if (!shouldChange) continue;

                report.changedRenderers++;

                if (settings.logChangedDecoRenderers)
                {
                    report.messages.Add(
                        $"{renderer.transform.GetHierarchyPath(prefabRoot.transform)} -> {settings.decoSortingLayerName}:{settings.decoSortingOrder}");
                }

                if (dryRun) continue;

                renderer.sortingLayerName = settings.decoSortingLayerName;
                renderer.sortingOrder = settings.decoSortingOrder;
                EditorUtility.SetDirty(renderer);
            }
        }

        private static void ProcessLampVfxInPrefab(
            WallSortingPrefabToolSettings settings,
            IReadOnlyDictionary<Sprite, MapBlockDataSO> blockLookup,
            GameObject prefabRoot,
            ProcessReport report,
            bool dryRun)
        {
            var renderers = prefabRoot.GetComponentsInChildren<SpriteRenderer>(settings.includeInactive);
            report.scannedRenderers = renderers.Length;

            foreach (var renderer in renderers)
            {
                if (renderer == null || renderer.sprite == null) continue;
                if (!blockLookup.TryGetValue(renderer.sprite, out _)) continue;

                report.matchedRenderers++;

                var lampTransform = renderer.transform;
                var existingVfxInstances = FindExistingLampVfxInstances(lampTransform, settings.lampVfxPrefab);
                var keptVfx = SelectLampVfxToKeep(existingVfxInstances, settings);
                var duplicateCount = Mathf.Max(0, existingVfxInstances.Count - 1);
                var needsAdd = keptVfx == null;

                var needsTransformUpdate = keptVfx != null &&
                                           !LampVfxTransformMatches(keptVfx.transform, settings);

                var needsSortingUpdate = keptVfx != null &&
                                         !LampVfxSortingMatches(keptVfx, renderer);

                var needsUpdate = needsTransformUpdate || needsSortingUpdate;

                if (!needsAdd && !needsUpdate && duplicateCount == 0)
                    continue;

                report.changedLampVfx++;
                if (needsAdd)
                    report.addedLampVfx++;
                if (needsUpdate)
                    report.updatedLampVfx++;
                report.removedDuplicateLampVfx += duplicateCount;

                if (settings.logChangedLampVfx)
                {
                    var actions = new List<string>();
                    if (needsAdd)
                        actions.Add("add");
                    if (needsTransformUpdate)
                        actions.Add("update transform");
                    if (needsSortingUpdate)
                        actions.Add("update sorting");
                    if (duplicateCount > 0)
                        actions.Add($"remove duplicate x{duplicateCount}");

                    report.messages.Add(
                        $"{lampTransform.GetHierarchyPath(prefabRoot.transform)} -> {string.Join(", ", actions)} {settings.lampVfxPrefab.name}");
                }

                if (dryRun) continue;

                var vfx = keptVfx;
                if (needsAdd)
                {
                    vfx = PrefabUtility.InstantiatePrefab(settings.lampVfxPrefab, lampTransform) as GameObject;
                    if (vfx == null)
                    {
                        report.messages.Add($"Failed to instantiate VFX prefab for {lampTransform.GetHierarchyPath(prefabRoot.transform)}.");
                        continue;
                    }
                }

                if (vfx != null)
                {
                    if (needsAdd || needsTransformUpdate)
                        ApplyLampVfxTransform(vfx.transform, settings);

                    if (needsAdd || needsSortingUpdate)
                        ApplyLampVfxSorting(vfx, renderer);

                    if (needsAdd || needsUpdate)
                        EditorUtility.SetDirty(vfx);
                }

                RemoveDuplicateLampVfxInstances(existingVfxInstances, vfx);
                EditorUtility.SetDirty(lampTransform.gameObject);
            }
        }

        private static void ProcessNodeCollidersInPrefab(
            WallSortingPrefabToolSettings settings,
            GameObject prefabRoot,
            ProcessReport report,
            bool dryRun)
        {
            var nodes = prefabRoot.GetComponentsInChildren<MapNode>(true);
            report.scannedNodes = nodes.Length;

            foreach (var node in nodes)
            {
                if (node == null) continue;

                var colliders = node.GetComponents<Collider2D>();
                if (colliders == null || colliders.Length == 0)
                {
                    report.nodesWithoutCollider++;
                    continue;
                }

                foreach (var collider in colliders)
                {
                    if (collider == null) continue;

                    report.matchedNodeColliders++;
                    if ((collider.offset - settings.nodeColliderOffset).sqrMagnitude <= 0.000001f)
                        continue;

                    report.changedNodeColliders++;

                    if (settings.logChangedNodeColliders)
                    {
                        report.messages.Add(
                            $"{node.transform.GetHierarchyPath(prefabRoot.transform)} -> offset {settings.nodeColliderOffset}");
                    }

                    if (dryRun) continue;

                    collider.offset = settings.nodeColliderOffset;
                    EditorUtility.SetDirty(collider);
                }
            }
        }

        private static Dictionary<Sprite, MapBlockDataSO> BuildBlockLookup(
            IEnumerable<MapBlockDataSO> blocks,
            out List<string> messages)
        {
            messages = new List<string>();
            var lookup = new Dictionary<Sprite, MapBlockDataSO>();

            foreach (var block in blocks)
            {
                if (block == null || block.sprite == null) continue;

                if (lookup.TryGetValue(block.sprite, out var existing))
                {
                    if (existing != block)
                        messages.Add($"Duplicate sprite '{block.sprite.name}': using '{existing.name}', ignoring '{block.name}'.");
                    continue;
                }

                lookup.Add(block.sprite, block);
            }

            return lookup;
        }

        private static Vector3 GetSortPoint(SpriteRenderer renderer, MapBlockDataSO block, bool useBlockAnchorOffset)
        {
            if (!useBlockAnchorOffset || block == null || renderer.sprite == null)
                return renderer.transform.position;

            var bounds = renderer.sprite.bounds;
            var anchor = block.anchorOffset;

            if (renderer.flipX)
                anchor.x = 1f - anchor.x;

            if (renderer.flipY)
                anchor.y = 1f - anchor.y;

            var localAnchor = new Vector3(
                bounds.min.x + Mathf.Clamp01(anchor.x) * bounds.size.x,
                bounds.min.y + Mathf.Clamp01(anchor.y) * bounds.size.y,
                0f);

            return renderer.transform.TransformPoint(localAnchor);
        }

        private static int ComputeSortingOrder(WallSortingPrefabToolSettings settings, Vector3 worldPosition)
        {
            var yOrder = -worldPosition.y * settings.yMultiplier;
            var xOrder = worldPosition.x * settings.xTieBreakMultiplier;
            return settings.baseOrder + Mathf.RoundToInt(yOrder + xOrder) + settings.orderOffset;
        }

        private static List<GameObject> FindExistingLampVfxInstances(Transform lampTransform, GameObject vfxPrefab)
        {
            var result = new List<GameObject>();
            if (lampTransform == null || vfxPrefab == null)
                return result;

            var prefabPath = AssetDatabase.GetAssetPath(vfxPrefab);
            for (var i = 0; i < lampTransform.childCount; i++)
            {
                var child = lampTransform.GetChild(i);
                if (child == null) continue;

                var childGo = child.gameObject;
                var source = PrefabUtility.GetCorrespondingObjectFromSource(childGo);
                if (source == vfxPrefab)
                {
                    result.Add(childGo);
                    continue;
                }

                var childPrefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(childGo);
                if (!string.IsNullOrEmpty(prefabPath) && childPrefabPath == prefabPath)
                    result.Add(childGo);
            }

            return result;
        }

        private static GameObject SelectLampVfxToKeep(
            IReadOnlyList<GameObject> vfxInstances,
            WallSortingPrefabToolSettings settings)
        {
            if (vfxInstances == null || vfxInstances.Count == 0)
                return null;

            foreach (var vfx in vfxInstances)
            {
                if (vfx != null && LampVfxTransformMatches(vfx.transform, settings))
                    return vfx;
            }

            foreach (var vfx in vfxInstances)
            {
                if (vfx != null)
                    return vfx;
            }

            return null;
        }

        private static void RemoveDuplicateLampVfxInstances(
            IReadOnlyList<GameObject> vfxInstances,
            GameObject keep)
        {
            if (vfxInstances == null || vfxInstances.Count <= 1)
                return;

            foreach (var vfx in vfxInstances)
            {
                if (vfx == null || vfx == keep)
                    continue;

                UnityEngine.Object.DestroyImmediate(vfx);
            }
        }

        private static bool LampVfxTransformMatches(Transform vfxTransform, WallSortingPrefabToolSettings settings)
        {
            if (vfxTransform == null)
                return false;

            return (vfxTransform.localPosition - settings.lampVfxLocalPosition).sqrMagnitude <= 0.000001f
                   && (vfxTransform.localScale - settings.lampVfxLocalScale).sqrMagnitude <= 0.000001f
                   && Quaternion.Angle(vfxTransform.localRotation, Quaternion.Euler(settings.lampVfxLocalRotation)) <= 0.001f;
        }

        private static void ApplyLampVfxTransform(Transform vfxTransform, WallSortingPrefabToolSettings settings)
        {
            if (vfxTransform == null)
                return;

            vfxTransform.localPosition = settings.lampVfxLocalPosition;
            vfxTransform.localEulerAngles = settings.lampVfxLocalRotation;
            vfxTransform.localScale = settings.lampVfxLocalScale;
        }

        private static bool TryGetPrefabPath(UnityEngine.Object target, out string prefabPath)
        {
            prefabPath = null;

            if (!TryGetTargetGameObject(target, out var gameObject))
                return false;

            prefabPath = AssetDatabase.GetAssetPath(gameObject);

            if (string.IsNullOrEmpty(prefabPath) && PrefabUtility.IsPartOfPrefabInstance(gameObject))
                prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(gameObject);

            return !string.IsNullOrEmpty(prefabPath)
                   && prefabPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsSupportedTarget(UnityEngine.Object target)
        {
            return TryGetPrefabPath(target, out _);
        }

        private static bool IsPrefabAsset(GameObject gameObject)
        {
            if (gameObject == null)
                return false;

            var path = AssetDatabase.GetAssetPath(gameObject);
            return !string.IsNullOrEmpty(path)
                   && path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase);
        }

        private static bool TryGetTargetGameObject(UnityEngine.Object target, out GameObject gameObject)
        {
            gameObject = null;

            switch (target)
            {
                case null:
                    return false;
                case MapGraphSO graph when graph.MapPrefabEditor != null:
                    gameObject = graph.MapPrefabEditor.gameObject;
                    return true;
                case GameObject go:
                    gameObject = go;
                    return true;
                case Component component:
                    gameObject = component.gameObject;
                    return true;
                default:
                    return false;
            }
        }

        private static string DrawSortingLayerPopup(string label, string currentName)
        {
            var layers = SortingLayer.layers;
            if (layers == null || layers.Length == 0)
                return currentName;

            var names = layers.Select(x => x.name).ToArray();
            var selected = Mathf.Max(0, Array.IndexOf(names, currentName));
            var next = EditorGUILayout.Popup(label, selected, names);
            return names[Mathf.Clamp(next, 0, names.Length - 1)];
        }

        private static bool SortingLayerExists(string layerName)
        {
            return SortingLayer.layers.Any(x => x.name == layerName);
        }

        private static void DrawList<T>(List<T> list, string addLabel, Func<T, T> drawElement)
        {
            for (var i = 0; i < list.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();
                list[i] = drawElement(list[i]);

                if (GUILayout.Button("-", GUILayout.Width(28)))
                {
                    list.RemoveAt(i);
                    i--;
                }

                EditorGUILayout.EndHorizontal();
            }

            if (GUILayout.Button(addLabel))
                list.Add(default);
        }

        private static void AddUnique<T>(List<T> list, T value) where T : UnityEngine.Object
        {
            if (value == null || list.Contains(value)) return;
            list.Add(value);
        }

        private static SelectionAddResult AddCurrentSelection(
            WallSortingPrefabToolSettings settings,
            BlockSelectionMode blockSelectionMode)
        {
            var result = new SelectionAddResult();
            var blockList = blockSelectionMode switch
            {
                BlockSelectionMode.Deco => settings.decoBlocks,
                BlockSelectionMode.Lamp => settings.lampBlocks,
                _ => settings.wallBlocks
            };

            foreach (var selected in Selection.objects)
            {
                if (selected == null)
                {
                    result.skipped++;
                    continue;
                }

                if (selected is MapBlockDataSO block)
                {
                    if (AddUniqueWithResult(blockList, block))
                        result.addedBlocks++;
                    else
                        result.skipped++;

                    continue;
                }

                if (IsSupportedTarget(selected))
                {
                    if (AddUniqueWithResult(settings.targets, selected))
                        result.addedTargets++;
                    else
                        result.skipped++;

                    continue;
                }

                result.skipped++;
            }

            RemoveDuplicateReferences(blockList);
            RemoveDuplicateReferences(settings.targets);
            settings.SaveSettings();
            return result;
        }

        private static bool AddUniqueWithResult<T>(List<T> list, T value) where T : UnityEngine.Object
        {
            if (value == null || list.Contains(value)) return false;
            list.Add(value);
            return true;
        }

        private static int RemoveDuplicateReferences<T>(List<T> list) where T : UnityEngine.Object
        {
            var removed = 0;
            var seen = new HashSet<T>();

            for (var i = 0; i < list.Count; i++)
            {
                var item = list[i];
                if (item == null) continue;

                if (seen.Add(item)) continue;

                list.RemoveAt(i);
                i--;
                removed++;
            }

            return removed;
        }
        
        private static bool LampVfxSortingMatches(GameObject vfxRoot, SpriteRenderer parentRenderer)
        {
            if (vfxRoot == null || parentRenderer == null)
                return false;

            var particleRenderers = vfxRoot.GetComponentsInChildren<ParticleSystemRenderer>(true);
            if (particleRenderers == null || particleRenderers.Length == 0)
                return true;

            var targetLayerName = parentRenderer.sortingLayerName;
            var targetOrder = parentRenderer.sortingOrder + 1;

            foreach (var particleRenderer in particleRenderers)
            {
                if (particleRenderer == null) continue;

                if (particleRenderer.sortingLayerName != targetLayerName ||
                    particleRenderer.sortingOrder != targetOrder)
                {
                    return false;
                }
            }

            return true;
        }

        private static void ApplyLampVfxSorting(GameObject vfxRoot, SpriteRenderer parentRenderer)
        {
            if (vfxRoot == null || parentRenderer == null)
                return;

            var targetLayerName = parentRenderer.sortingLayerName;
            var targetOrder = parentRenderer.sortingOrder + 1;

            var particleRenderers = vfxRoot.GetComponentsInChildren<ParticleSystemRenderer>(true);

            foreach (var particleRenderer in particleRenderers)
            {
                if (particleRenderer == null) continue;

                particleRenderer.sortingLayerName = targetLayerName;
                particleRenderer.sortingOrder = targetOrder;

                EditorUtility.SetDirty(particleRenderer);
            }
        }

        private struct SelectionAddResult
        {
            public int addedBlocks;
            public int addedTargets;
            public int skipped;
        }

        private enum BlockSelectionMode
        {
            Wall,
            Deco,
            Lamp
        }

        private sealed class ProcessReport
        {
            public string targetName;
            public string prefabPath;
            public string operationName = "Wall Sorting";
            public int scannedRenderers;
            public int matchedRenderers;
            public int changedRenderers;
            public int scannedNodes;
            public int matchedNodeColliders;
            public int changedNodeColliders;
            public int nodesWithoutCollider;
            public int addedLampVfx;
            public int updatedLampVfx;
            public int removedDuplicateLampVfx;
            public int changedLampVfx;
            public bool success;
            public bool dryRun;
            public readonly List<string> messages = new();

            public static ProcessReport Failed(string targetName, string message)
            {
                var report = new ProcessReport
                {
                    targetName = targetName,
                    success = false
                };
                report.messages.Add(message);
                return report;
            }

            public string ToSummary()
            {
                if (!success)
                    return $"FAILED: {targetName}";

                if (operationName == "Node Colliders")
                {
                    var nodeAction = dryRun ? "Preview" : "Applied";
                    return $"{nodeAction}: {targetName} - Node Colliders\nPath: {prefabPath}\nNodes: {scannedNodes}, Colliders: {matchedNodeColliders}, Nodes without collider: {nodesWithoutCollider}, {(dryRun ? "Would change" : "Changed")}: {changedNodeColliders}";
                }

                if (operationName == "Deco Sorting")
                {
                    var decoAction = dryRun ? "Preview" : "Applied";
                    return $"{decoAction}: {targetName} - Deco Sorting\nPath: {prefabPath}\nScanned: {scannedRenderers}, Matched deco: {matchedRenderers}, {(dryRun ? "Would change" : "Changed")}: {changedRenderers}";
                }

                if (operationName == "Lamp VFX")
                {
                    var lampAction = dryRun ? "Preview" : "Applied";
                    return $"{lampAction}: {targetName} - Lamp VFX\nPath: {prefabPath}\nScanned: {scannedRenderers}, Matched lamps: {matchedRenderers}, {(dryRun ? "Would change" : "Changed")}: {changedLampVfx}, Add: {addedLampVfx}, Update: {updatedLampVfx}, Remove duplicate: {removedDuplicateLampVfx}";
                }

                var action = dryRun ? "Preview" : "Applied";
                return $"{action}: {targetName} - Wall Sorting\nPath: {prefabPath}\nScanned: {scannedRenderers}, Matched walls: {matchedRenderers}, {(dryRun ? "Would change" : "Changed")}: {changedRenderers}";
            }
        }
    }

    internal static class TransformPathExtensions
    {
        public static string GetHierarchyPath(this Transform transform, Transform root)
        {
            if (transform == null) return string.Empty;
            if (transform == root) return transform.name;

            var stack = new Stack<string>();
            var current = transform;
            while (current != null)
            {
                stack.Push(current.name);
                if (current == root) break;
                current = current.parent;
            }

            return string.Join("/", stack);
        }
    }
    
}
#endif
