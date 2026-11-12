#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor
{
    public sealed class QuickCreateTab
    {
        private const string Pref = "HeroTower.LevelAuthoring.QuickCreate.";
        private const string DefaultReferenceMap = "Assets/_Game/Prefabs/Map/Map_Level20.prefab";
        private static readonly QuickAssetKind[] Kinds = { QuickAssetKind.Level, QuickAssetKind.Graph, QuickAssetKind.Layout, QuickAssetKind.Prefab };
        private static readonly string[] KindLabels = { "Level Config", "Map Graph", "Map Layout", "Map Prefab" };

        private readonly QuickCreateRequest _request = new();
        private QuickCreateResult _lastResult;

        public event Action<QuickCreateResult> Created;

        public QuickCreateTab() => Load();

        public void Draw()
        {
            EditorGUILayout.HelpBox("Tạo khung level mới: Level Config + Map Graph + Map Layout + prefab Map (MapController + node). Không đụng LevelDatabase.", MessageType.Info);

            EditorGUI.BeginChangeCheck();
            _request.Level = Mathf.Max(1, EditorGUILayout.IntField("Level số", _request.Level));
            _request.NodeCount = Mathf.Max(1, EditorGUILayout.IntField("Số node", _request.NodeCount));
            _request.ReferenceMap = (GameObject)EditorGUILayout.ObjectField(
                new GUIContent("Map mẫu", "Chỉ lấy bán kính collider node + PowerDisplay."), _request.ReferenceMap, typeof(GameObject), false);

            GUILayout.Space(6);
            for (int i = 0; i < Kinds.Length; i++)
                DrawRow(Kinds[i], KindLabels[i]);
            if (EditorGUI.EndChangeCheck()) Save();

            GUILayout.Space(4);
            if (GUILayout.Button("Về đường dẫn mặc định", GUILayout.Width(180)))
            {
                _request.Folders = QuickLevelFolders.Default();
                Save();
            }

            GUILayout.Space(8);
            EditorGUI.BeginDisabledGroup(_request.Create.Count == 0);
            if (GUILayout.Button("Tạo", GUILayout.Height(28)))
            {
                _lastResult = QuickLevelCreator.Create(_request);
                if (_lastResult.Ok) Created?.Invoke(_lastResult);
            }
            EditorGUI.EndDisabledGroup();

            DrawResult();
        }

        private void DrawRow(QuickAssetKind kind, string label)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            bool on = EditorGUILayout.ToggleLeft(label, _request.Create.Contains(kind), GUILayout.Width(110));
            if (on) _request.Create.Add(kind); else _request.Create.Remove(kind);
            _request.Folders.Set(kind, EditorGUILayout.TextField(_request.Folders.Get(kind)));
            if (GUILayout.Button("…", GUILayout.Width(26)))
            {
                var picked = PickFolder(_request.Folders.Get(kind));
                if (picked != null)
                {
                    _request.Folders.Set(kind, picked);
                    Save();
                }
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.EndHorizontal();

            var (text, color) = QuickLevelCreator.State(_request, kind) switch
            {
                QuickAssetState.New => ("Mới", new Color(0.4f, 0.85f, 0.4f)),
                QuickAssetState.Exists when on => ("Đã có — sẽ chặn, không ghi đè", new Color(1f, 0.4f, 0.4f)),
                QuickAssetState.Exists => ("Dùng file có sẵn", new Color(0.5f, 0.75f, 1f)),
                _ => ("Thiếu — ref để trống", new Color(1f, 0.8f, 0.3f))
            };
            var style = new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = color } };
            EditorGUILayout.LabelField(QuickLevelBuilder.FileName(kind, _request.Level), text, style);
            EditorGUILayout.EndVertical();
        }

        private void DrawResult()
        {
            if (_lastResult == null) return;
            foreach (var e in _lastResult.Errors) EditorGUILayout.HelpBox(e, MessageType.Error);
            foreach (var w in _lastResult.Warnings) EditorGUILayout.HelpBox(w, MessageType.Warning);
            if (_lastResult.Ok) EditorGUILayout.HelpBox($"Đã tạo Level {_request.Level}. Level Config + Map Layout đã gán vào Level Authoring, prefab đã đặt lên scene ở (0,0,0).", MessageType.Info);
        }

        private static string PickFolder(string current)
        {
            var abs = EditorUtility.OpenFolderPanel("Chọn thư mục", current, string.Empty);
            if (string.IsNullOrEmpty(abs)) return null;
            abs = abs.Replace('\\', '/');
            var dataPath = Application.dataPath.Replace('\\', '/');
            if (abs != dataPath && !abs.StartsWith(dataPath + "/"))
            {
                EditorUtility.DisplayDialog("Tạo nhanh", "Thư mục phải nằm trong Assets.", "OK");
                return null;
            }
            return "Assets" + abs.Substring(dataPath.Length);
        }

        private void Load()
        {
            var d = QuickLevelFolders.Default();
            _request.Level = EditorPrefs.GetInt(Pref + "Number", 81);
            _request.NodeCount = EditorPrefs.GetInt(Pref + "Nodes", 1);
            _request.Folders = new QuickLevelFolders();
            _request.Create = new HashSet<QuickAssetKind>();
            foreach (var kind in Kinds)
            {
                _request.Folders.Set(kind, EditorPrefs.GetString(Pref + kind, d.Get(kind)));
                if (EditorPrefs.GetBool(Pref + "Create." + kind, true)) _request.Create.Add(kind);
            }
            _request.ReferenceMap = AssetDatabase.LoadAssetAtPath<GameObject>(EditorPrefs.GetString(Pref + "RefMap", DefaultReferenceMap));
        }

        private void Save()
        {
            EditorPrefs.SetInt(Pref + "Number", _request.Level);
            EditorPrefs.SetInt(Pref + "Nodes", _request.NodeCount);
            foreach (var kind in Kinds)
            {
                EditorPrefs.SetString(Pref + kind, _request.Folders.Get(kind));
                EditorPrefs.SetBool(Pref + "Create." + kind, _request.Create.Contains(kind));
            }
            EditorPrefs.SetString(Pref + "RefMap", _request.ReferenceMap != null ? AssetDatabase.GetAssetPath(_request.ReferenceMap) : string.Empty);
        }
    }
}
#endif
