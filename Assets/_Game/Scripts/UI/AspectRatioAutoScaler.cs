using UnityEngine;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace HeroTower.UI
{
    /// <summary>
    /// Shrinks this transform on screens narrower than the reference 9:16 aspect ratio,
    /// so popups never overflow screen width. Screens equal to or wider than the
    /// reference keep the authored scale (never scales up).
    /// Runs in the Editor (Edit Mode and Play Mode) for fast resolution testing;
    /// on device builds it only watches per-frame if watchForResolutionChange is on.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class AspectRatioAutoScaler : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float referenceAspect = 9f / 16f;
        [SerializeField] private bool watchForResolutionChange = false;

        [SerializeField, HideInInspector] private Vector3 _baseScale;
        [SerializeField, HideInInspector] private bool _hasCachedBaseScale;

        private int _lastScreenWidth;
        private int _lastScreenHeight;

        private void Awake()
        {
            CacheBaseScale();
        }

        private void OnEnable()
        {
            CacheBaseScale();
            ApplyScale();
        }

        private void Update()
        {
            if (!ShouldWatchResolution()) return;
            if (Screen.width == _lastScreenWidth && Screen.height == _lastScreenHeight) return;

            ApplyScale();
        }

        private bool ShouldWatchResolution()
        {
#if UNITY_EDITOR
            return true;
#else
            return watchForResolutionChange;
#endif
        }

        private void CacheBaseScale()
        {
            if (_hasCachedBaseScale) return;
            _hasCachedBaseScale = true;
            _baseScale = transform.localScale;
        }

        private void ApplyScale()
        {
            if (!IsSafeToApply()) return;

            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;

            if (_lastScreenHeight <= 0) return;

            var currentAspect = _lastScreenWidth / (float)_lastScreenHeight;
            var factor = currentAspect < referenceAspect ? currentAspect / referenceAspect : 1f;

            transform.localScale = _baseScale * factor;
        }

        private bool IsSafeToApply()
        {
            if (!gameObject.scene.IsValid()) return false; // prefab asset (Project window), not a scene instance
#if UNITY_EDITOR
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) return false; // editing inside Prefab Mode
#endif
            return true;
        }
    }
}