using TMPro;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
[DisallowMultipleComponent]
public class TextAutoExpand : MonoBehaviour
{
    public enum ExpansionMode
    {
        Left,
        Center,
        Right
    }

    [Header("Expansion")]
    [SerializeField]
    private ExpansionMode expansionMode = ExpansionMode.Center;

    [Min(0f)]
    [SerializeField]
    private float padding = 0f;

    [Header("Initial State")]
    [SerializeField, Min(0f)]
    private float initialWidth = 100f;

    [SerializeField, HideInInspector]
    private Vector2 initialAnchoredPosition;

    [SerializeField, HideInInspector]
    private Vector3 initialLocalPosition;

    [SerializeField, HideInInspector]
    private bool initialized;

    private TextMeshProUGUI _uiText;
    private TextMeshPro _worldText;

    private RectTransform _rectTransform;

#pragma warning disable CS0618
    private TextContainer _textContainer;
#pragma warning restore CS0618

    private bool _isRefreshing;
    private bool _refreshQueued;

    private TMP_Text TargetText =>
        _uiText != null ? _uiText : _worldText;

    private bool IsUI => _uiText != null;
    private bool Is3D => _worldText != null;

    // =========================================================
    // Unity Lifecycle
    // =========================================================

    private void Reset()
    {
        CacheReferences();

        if (TargetText != null)
            ConfigureText();

        CaptureInitialState();
    }

    private void OnEnable()
    {
        CacheReferences();

        if (TargetText == null)
            return;

        SubscribeTextChanged();

        if (!initialized)
            CaptureInitialState();

        QueueRefresh();
    }

    private void OnDisable()
    {
        UnsubscribeTextChanged();

#if UNITY_EDITOR
        EditorApplication.delayCall -= DelayedRefresh;
#endif

        _refreshQueued = false;
    }

    // =========================================================
    // Editor
    // =========================================================

#if UNITY_EDITOR

    private void OnValidate()
    {
        if (!isActiveAndEnabled)
            return;

        QueueRefresh();
    }

    private void QueueRefresh()
    {
        if (_refreshQueued)
            return;

        _refreshQueued = true;

        EditorApplication.delayCall -= DelayedRefresh;
        EditorApplication.delayCall += DelayedRefresh;
    }

    private void DelayedRefresh()
    {
        _refreshQueued = false;

        if (this == null)
            return;

        if (!isActiveAndEnabled)
            return;

        Refresh();
    }

#else

    private void QueueRefresh()
    {
        Refresh();
    }

#endif

    // =========================================================
    // Public API
    // =========================================================

    [ContextMenu("Refresh")]
    public void Refresh()
    {
        if (_isRefreshing)
            return;

        CacheReferences();

        if (TargetText == null)
            return;

        if (!initialized)
            CaptureInitialState();

        _isRefreshing = true;

        try
        {
            ConfigureText();

            float textWidth = MeasureTextWidth();

            float targetWidth = Mathf.Max(
                initialWidth,
                textWidth + padding
            );

            if (IsUI)
            {
                ApplyUI(targetWidth);
            }
            else if (Is3D)
            {
                Apply3D(targetWidth);
            }
        }
        finally
        {
            _isRefreshing = false;
        }
    }

    [ContextMenu("Recapture Initial State")]
    public void RecaptureInitialState()
    {
        CacheReferences();

        if (TargetText == null)
            return;

        CaptureInitialState();
        Refresh();
    }

    // =========================================================
    // References
    // =========================================================

    private void CacheReferences()
    {
        _uiText = GetComponent<TextMeshProUGUI>();
        _worldText = GetComponent<TextMeshPro>();

        _rectTransform = null;

#pragma warning disable CS0618
        _textContainer = null;
#pragma warning restore CS0618

        if (_uiText != null)
        {
            _rectTransform = _uiText.rectTransform;
        }
        else if (_worldText != null)
        {
#pragma warning disable CS0618
            _textContainer = _worldText.textContainer;
#pragma warning restore CS0618
        }
    }

    // =========================================================
    // Text Changed
    // =========================================================

    private void SubscribeTextChanged()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
    }

    private void UnsubscribeTextChanged()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
    }

    private void OnTextChanged(Object changedObject)
    {
        if (_isRefreshing)
            return;

        TMP_Text target = TargetText;

        if (target == null)
            return;

        if (changedObject != target)
            return;

        QueueRefresh();
    }

    // =========================================================
    // Configuration
    // =========================================================

    private void ConfigureText()
    {
        if (TargetText == null)
            return;

        TargetText.textWrappingMode = TextWrappingModes.NoWrap;
        TargetText.enableAutoSizing = false;
        TargetText.autoSizeTextContainer = false;
    }

    // =========================================================
    // Initial State
    // =========================================================

    private void CaptureInitialState()
    {
        if (IsUI && _rectTransform != null)
        {
            initialWidth = _rectTransform.rect.width;
            initialAnchoredPosition = _rectTransform.anchoredPosition;

            initialized = true;
            return;
        }

        if (Is3D && _textContainer != null)
        {
#pragma warning disable CS0618
            initialWidth = _textContainer.size.x;
#pragma warning restore CS0618

            initialLocalPosition = transform.localPosition;

            initialized = true;
        }
    }

    // =========================================================
    // Measure
    // =========================================================

    private float MeasureTextWidth()
    {
        TMP_Text text = TargetText;

        if (text == null)
            return 0f;

        Vector2 preferredSize = text.GetPreferredValues(
            text.text,
            Mathf.Infinity,
            Mathf.Infinity
        );

        return preferredSize.x;
    }

    // =========================================================
    // UI
    // =========================================================

    private void ApplyUI(float targetWidth)
    {
        if (_rectTransform == null)
            return;

        float currentWidth = _rectTransform.rect.width;

        if (!Mathf.Approximately(currentWidth, targetWidth))
        {
            float widthDelta = targetWidth - currentWidth;

            Vector2 sizeDelta = _rectTransform.sizeDelta;
            sizeDelta.x += widthDelta;

            _rectTransform.sizeDelta = sizeDelta;
        }

        float positionOffset = CalculatePositionOffset(
            targetWidth,
            initialWidth,
            _rectTransform.pivot.x
        );

        Vector2 position = initialAnchoredPosition;
        position.x += positionOffset;

        _rectTransform.anchoredPosition = position;
    }

    // =========================================================
    // TMP 3D
    // =========================================================

    private void Apply3D(float targetWidth)
    {
        if (_textContainer == null)
            return;

#pragma warning disable CS0618

        Vector2 size = _textContainer.size;

        if (!Mathf.Approximately(size.x, targetWidth))
        {
            size.x = targetWidth;
            _textContainer.size = size;
        }

        float positionOffset = CalculatePositionOffset(
            targetWidth,
            initialWidth,
            _textContainer.pivot.x
        );

#pragma warning restore CS0618

        Vector3 position = initialLocalPosition;
        position.x += positionOffset;

        transform.localPosition = position;
    }

    // =========================================================
    // Position
    // =========================================================

    private float CalculatePositionOffset(
        float targetWidth,
        float baseWidth,
        float pivotX)
    {
        float expansion = targetWidth - baseWidth;

        switch (expansionMode)
        {
            case ExpansionMode.Left:
                // Keep right edge fixed.
                return -expansion * (1f - pivotX);

            case ExpansionMode.Center:
                // Keep center fixed.
                return expansion * (0.5f - pivotX);

            case ExpansionMode.Right:
                // Keep left edge fixed.
                return expansion * pivotX;

            default:
                return 0f;
        }
    }
}