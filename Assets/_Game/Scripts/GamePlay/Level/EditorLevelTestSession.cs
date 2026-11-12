#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace HeroTower.Level
{
    // Test nhanh từ Level Authoring (chỉ Editor): tab Test ghi, GameManager/DataManager chỉ đọc.
    public static class EditorLevelTestSession
    {
        private const string KeyConfig = "HeroTower.LevelTest.ConfigGuid";
        private const string KeyIntro = "HeroTower.LevelTest.PlayIntro";

        public static bool HasPending => !string.IsNullOrEmpty(SessionState.GetString(KeyConfig, string.Empty));

        public static bool IsActive => HasPending && Application.isPlaying && Config != null;

        public static bool PlayIntro => SessionState.GetBool(KeyIntro, false);

        public static LevelConfigSO Config
        {
            get
            {
                var guid = SessionState.GetString(KeyConfig, string.Empty);
                return string.IsNullOrEmpty(guid) ? null : AssetDatabase.LoadAssetAtPath<LevelConfigSO>(AssetDatabase.GUIDToAssetPath(guid));
            }
        }

        public static void Begin(LevelConfigSO config, bool playIntro)
        {
            SessionState.SetString(KeyConfig, AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(config)));
            SessionState.SetBool(KeyIntro, playIntro);
        }

        public static void Clear()
        {
            SessionState.EraseString(KeyConfig);
            SessionState.EraseBool(KeyIntro);
        }
    }
}
#endif
