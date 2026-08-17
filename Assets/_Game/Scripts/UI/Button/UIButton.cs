using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// Selectable button with scale-based hover/press feedback via DOTween.
/// Generic and project-agnostic — has no external dependencies beyond DOTween.
/// </summary>
public class UIButton : Button
{
    private const float HoverScaleDuration = 0.2f;
    private const float HoverShrinkDuration = 0.05f;
    private const float PressScaleDuration = 0.1f;
    private const float ReleaseScaleDuration = 0.1f;

    private const float HoverScaleMultiplier = 1.05f;
    private const float PressScaleMultiplier = 0.95f;

    [SerializeField]
    private bool isScale = true;

    [SerializeField]
    private Image hover;

    /// <summary>Whether pointer enter/exit/down/up trigger scale feedback.</summary>
    public bool IsScale
    {
        get => isScale;
        set => isScale = value;
    }

    [SerializeField]
    [Tooltip("Image dimmed by SetInteractable(). Must be assigned explicitly — " +
             "auto-searching children is ambiguous when a button has more than one Image.")]
    private Image buttonImage;

    private Vector3 _defaultScale = Vector3.one;
    private Vector3 _hoverDefaultScale = Vector3.one;

    protected override void Awake()
    {
        base.Awake();
        _defaultScale = Vector3.one;

        if (hover != null)
            _hoverDefaultScale = hover.transform.localScale;
    }

    protected override void OnEnable()
    {
        base.OnEnable();

        transform.localScale = _defaultScale;

        if (hover != null)
        {
            hover.transform.localScale = _hoverDefaultScale;
            hover.gameObject.SetActive(false);
        }
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        transform.DOKill();
        if (hover != null)
            hover.transform.DOKill();
    }

    public override void OnPointerEnter(PointerEventData eventData)
    {
        base.OnPointerEnter(eventData);

        if (!isScale || !interactable)
            return;

        if (hover != null)
        {
            hover.gameObject.SetActive(true);
            hover.transform.DOKill();
            hover.transform.DOScale(Vector3.one, HoverScaleDuration).SetEase(Ease.OutBack).SetUpdate(true);
        }
        else
        {
            transform.DOKill();
            transform.DOScale(_defaultScale * HoverScaleMultiplier, PressScaleDuration).SetUpdate(true);
        }
    }

    public override void OnPointerExit(PointerEventData eventData)
    {
        base.OnPointerExit(eventData);

        if (!isScale)
            return;

        if (hover != null)
        {
            hover.transform.DOKill();
            hover.transform.DOScale(_hoverDefaultScale, HoverShrinkDuration)
                .SetUpdate(true)
                .OnComplete(() => hover.gameObject.SetActive(false));
        }
        else
        {
            transform.DOKill();
            transform.DOScale(_defaultScale, ReleaseScaleDuration).SetUpdate(true);
        }
    }

    public override void OnPointerDown(PointerEventData eventData)
    {
        base.OnPointerDown(eventData);

        if (!isScale || !interactable)
            return;

        transform.DOKill();
        transform.DOScale(_defaultScale * PressScaleMultiplier, PressScaleDuration).SetUpdate(true);
    }

    public override void OnPointerUp(PointerEventData eventData)
    {
        base.OnPointerUp(eventData);

        if (!isScale)
            return;

        transform.DOKill();
        transform.DOScale(_defaultScale, ReleaseScaleDuration).SetUpdate(true);
    }

    /// <summary>
    /// Sets the button's interactable state and dims <see cref="buttonImage"/> accordingly.
    /// </summary>
    public void SetInteractable(bool isInteractable)
    {
        if (buttonImage != null)
        {
            Color color = buttonImage.color;
            color.a = isInteractable ? 1f : 0.5f;
            buttonImage.color = color;
        }

        interactable = isInteractable;
    }
}