using UnityEngine;

namespace HeroTower.Level
{
    // Level set per install: Unresolved (Normal, tentative) → Locked Normal / TapJoy.
    // A lock is saved at once but only becomes Active at the next level checkpoint.
    public static class LevelSetService
    {
        private const string SavedPrefsKey = "LevelSet_Saved";

#if UNITY_EDITOR
        public const string EditorOverrideKey = "LevelSet_EditorOverride";
#endif

        private static bool _initialized;
        private static LevelSet? _locked;
        private static LevelSet _active;
        private static bool _attributionDone;
        private static bool _hasCampaign;
        private static bool _freshRemoteReceived;
        private static string _freshRemoteRaw;
        private static int _lastLoadedProgressId = -1;

        public static LevelSet Active
        {
            get
            {
                EnsureInit();
                return TryGetEditorOverride(out var overrideSet) ? overrideSet : _active;
            }
        }

        public static LevelSet? Locked
        {
            get { EnsureInit(); return _locked; }
        }

        public static bool IsLocked => Locked.HasValue;

        public static bool IsAttributionDone
        {
            get { EnsureInit(); return _attributionDone; }
        }

        public static void NotifyAttributionSuccess(string savedCampaign)
        {
            EnsureInit();
            _attributionDone = true;
            _hasCampaign = !string.IsNullOrEmpty(savedCampaign);
            TryLock("attribution");
        }

        // Fail / offline keeps the user unresolved (never locks Normal).
        public static void NotifyAttributionFailed()
        {
            EnsureInit();
            Debug.Log("[LevelSet] Attribution failed, still unresolved");
        }

        public static void ApplyRemote(string raw, bool fresh)
        {
            EnsureInit();

            if (!string.IsNullOrWhiteSpace(raw) && !LevelSetSelector.IsValid(raw))
                Debug.LogWarning($"[LevelSet] Invalid level_set '{raw}', treated as normal");

            if (!fresh)
                return;

            _freshRemoteReceived = true;
            _freshRemoteRaw = raw;
            TryLock("remote");
        }

        public static void ApplyAtCheckpoint(int progressId)
        {
            EnsureInit();

            if (LevelSetSelector.ShouldApplyAtCheckpoint(_lastLoadedProgressId, progressId))
            {
                var next = _locked ?? LevelSet.Normal;
                if (next != _active)
                    Debug.Log($"[LevelSet] Switched to {next} at level {progressId + 1}");
                _active = next;
            }

            _lastLoadedProgressId = progressId;
        }

        private static void EnsureInit()
        {
            if (_initialized)
                return;

            _initialized = true;
            _locked = null;
            _active = LevelSet.Normal;
            _attributionDone = false;
            _hasCampaign = false;
            _freshRemoteReceived = false;
            _freshRemoteRaw = null;
            _lastLoadedProgressId = -1;

            string saved = PlayerPrefs.GetString(SavedPrefsKey, "");
            if (LevelSetSelector.IsValid(saved))
            {
                _locked = LevelSetSelector.Parse(saved);
                _active = _locked.Value;
            }

            // Campaign saved on an earlier launch: Campaign_Name is set before every fetch.
            if (!string.IsNullOrEmpty(AdsSegmentService.SavedCampaign))
            {
                _attributionDone = true;
                _hasCampaign = true;
            }

            Debug.Log($"[LevelSet] Startup: {(_locked.HasValue ? "Locked " + _locked.Value : "Unresolved")}");
        }

        private static void TryLock(string source)
        {
            if (_locked.HasValue)
                return;

            if (!LevelSetSelector.TryResolve(_attributionDone, _hasCampaign, _freshRemoteReceived, _freshRemoteRaw, out var set))
                return;

            _locked = set;
            Debug.Log($"[LevelSet] Locked: {set} ({source})");

            if (TryGetEditorOverride(out _))
                return;

            PlayerPrefs.SetString(SavedPrefsKey, LevelSetSelector.ToStoredValue(set));
            PlayerPrefs.Save();
        }

        // Editor-only test override (Tools → Level Set Debug). Stored in EditorPrefs, never saved as a lock.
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

#if UNITY_EDITOR
        public static void EditorResetForTests()
        {
            _initialized = false;
        }
#endif
    }
}
