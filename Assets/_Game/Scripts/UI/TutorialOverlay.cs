using UnityEngine;

public class TutorialOverlay : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject root;
    [SerializeField] private RectTransform overlayRoot;
    [SerializeField] private RectTransform highlightRect;
    [SerializeField] private RectTransform handRect;
    [SerializeField] private Canvas canvas;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Layout")]
    [SerializeField] private Vector2 uiPadding = new Vector2(110f, 110f);
    [SerializeField] private Vector2 worldTargetSize = new Vector2(300f, 300f);

    private void Awake()
    {
        ResolveReferences();
    }

    public void ShowForRect(RectTransform target)
    {
        if (target == null)
            return;

        ResolveReferences();
        SetBlocksRaycasts(true);

        var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(overlayRoot, target);
        ShowAt(bounds.center, (Vector2)bounds.size + uiPadding);
    }

    public void ShowForWorld(Vector3 worldPosition, Camera worldCamera, bool blocksRaycasts = false)
    {
        ResolveReferences();
        SetBlocksRaycasts(blocksRaycasts);

        if (worldCamera == null)
            worldCamera = Camera.main;
        if (worldCamera == null)
            return;

        var screenPosition = worldCamera.WorldToScreenPoint(worldPosition);
        if (screenPosition.z < 0f)
            return;

        var uiCamera = GetUiCamera();
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                overlayRoot,
                screenPosition,
                uiCamera,
                out var localPosition))
            return;

        ShowAt(localPosition, worldTargetSize);
    }

    public bool ShowForCollider(
        Collider2D targetCollider,
        Camera worldCamera,
        Vector2 padding,
        bool blocksRaycasts = false)
    {
        if (targetCollider == null)
            return false;

        ResolveReferences();
        SetBlocksRaycasts(blocksRaycasts);

        if (worldCamera == null)
            worldCamera = Camera.main;
        if (worldCamera == null)
            return false;

        var bounds = targetCollider.bounds;
        if (bounds.size == Vector3.zero)
            return false;

        var uiCamera = GetUiCamera();
        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);
        var z = bounds.center.z;

        for (int x = 0; x <= 1; x++)
        {
            for (int y = 0; y <= 1; y++)
            {
                var worldCorner = new Vector3(
                    x == 0 ? bounds.min.x : bounds.max.x,
                    y == 0 ? bounds.min.y : bounds.max.y,
                    z);
                var screenPosition = worldCamera.WorldToScreenPoint(worldCorner);
                if (screenPosition.z < 0f)
                    return false;

                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        overlayRoot,
                        screenPosition,
                        uiCamera,
                        out var localPoint))
                    return false;

                min = Vector2.Min(min, localPoint);
                max = Vector2.Max(max, localPoint);
            }
        }

        var center = (min + max) * 0.5f;
        var size = (max - min) + padding;
        ShowAt(center, size);
        return true;
    }

    public void Hide()
    {
        if (root != null)
            root.SetActive(false);
    }

    private void ShowAt(Vector2 localPosition, Vector2 size)
    {
        if (root != null)
            root.SetActive(true);

        ApplyRect(highlightRect, localPosition, size);

        if (handRect != null)
        {
            handRect.gameObject.SetActive(true);
            handRect.anchoredPosition = localPosition;
        }
    }

    private void ResolveReferences()
    {
        if (root == null)
            root = gameObject;

        if (overlayRoot == null)
            overlayRoot = root.GetComponent<RectTransform>();

        if (canvas == null)
            canvas = GetComponentInParent<Canvas>();

        if (canvasGroup == null)
            canvasGroup = root.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = root.AddComponent<CanvasGroup>();

        canvasGroup.ignoreParentGroups = true;
    }

    private Camera GetUiCamera()
    {
        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            return null;

        return canvas.worldCamera;
    }

    private void SetBlocksRaycasts(bool blocksRaycasts)
    {
        if (canvasGroup == null)
            return;

        canvasGroup.interactable = blocksRaycasts;
        canvasGroup.blocksRaycasts = blocksRaycasts;
    }

    private static void ApplyRect(RectTransform rect, Vector2 localPosition, Vector2 size)
    {
        if (rect == null)
            return;

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = localPosition;
        
        float max = Mathf.Max(size.x, size.y);
        
        rect.sizeDelta = new Vector2(max, max);
    }
}
