using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace HeroTower.UI
{
    /// <summary>
    /// Shrinks this transform when the root canvas' logical size is smaller than the
    /// CanvasScaler reference resolution, so the authored 1080x1920 layout keeps its
    /// edge margins. Works with any Screen Match Mode / Match value (never scales up).
    /// Device builds recalculate in OnEnable only (every popup Show re-enables the panel);
    /// the Editor also re-applies every frame (Edit Mode and Play Mode) for resolution testing.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class AspectRatioAutoScaler : MonoBehaviour
    {
        [SerializeField, HideInInspector] private Vector3 _baseScale;
        [SerializeField, HideInInspector] private bool _hasCachedBaseScale;

        private CanvasScaler _rootScaler;

        private void Awake()
        {
            CacheBaseScale();
        }

        private void OnEnable()
        {
            CacheBaseScale();
            ApplyScale();
        }

#if UNITY_EDITOR
        private void Update() => ApplyScale();
#endif

        private void CacheBaseScale()
        {
            if (_hasCachedBaseScale) return;
            _hasCachedBaseScale = true;
            _baseScale = transform.localScale;
        }

        private void ApplyScale()
        {
            if (!IsSafeToApply()) return;
            if (Screen.width <= 0 || Screen.height <= 0) return;

            var targetScale = _baseScale * CalculateFactor();
            if (transform.localScale != targetScale)
                transform.localScale = targetScale;
        }

        private float CalculateFactor()
        {
            var scaler = GetRootCanvasScaler();
            if (scaler == null || scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) return 1f;

            var referenceSize = scaler.referenceResolution;
            if (referenceSize.x <= 0f || referenceSize.y <= 0f) return 1f;

            var screenSize = new Vector2(Screen.width, Screen.height);
            var canvasSize = screenSize / GetCanvasScaleFactor(scaler, screenSize);

            return Mathf.Min(1f, canvasSize.x / referenceSize.x, canvasSize.y / referenceSize.y);
        }

        private CanvasScaler GetRootCanvasScaler()
        {
            if (_rootScaler != null) return _rootScaler;

            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return null;

            _rootScaler = canvas.rootCanvas.GetComponent<CanvasScaler>();
            return _rootScaler;
        }

        // Đổi cha (thường chỉ khi kéo thả trong Editor) → tìm lại CanvasScaler ở lần apply sau.
        private void OnTransformParentChanged() => _rootScaler = null;

        // Mirror công thức CanvasScaler.HandleScaleWithScreenSize để không phụ thuộc thứ tự update của Canvas.
        private static float GetCanvasScaleFactor(CanvasScaler scaler, Vector2 screenSize)
        {
            var referenceSize = scaler.referenceResolution;

            switch (scaler.screenMatchMode)
            {
                case CanvasScaler.ScreenMatchMode.Expand:
                    return Mathf.Min(screenSize.x / referenceSize.x, screenSize.y / referenceSize.y);

                case CanvasScaler.ScreenMatchMode.Shrink:
                    return Mathf.Max(screenSize.x / referenceSize.x, screenSize.y / referenceSize.y);

                default:
                    var logWidth = Mathf.Log(screenSize.x / referenceSize.x, 2f);
                    var logHeight = Mathf.Log(screenSize.y / referenceSize.y, 2f);
                    return Mathf.Pow(2f, Mathf.Lerp(logWidth, logHeight, scaler.matchWidthOrHeight));
            }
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
