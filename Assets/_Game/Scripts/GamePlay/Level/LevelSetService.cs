using UnityEngine;

namespace HeroTower.Level
{
    // Level set chosen by Remote Config (level_set), same for every user.
    // A changed Remote value only becomes Active at the next level checkpoint (new level / first load of the session).
    public static class LevelSetService
    {
#if UNITY_EDITOR
        public const string EditorOverrideKey = "LevelSet_EditorOverride";
#endif
#if QA_SEGMENT
        public const string QaOverrideKey = "LevelSet_QaOverride";
        private static bool _qaForceApply;
#endif

        private static bool _initialized;
        private static LevelSet _active;
        private static int _lastLoadedProgressId = -1;

        public static LevelSet Active
        {
            get
            {
                EnsureInit();
                return TryGetEditorOverride(out var overrideSet) ? overrideSet : _active;
            }
        }

        public static void ApplyAtCheckpoint(int progressId)
        {
            EnsureInit();

            LevelSet? qaOverride = null;
            bool forceApply = false;
#if QA_SEGMENT
            qaOverride = QaOverride;
            forceApply = _qaForceApply;
            _qaForceApply = false;
#endif
            var remote = AdsSegmentService.RemoteLevelSet;
            var next = LevelSetSelector.ResolveCheckpoint(_active, remote, qaOverride, forceApply, _lastLoadedProgressId, progressId);
            if (next != _active)
                Debug.Log($"[LevelSet] Switched to {next} at level {progressId + 1}");
#if QA_SEGMENT
            QaSegmentDebugLog.Log($"Load level {progressId + 1}: set={next} (remote={remote}{(qaOverride.HasValue ? ", QA override" : "")})");
#endif
            _active = next;

            _lastLoadedProgressId = progressId;
        }

        private static void EnsureInit()
        {
            if (_initialized)
                return;

            _initialized = true;
            _active = AdsSegmentService.RemoteLevelSet;
            _lastLoadedProgressId = -1;

            Debug.Log($"[LevelSet] Startup: remote {_active}");
#if QA_SEGMENT
            QaSegmentDebugLog.Log($"Startup: remote level_set={_active}");
#endif
        }

        // Editor-only test override (Tools → Level Set Debug). Stored in EditorPrefs.
        private static bool TryGetEditorOverride(out LevelSet set)
        {
#if UNITY_EDITOR
            string raw = UnityEditor.EditorPrefs.GetString(EditorOverrideKey, "");
            if (!string.IsNullOrWhiteSpace(raw))
            {
                set = LevelSetSelector.Parse(raw);
                return true;
            }
#endif
            set = LevelSet.Normal;
            return false;
        }

#if QA_SEGMENT
        // QA build override (QaSegmentOverlay). Saved in its own key, wins over Remote; applies on the next level load.
        public static LevelSet? QaOverride
        {
            get
            {
                string raw = PlayerPrefs.GetString(QaOverrideKey, "");
                return LevelSetSelector.IsValid(raw) ? LevelSetSelector.Parse(raw) : (LevelSet?)null;
            }
        }

        public static void SetQaOverride(LevelSet? set)
        {
            if (set.HasValue)
                PlayerPrefs.SetString(QaOverrideKey, LevelSetSelector.ToStoredValue(set.Value));
            else
            {
                PlayerPrefs.DeleteKey(QaOverrideKey);
                _qaForceApply = true;
            }
            PlayerPrefs.Save();
            Debug.Log($"[LevelSet] QA override: {(set.HasValue ? set.Value.ToString() : "Auto (Remote)")} (next level load)");
        }
#endif

#if UNITY_EDITOR
        public static void EditorResetForTests()
        {
            _initialized = false;
        }
#endif
    }
}
