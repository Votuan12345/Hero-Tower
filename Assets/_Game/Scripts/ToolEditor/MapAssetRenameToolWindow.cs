#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using HeroTower.Level;
using HeroTower.Map;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor
{
    public class MapAssetRenameToolWindow : EditorWindow
    {
        private class RenameEntry
        {
            public GameObject prefab;
            public string levelNumber;

            public MapGraphSO mapGraph;
            public string graphError;

            public LevelConfigSO levelConfig;
            public string levelError;

            public MapLayoutSO mapLayout;
            public bool mapLayoutAutoMatched;
            public string layoutInfo;
        }

        private readonly List<RenameEntry> _entries = new();
        private Vector2 _scroll;

        [MenuItem("HeroTower/Map Asset Rename Tool")]
        public static void Open()
        {
            var w = GetWindow<MapAssetRenameToolWindow>("Map Asset Rename");
            w.minSize = new Vector2(560f, 400f);
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Map Asset Rename Tool", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Đổi tên MapGraphSO/LevelConfigSO/MapLayoutSO theo số ở cuối tên Prefab.\n" +
                "VD: Map_Level1 → MapGraph_Layout_1 / Level_1 / MapLayout_1.",
                MessageType.Info);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Add Selected Prefabs")) AddSelectedPrefabs();
                if (GUILayout.Button("Detect All")) DetectAll();
                if (GUILayout.Button("Clear List")) _entries.Clear();
            }

            GUILayout.Space(6);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            for (var i = _entries.Count - 1; i >= 0; i--)
                DrawEntry(_entries[i], i);
            EditorGUILayout.EndScrollView();

            GUILayout.Space(6);
            EditorGUI.BeginDisabledGroup(!HasAnyApplicableEntry());
            if (GUILayout.Button("Apply Rename", GUILayout.Height(32)))
                ApplyRename();
            EditorGUI.EndDisabledGroup();
        }

        private void AddSelectedPrefabs()
        {
            foreach (var obj in Selection.objects)
            {
                if (obj is not GameObject go) continue;
                if (PrefabUtility.GetPrefabAssetType(go) == PrefabAssetType.NotAPrefab) continue;
                if (_entries.Exists(e => e.prefab == go)) continue;

                _entries.Add(new RenameEntry { prefab = go });
            }
            DetectAll();
        }

        private void DetectAll()
        {
            foreach (var entry in _entries)
                DetectEntry(entry);
        }

        private void DetectEntry(RenameEntry entry)
        {
            entry.graphError = null;
            entry.levelError = null;
            entry.mapGraph = null;
            entry.levelConfig = null;
            entry.mapLayout = null;
            entry.mapLayoutAutoMatched = false;
            entry.layoutInfo = null;

            if (entry.prefab == null) return;

            if (!TryExtractTrailingNumber(entry.prefab.name, out entry.levelNumber))
            {
                entry.graphError = $"Không tìm thấy số ở cuối tên prefab '{entry.prefab.name}'.";
                return;
            }

            var graphMatches = FindAssets<MapGraphSO>("t:MapGraphSO",
                g => g.MapPrefabEditor != null && g.MapPrefabEditor.gameObject == entry.prefab);

            if (graphMatches.Count == 0)
            {
                entry.graphError = "Không tìm thấy MapGraphSO nào ref prefab này (mapPrefabEditor).";
            }
            else if (graphMatches.Count > 1)
            {
                entry.graphError = "Nhiều MapGraphSO cùng ref prefab này: " +
                                    string.Join(", ", graphMatches.Select(g => g.name));
            }
            else
            {
                entry.mapGraph = graphMatches[0];

                var levelMatches = FindAssets<LevelConfigSO>("t:LevelConfigSO",
                    l => l.mapGraphSO == entry.mapGraph);

                if (levelMatches.Count == 0)
                    entry.levelError = "Không tìm thấy LevelConfigSO nào ref MapGraphSO này.";
                else if (levelMatches.Count > 1)
                    entry.levelError = "Nhiều LevelConfigSO cùng ref MapGraphSO này: " +
                                        string.Join(", ", levelMatches.Select(l => l.name));
                else
                    entry.levelConfig = levelMatches[0];
            }

            var layoutMatches = FindAssets<MapLayoutSO>("t:MapLayoutSO",
                l => TryExtractTrailingNumber(l.name, out var n) && n == entry.levelNumber);

            if (layoutMatches.Count == 1)
            {
                entry.mapLayout = layoutMatches[0];
                entry.mapLayoutAutoMatched = true;
                entry.layoutInfo = "(auto — kiểm tra lại trước khi Apply)";
            }
            else if (layoutMatches.Count > 1)
            {
                entry.layoutInfo = "Nhiều MapLayoutSO khớp số " + entry.levelNumber + " — chọn tay bên dưới.";
            }
            else
            {
                entry.layoutInfo = "Không tự tìm được — kéo tay vào ô bên dưới.";
            }
        }

        private void DrawEntry(RenameEntry entry, int index)
        {
            EditorGUILayout.BeginVertical("box");

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.ObjectField(entry.prefab, typeof(GameObject), false);
                if (GUILayout.Button("Remove", GUILayout.Width(70)))
                {
                    _entries.RemoveAt(index);
                    EditorGUILayout.EndVertical();
                    return;
                }
            }

            if (!string.IsNullOrEmpty(entry.graphError))
            {
                EditorGUILayout.HelpBox(entry.graphError, MessageType.Error);
            }
            else if (entry.mapGraph != null)
            {
                var newName = $"MapGraph_Layout_{entry.levelNumber}";
                EditorGUILayout.LabelField("MapGraph", $"{entry.mapGraph.name}  →  {newName}");
            }

            if (!string.IsNullOrEmpty(entry.levelError))
            {
                EditorGUILayout.HelpBox(entry.levelError, MessageType.Error);
            }
            else if (entry.levelConfig != null)
            {
                var newName = $"Level_{entry.levelNumber}";
                EditorGUILayout.LabelField("LevelConfig", $"{entry.levelConfig.name}  →  {newName}");
            }

            if (!string.IsNullOrEmpty(entry.layoutInfo))
                EditorGUILayout.HelpBox(entry.layoutInfo, MessageType.None);

            entry.mapLayout = (MapLayoutSO)EditorGUILayout.ObjectField(
                "MapLayout", entry.mapLayout, typeof(MapLayoutSO), false);

            if (entry.mapLayout != null)
            {
                var newName = $"MapLayout_{entry.levelNumber}";
                EditorGUILayout.LabelField(" ", $"{entry.mapLayout.name}  →  {newName}");
            }

            EditorGUILayout.EndVertical();
        }

        private bool HasAnyApplicableEntry()
        {
            return _entries.Exists(e => e.mapGraph != null || e.levelConfig != null || e.mapLayout != null);
        }

        private void ApplyRename()
        {
            var plannedNames = new HashSet<string>();
            foreach (var entry in _entries)
            {
                if (entry.mapGraph != null) plannedNames.Add($"MapGraph_Layout_{entry.levelNumber}");
                if (entry.levelConfig != null) plannedNames.Add($"Level_{entry.levelNumber}");
                if (entry.mapLayout != null) plannedNames.Add($"MapLayout_{entry.levelNumber}");
            }

            if (!EditorUtility.DisplayDialog(
                "Apply Rename",
                $"Đổi tên cho {_entries.Count} entry, tổng {plannedNames.Count} asset?",
                "Apply", "Cancel"))
                return;

            var renamedCount = 0;
            var failedCount = 0;

            foreach (var entry in _entries)
            {
                RenameOne(entry.mapGraph, $"MapGraph_Layout_{entry.levelNumber}", ref renamedCount, ref failedCount);
                RenameOne(entry.levelConfig, $"Level_{entry.levelNumber}", ref renamedCount, ref failedCount);
                RenameOne(entry.mapLayout, $"MapLayout_{entry.levelNumber}", ref renamedCount, ref failedCount);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[MapAssetRename] Done. Renamed={renamedCount}, Failed={failedCount}.");
        }

        private static void RenameOne(Object asset, string newName, ref int renamedCount, ref int failedCount)
        {
            if (asset == null) return;
            if (asset.name == newName) return; // already correct, skip silently

            var path = AssetDatabase.GetAssetPath(asset);
            var error = AssetDatabase.RenameAsset(path, newName);
            if (!string.IsNullOrEmpty(error))
            {
                Debug.LogError($"[MapAssetRename] Rename failed for '{path}' → '{newName}': {error}");
                failedCount++;
            }
            else
            {
                renamedCount++;
            }
        }

        private static bool TryExtractTrailingNumber(string name, out string number)
        {
            var match = Regex.Match(name, @"(\d+)$");
            if (match.Success)
            {
                number = match.Value;
                return true;
            }
            number = null;
            return false;
        }

        private static List<T> FindAssets<T>(string filter, System.Func<T, bool> predicate) where T : Object
        {
            var result = new List<T>();
            var guids = AssetDatabase.FindAssets(filter);
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null && predicate(asset))
                    result.Add(asset);
            }
            return result;
        }
    }
}
#endif