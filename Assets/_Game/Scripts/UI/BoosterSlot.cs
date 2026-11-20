using Coffee.UIEffects;
using DG.Tweening;
using HeroTower.Booster;
using HeroTower.Core;
using HeroTower.Events;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BoosterSlot : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Button button;
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI costText;
    [SerializeField] private GameObject coinCostRoot;
    [SerializeField] private GameObject adsCostRoot;
    [SerializeField] private GameObject lockedOverlay;
    [SerializeField] private GameObject collectedRoot;
    [SerializeField] private TextMeshProUGUI collectedText;
    [SerializeField] private RectTransform visualRoot;
    [SerializeField] private CanvasGroup visualCanvasGroup;
    [SerializeField] private GameObject iconEffect;

    [Header("Visual")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color disabledColor = new Color(0.78f, 0.78f, 0.78f, 0.5f);
    [SerializeField] private List<Graphic> dimmableGraphics = new();

    private BoosterDataSO _data;
    private BoosterManager _boosterManager;
    private RectTransform _rectTransform;
    private Vector2 _visualBasePosition;
    private Vector3 _visualBaseScale;
    private Tween _visualTween;
    private int _currentLevelId;
    private bool _isUsed;
    private bool _externalInteractable = true;
    private bool _visualLayoutCached;

    public string BoosterId => _data != null ? _data.BoosterId : string.Empty;
    public bool HasData => _data != null;
    public bool IsUsed => _isUsed;

    public event Action<BoosterSlot> Used;

    public RectTransform TargetRect
    {
        get
        {
            if (_rectTransform == null)
                _rectTransform = GetComponent<RectTransform>();

            return _rectTransform;
        }
    }

    private void Awake()
    {
        CacheReferences();
    }

    private void Start()
    {
        if (button != null)
            button.onClick.AddListener(OnClick);
    }

    private void OnEnable()
    {
        EventBus<BoosterActivatedEvent>.Subscribe(OnBoosterActivated);
        EventBus<CurrencyChangedEvent>.Subscribe(OnCurrencyChanged);
        EventBus<QaUnlockAllChangedEvent>.Subscribe(OnQaUnlockAllChanged);
    }

    private void OnDisable()
    {
        EventBus<BoosterActivatedEvent>.Unsubscribe(OnBoosterActivated);
        EventBus<CurrencyChangedEvent>.Unsubscribe(OnCurrencyChanged);
        EventBus<QaUnlockAllChangedEvent>.Unsubscribe(OnQaUnlockAllChanged);
        KillVisualTween();
    }

    public void Setup(BoosterDataSO data, int currentLevelId, BoosterManager boosterManager)
    {
        _data = data;
        _boosterManager = boosterManager;
        _currentLevelId = currentLevelId;
        _isUsed = false;
        _externalInteractable = true;

        CacheReferences();
        ShowImmediate();

        if (_data == null)
        {
            ClearView();
            return;
        }

        if (iconImage != null)
        {
            iconImage.sprite = _data.icon;
            iconImage.gameObject.SetActive(_data.icon != null);
        }

        RefreshView(); 
    }

    private void CacheReferences()
    {
        if (_rectTransform == null)
            _rectTransform = GetComponent<RectTransform>();

        if (button == null)
            button = GetComponent<Button>();

        if (visualRoot != null && visualCanvasGroup == null)
        {
            visualCanvasGroup = visualRoot.GetComponent<CanvasGroup>();
            if (visualCanvasGroup == null)
                visualCanvasGroup = visualRoot.gameObject.AddComponent<CanvasGroup>();
        }

        if (!_visualLayoutCached && visualRoot != null)
        {
            _visualBasePosition = visualRoot.anchoredPosition;
            _visualBaseScale = visualRoot.localScale;
            _visualLayoutCached = true;
        }
    }

    private void OnClick()
    {
        if (_data == null) return;
        if (_isUsed) return;
        if (!IsUnlocked()) return;

        EventBus<BoosterRequestedEvent>.Raise(new BoosterRequestedEvent
        {
            BoosterId = _data.BoosterId
        });
    }

    private void OnBoosterActivated(BoosterActivatedEvent evt)
    {
        if (_data == null) return;
        if (evt.BoosterId != _data.BoosterId) return;
        if (_isUsed) return;

        _isUsed = true;

        ApplyUsedState();
        Used?.Invoke(this);
    }

    private void OnCurrencyChanged(CurrencyChangedEvent evt)
    {
        RefreshView();
    }

    private void RefreshView()
    {
        if (_data == null)
        {
            ClearView();
            return;
        }

        bool unlocked = IsUnlocked();

        RefreshLockState(unlocked);
        RefreshCostState(unlocked);
        RefreshInteractable(unlocked);
        RefreshVisualAlpha(unlocked);
    }

    private void RefreshLockState(bool unlocked)
    {
        if (lockedOverlay != null)
            lockedOverlay.SetActive(!unlocked);
    }

    private void RefreshCostState(bool unlocked)
    {
        HideAllCostRoots();

        if (!unlocked)
        {
            if(collectedRoot.gameObject.activeSelf) collectedRoot.SetActive(false);
            if(coinCostRoot.gameObject.activeSelf) coinCostRoot.SetActive(false);
            if(adsCostRoot.gameObject.activeSelf) adsCostRoot.SetActive(false);
            return;
        }
        
        if (_isUsed) return;

        var dataManager = DataManager.Instance;

        bool hasFreeUse = _boosterManager != null &&
                          _boosterManager.HasFreeUse(_data.BoosterId);

        int ownedCount = dataManager != null
            ? dataManager.GetBoosterCount(_data.BoosterId)
            : 0;

        bool hasOwnedBooster = ownedCount > 0;
        bool isCollected = hasFreeUse || hasOwnedBooster;

        int currency = dataManager?.PlayerData?.Currency ?? 0;
        bool canAfford = currency >= _data.coinCost;

        if (isCollected)
        {
            if (collectedRoot != null)
                collectedRoot.SetActive(true);

            if (collectedText != null)
            {
                int displayCount = hasFreeUse ? 1 : ownedCount;
                collectedText.SetText(displayCount.ToString());
            }

            return;
        }

        if (canAfford)
        {
            if (coinCostRoot != null)
                coinCostRoot.SetActive(true);

            if (costText != null)
                costText.SetText(_data.coinCost.ToString());

            return;
        }

        if (adsCostRoot != null)
            adsCostRoot.SetActive(true);
    }

    private void RefreshInteractable(bool unlocked)
    {
        bool interactable = unlocked && !_isUsed && _externalInteractable;

        if (button != null)
            button.interactable = interactable;
    }

    private void RefreshVisualAlpha(bool unlocked)
    {
        bool disabled = !unlocked || _isUsed || !_externalInteractable;
        if (!unlocked)
        {
            iconEffect.SetActive(true);
        }
        else
        {
            if(iconEffect != null && iconEffect.activeSelf) iconEffect.SetActive(false);
            SetDimmableColor(disabled);
        }
    }

    private void ApplyUsedState()
    {
        HideAllCostRoots();

        if (button != null)
            button.interactable = false;

        SetDimmableColor(true);
    }

    private void HideAllCostRoots()
    {
        if (collectedRoot != null)
            collectedRoot.SetActive(false);

        if (coinCostRoot != null)
            coinCostRoot.SetActive(false);

        if (adsCostRoot != null)
            adsCostRoot.SetActive(false);
    }

    private void ClearView()
    {
        HideAllCostRoots();

        if (iconImage != null)
        {
            iconImage.sprite = null;
            iconImage.gameObject.SetActive(false);
        }

        if (lockedOverlay != null)
            lockedOverlay.SetActive(false);

        if (button != null)
            button.interactable = false;

        SetDimmableColor(true);
    }

    public void PrepareEnterTweenHidden(float enterOffsetY)
    {
        CacheReferences();
        KillVisualTween();

        if (visualRoot != null)
        {
            visualRoot.anchoredPosition = _visualBasePosition + Vector2.down * enterOffsetY;
            visualRoot.localScale = _visualBaseScale;
        }

        SetVisualAlpha(1f);
    }

    public Tween PlayEnterTween(float enterOffsetY, float duration, Ease ease)
    {
        CacheReferences();
        PrepareEnterTweenHidden(enterOffsetY);

        if (visualRoot == null)
            return null;

        _visualTween = visualRoot
            .DOAnchorPos(_visualBasePosition, duration)
            .SetEase(ease)
            .SetUpdate(true)
            .SetLink(gameObject);

        return _visualTween;
    }

    public Tween PlayUsedHideTween(float duration, Ease ease)
    {
        CacheReferences();
        KillVisualTween();

        if (visualRoot == null)
            return null;

        var sequence = DOTween.Sequence()
            .SetUpdate(true)
            .SetLink(gameObject);

        sequence.Join(visualRoot
            .DOScale(Vector3.zero, duration)
            .SetEase(ease)
            .SetUpdate(true));

        if (visualCanvasGroup != null)
        {
            sequence.Join(visualCanvasGroup
                .DOFade(0f, duration)
                .SetUpdate(true));
        }

        _visualTween = sequence;
        return _visualTween;
    }

    public void ShowImmediate()
    {
        CacheReferences();
        KillVisualTween();

        if (visualRoot != null)
        {
            visualRoot.anchoredPosition = _visualBasePosition;
            visualRoot.localScale = _visualBaseScale;
        }

        SetVisualAlpha(1f);
    }

    private void KillVisualTween()
    {
        _visualTween?.Kill();
        _visualTween = null;

        if (visualRoot != null)
            visualRoot.DOKill();

        if (visualCanvasGroup != null)
            visualCanvasGroup.DOKill();
    }

    private void SetVisualAlpha(float alpha)
    {
        if (visualCanvasGroup != null)
            visualCanvasGroup.alpha = alpha;
    }

    private bool IsUnlocked()
    {
        return QaToolController.IsForceUnlockAllActive
               || (_data != null && _currentLevelId + 1 >= _data.unlockAtLevel);
    }

    public bool CheckUnlocked()
    {
        return IsUnlocked();
    }

    public void SetExternalInteractable(bool interactable)
    {
        if(_externalInteractable == interactable)
            return;

        _externalInteractable = interactable;
        RefreshView();
    }

    private void SetDimmableColor(bool disabled)
    {
        if (dimmableGraphics == null) return;

        Color color = disabled ? disabledColor : normalColor;

        foreach (var graphic in dimmableGraphics)
        {
            if (graphic == null) continue;

            graphic.color = color;
        }
    }

    private void OnQaUnlockAllChanged(QaUnlockAllChangedEvent evt) => RefreshView();
}
