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
        [SerializeField] private GameObject usedOverlay;  
        [SerializeField] private GameObject lockedOverlay;

        private BoosterDataSO _data;

        // ─── Init ────────────────────────────────────────────────────────────────

        public void Setup(BoosterDataSO data, int currentLevelId)
        {
            _data = data;

            iconImage.sprite = data.icon;

            bool isUnlocked = currentLevelId + 1 >= data.unlockAtLevel;
            lockedOverlay.SetActive(!isUnlocked);
            button.interactable = isUnlocked;

            usedOverlay.SetActive(false);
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
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            EventBus<BoosterRequestedEvent>.Raise(new BoosterRequestedEvent
            {
                BoosterId = _data.BoosterId
            });
        }

        private void OnBoosterActivated(BoosterActivatedEvent evt)
        {
            if (_data == null || evt.BoosterId != _data.BoosterId) return;
            
            usedOverlay.SetActive(true);
            button.interactable = false;
        }

        private void OnCurrencyChanged(CurrencyChangedEvent evt)
        {
            RefreshCostDisplay();
        }

        // ─── Display ─────────────────────────────────────────────────────────────

        private void RefreshCostDisplay()
        {
            if (_data == null) return;

            bool canAfford = DataManager.Instance != null &&
                             DataManager.Instance.PlayerData.Currency >= _data.coinCost;

            coinCostRoot.SetActive(canAfford);
            adsCostRoot.SetActive(!canAfford);

            if (canAfford)
                costText.SetText(_data.coinCost.ToString());
        }
    }
