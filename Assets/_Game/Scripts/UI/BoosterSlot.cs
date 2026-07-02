using System;
using HeroTower.Booster;
using HeroTower.Core;
using HeroTower.Events;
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

    [Header("Visual")]
    [SerializeField] private float normalAlpha = 1f;
    [SerializeField] private float disabledAlpha = 0.7f;

    private BoosterDataSO _data;
    private RectTransform _rectTransform;
    private int _currentLevelId;
    private bool _isUsed;
    private bool _externalInteractable = true;

    public string BoosterId => _data != null ? _data.BoosterId : string.Empty;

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
    }

    private void OnDisable()
    {
        EventBus<BoosterActivatedEvent>.Unsubscribe(OnBoosterActivated);
        EventBus<CurrencyChangedEvent>.Unsubscribe(OnCurrencyChanged);
    }

    public void Setup(BoosterDataSO data, int currentLevelId)
    {
        _data = data;
        _currentLevelId = currentLevelId;
        _isUsed = false;
        _externalInteractable = true;

        CacheReferences();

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
        //RefreshVisualAlpha(unlocked);
    }

    private void RefreshLockState(bool unlocked)
    {
        if (lockedOverlay != null)
            lockedOverlay.SetActive(!unlocked);
    }

    private void RefreshCostState(bool unlocked)
    {
        HideAllCostRoots();

        if (!unlocked) return;
        if (_isUsed) return;

        var dataManager = DataManager.Instance;

        bool hasFreeUse = BoosterManager.Instance != null &&
                          BoosterManager.Instance.HasFreeUse(_data.BoosterId);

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
        //SetAlpha(bg, disabled ? disabledAlpha : normalAlpha);
    }

    private void ApplyUsedState()
    {
        HideAllCostRoots();

        if (button != null)
            button.interactable = false;

        //SetAlpha(bg, disabledAlpha);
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

        //SetAlpha(bg, disabledAlpha);
    }

    private bool IsUnlocked()
    {
        return _data != null && _currentLevelId + 1 >= _data.unlockAtLevel;
    }

    public bool CheckUnlocked()
    {
        return IsUnlocked();
    }

    public void SetExternalInteractable(bool interactable)
    {
        _externalInteractable = interactable;
        RefreshView();
    }

    private void SetAlpha(Image img, float alpha)
    {
        if (img == null) return;

        Color color = img.color;
        color.a = alpha;
        img.color = color;
    }
}