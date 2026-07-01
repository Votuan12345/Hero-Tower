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
        [SerializeField] private Image bg;  
        [SerializeField] private GameObject lockedOverlay;
        [SerializeField] private GameObject collectedRoot;
        [SerializeField] private TextMeshProUGUI collectedText;
        [SerializeField] private CanvasGroup canvasGroup;
        
        private BoosterDataSO _data;
        private RectTransform _rectTransform;

        private bool _isUsed;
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
        
        // ─── Init ────────────────────────────────────────────────────────────────

        public void Setup(BoosterDataSO data, int currentLevelId)
        {
            _data = data;
            _isUsed  = false;
            _rectTransform = GetComponent<RectTransform>();
            iconImage.sprite = data.icon;
            if(!iconImage.gameObject.activeSelf) iconImage.gameObject.SetActive(true);

            bool isUnlocked = currentLevelId + 1 >= data.unlockAtLevel;
            lockedOverlay.SetActive(!isUnlocked);
            button.interactable = isUnlocked;

            SetAlpha(bg, 1);
            RefreshCostDisplay();
        }

        private void OnEnable()
        {
            button.onClick.AddListener(OnClick);
            EventBus<BoosterActivatedEvent>.Subscribe(OnBoosterActivated);
            EventBus<CurrencyChangedEvent>.Subscribe(OnCurrencyChanged);
        }

        private void OnDisable()
        {
            button.onClick.RemoveListener(OnClick);
            EventBus<BoosterActivatedEvent>.Unsubscribe(OnBoosterActivated);
            EventBus<CurrencyChangedEvent>.Unsubscribe(OnCurrencyChanged);
        }

        // ─── Events ──────────────────────────────────────────────────────────────

        private void OnClick()
        {
            if (_data == null) return;
            // AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            EventBus<BoosterRequestedEvent>.Raise(new BoosterRequestedEvent
            {
                BoosterId = _data.BoosterId
            });
        }

        private void OnBoosterActivated(BoosterActivatedEvent evt)
        {
            if (_data == null || evt.BoosterId != _data.BoosterId || _isUsed) return;
            _isUsed = true;
            
            SetAlpha(bg, 0.7f);
            button.interactable = false;
            
            if(collectedRoot.activeSelf) collectedRoot.SetActive(false);
            if(coinCostRoot.activeSelf) coinCostRoot.SetActive(false);
            if(adsCostRoot.activeSelf) adsCostRoot.SetActive(false);
        }

        private void OnCurrencyChanged(CurrencyChangedEvent evt)
        {
            RefreshCostDisplay();
        }

        // ─── Display ─────────────────────────────────────────────────────────────

        private void RefreshCostDisplay()
        {
            if (_data == null || _isUsed) return;
            
            var dataManager = DataManager.Instance;
            
            bool hasFreeUse = BoosterManager.Instance != null && BoosterManager.Instance.HasFreeUse(_data.BoosterId);
            bool isCollected = hasFreeUse || (dataManager != null && dataManager.HasBooster(_data.BoosterId));
            bool canAfford = dataManager != null &&
                             dataManager.PlayerData.Currency >= _data.coinCost;
            
            collectedRoot.SetActive(isCollected);
            coinCostRoot.SetActive(canAfford && !isCollected);
            adsCostRoot.SetActive(!canAfford && !isCollected);

            if (hasFreeUse)
            {
                collectedText.SetText("1");
            }
            else if (isCollected)
            {
                collectedText.SetText(dataManager.GetBoosterCount(_data.BoosterId).ToString());
            }
            else if (canAfford)
            {
                costText.SetText(_data.coinCost.ToString());
            }
        }

        private void SetAlpha(Image img, float alpha)
        {
            if (img != null)
            {
                Color color = img.color;
                color.a = alpha;
                img.color = color;
            }
        }

        public void SetInteractable(bool interactable)
        {
            if (canvasGroup == null) return;

            if (interactable)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
            }
            else
            {
                canvasGroup.alpha = 0.5f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
        }
    }
