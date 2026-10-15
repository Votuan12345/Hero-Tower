using UnityEngine;

namespace HeroTower.Level
{
    // Level set per install: Unresolved (Normal, tentative) → Locked Normal / TapJoy, decided by the AppsFlyer campaign (no RC).
    // A lock is saved at once but only becomes Active at the next level checkpoint.
    public static class LevelSetService
    {
        private const string SavedPrefsKey = "LevelSet_Saved";

#if UNITY_EDITOR
        public const string EditorOverrideKey = "LevelSet_EditorOverride";
#endif
#if QA_SEGMENT
        public const string QaOverrideKey = "LevelSet_QaOverride";
        private static bool _qaForceApply;
#endif

        private static bool _initialized;
        private static LevelSet? _locked;
        private static LevelSet _active;
        private static bool _attributionDone;
        private static string _campaign;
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

        // Raised once, when the install gets locked (AF attribution or saved campaign). Already locked at startup → check Locked instead.
        public static event System.Action<LevelSet> OnLocked;

        public static bool IsAttributionDone
        {
            get { EnsureInit(); return _attributionDone; }
        }

        public static void NotifyAttributionSuccess(string savedCampaign)
        {
            EnsureInit();
            _attributionDone = true;
            _campaign = savedCampaign;
#if QA_SEGMENT
            QaSegmentDebugLog.Log($"Attribution RESOLVED ({(!string.IsNullOrEmpty(_campaign) ? "campaign=" + _campaign : "organic / no campaign")})");
#endif
            TryLock("attribution");
        }

        // Fail / offline keeps the user unresolved (never locks Normal).
        public static void NotifyAttributionFailed()
        {
            EnsureInit();
            Debug.Log("[LevelSet] Attribution failed, still unresolved");
#if QA_SEGMENT
            if (!_attributionDone)
                QaSegmentDebugLog.AfCallback = "FAIL (still unresolved)";
            QaSegmentDebugLog.Log("AF callback FAIL → still unresolved, no lock");
#endif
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
            var next = LevelSetSelector.ResolveCheckpoint(_active, _locked, qaOverride, forceApply, _lastLoadedProgressId, progressId);
            if (next != _active)
                Debug.Log($"[LevelSet] Switched to {next} at level {progressId + 1}");
#if QA_SEGMENT
            QaSegmentDebugLog.Log($"Load level {progressId + 1}: set={next} (locked={(_locked?.ToString() ?? "none")}{(qaOverride.HasValue ? ", QA override" : "")})");
#endif
            _active = next;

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
            _campaign = null;
            _lastLoadedProgressId = -1;

            string saved = PlayerPrefs.GetString(SavedPrefsKey, "");
            if (LevelSetSelector.IsValid(saved))
            {
                _locked = LevelSetSelector.Parse(saved);
                _active = _locked.Value;
            }

            // Campaign saved on an earlier launch counts as attribution done.
            string savedCampaign = AdsSegmentService.SavedCampaign;
            if (!string.IsNullOrEmpty(savedCampaign))
            {
                _attributionDone = true;
                _campaign = savedCampaign;
            }

            Debug.Log($"[LevelSet] Startup: {(_locked.HasValue ? "Locked " + _locked.Value : "Unresolved")}");
#if QA_SEGMENT
            QaSegmentDebugLog.Log($"Startup: {(_locked.HasValue ? "Locked " + _locked.Value : "Unresolved")}, savedCampaign={(!string.IsNullOrEmpty(_campaign) ? _campaign : "-")}");
#endif
            TryLock("saved campaign");
        }

        private static void TryLock(string source)
        {
            if (_locked.HasValue)
                return;

            if (!LevelSetSelector.TryResolve(_attributionDone, _campaign, out var set))
                return;

            _locked = set;
            Debug.Log($"[LevelSet] Locked: {set} ({source}, campaign={(!string.IsNullOrEmpty(_campaign) ? _campaign : "-")})");
#if QA_SEGMENT
            QaSegmentDebugLog.Log($"LOCKED {set} (source={source}, campaign={(!string.IsNullOrEmpty(_campaign) ? _campaign : "-")}, rule contains \"{LevelSetSelector.TapJoyCampaignMarker}\")");
#endif
            OnLocked?.Invoke(set);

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

#if QA_SEGMENT
        // QA build override (QaSegmentOverlay). Saved in its own key, never touches the real lock; applies on the next level load.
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
            Debug.Log($"[LevelSet] QA override: {(set.HasValue ? set.Value.ToString() : "Auto")} (next level load)");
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
