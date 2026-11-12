#if UNITY_EDITOR
using HeroTower.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HeroTower.Editor
{
    public sealed class LevelTestTab
    {
        private const string MainScenePath = "Assets/_Game/Scenes/Main.unity";
        private const string PrefIntro = "HeroTower.LevelAuthoring.QuickCreate.TestIntro";
        private const string KeyPrevStartScene = "HeroTower.LevelTest.PrevStartScene";

        private LevelConfigSO _config;
        private LevelConfigSO _lastCurrent;

        public void Draw(LevelConfigSO current)
        {
            EditorGUILayout.HelpBox("Play thẳng level này trong Editor (bỏ Loading/Home, không cần Addressable, không ghi save). Đặt quái ở tab Entities trước nếu muốn test combat.", MessageType.Info);

            if (current != _lastCurrent)
            {
                _config = current;
                _lastCurrent = current;
            }

            _config = (LevelConfigSO)EditorGUILayout.ObjectField("Level Config", _config, typeof(LevelConfigSO), false);
            bool intro = EditorPrefs.GetBool(PrefIntro, false);
            bool nextIntro = EditorGUILayout.Toggle("Chạy intro camera", intro);
            if (nextIntro != intro) EditorPrefs.SetBool(PrefIntro, nextIntro);

            string problem = Problem(_config);
            if (problem != null) EditorGUILayout.HelpBox(problem, MessageType.Warning);

            GUILayout.Space(6);
            if (EditorApplication.isPlaying)
            {
                if (GUILayout.Button("Dừng", GUILayout.Height(28)))
                    EditorApplication.isPlaying = false;
                return;
            }

            EditorGUI.BeginDisabledGroup(problem != null);
            if (GUILayout.Button("Test", GUILayout.Height(28)))
                StartTest(_config, nextIntro);
            EditorGUI.EndDisabledGroup();
        }

        private static string Problem(LevelConfigSO config)
        {
            if (config == null) return "Chọn Level Config.";
            if (config.mapGraphSO == null) return "Level Config chưa có Map Graph.";
            if (config.mapGraphSO.MapPrefabEditor == null && (config.mapGraphSO.MapPrefabReference == null || !config.mapGraphSO.MapPrefabReference.RuntimeKeyIsValid()))
                return "Map Graph chưa có prefab Map.";
            return null;
        }

        private static void StartTest(LevelConfigSO config, bool playIntro)
        {
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var main = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath);
            if (main == null)
            {
                EditorUtility.DisplayDialog("Test", $"Không thấy scene {MainScenePath}.", "OK");
                return;
            }

            EditorLevelTestSession.Begin(config, playIntro);
            var prev = EditorSceneManager.playModeStartScene;
            SessionState.SetString(KeyPrevStartScene, prev != null ? AssetDatabase.GetAssetPath(prev) : string.Empty);
            EditorSceneManager.playModeStartScene = main;
            EditorApplication.isPlaying = true;
            EditorApplication.delayCall += CleanupIfPlayDidNotStart;
        }

        // Unity có thể từ chối vào Play (vd. đang lỗi compile) mà không phát sự kiện nào → tự gỡ phiên test để lần Play thường không bị coi là test.
        public static void CleanupIfPlayDidNotStart()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Disarm();
        }

        private static void Disarm()
        {
            EditorLevelTestSession.Clear();
            var prevPath = SessionState.GetString(KeyPrevStartScene, string.Empty);
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(prevPath) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(prevPath);
            SessionState.EraseString(KeyPrevStartScene);
        }

        [InitializeOnLoadMethod]
        private static void Hook()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode || !EditorLevelTestSession.HasPending) return;
            Disarm();
        }
    }
}
#endif
