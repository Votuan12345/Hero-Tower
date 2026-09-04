using Cysharp.Text;
using HeroTower.Core;
using HeroTower.Events;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class RemoveAdsOfferPopup : PopupUI
    {
        [Header("Display")]
        [SerializeField] private TextMeshProUGUI priceText;
        [SerializeField] private TextMeshProUGUI coinRewardText;
        [SerializeField] private Button buyButton;
        [SerializeField] private string fallbackPriceText = "$2.99";

        private Action _onClosed;

        protected override void Awake()
        {
            base.Awake();
            buyButton.onClick.AddListener(OnClickBuy);
        }

        private void OnEnable()
        {
            EventBus<RemoveAdsPurchasedEvent>.Subscribe(HandlePurchased);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            EventBus<RemoveAdsPurchasedEvent>.Unsubscribe(HandlePurchased);
        }

        public void Setup(Action onClosed)
        {
            _onClosed = onClosed;

            var coinReward = IAPManager.Instance != null ? IAPManager.Instance.RemoveAdsBundleCoinReward : 0;
            coinRewardText?.SetText(ZString.Concat("+", coinReward, " COINS"));

            var localizedPrice = IAPManager.Instance?.GetLocalizedPrice(IAPManager.RemoveAdsBundleProductId);
            priceText?.SetText(string.IsNullOrEmpty(localizedPrice) ? fallbackPriceText : localizedPrice);
        }

        private void OnClickBuy()
        {
            if (!_canClick) return;
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            IAPManager.Instance?.BuyPack(IAPManager.RemoveAdsBundleProductId);
        }

        private void HandlePurchased(RemoveAdsPurchasedEvent evt) => Hide();

        public override void Hide(Action callback = null)
        {
            base.Hide(() =>
            {
                callback?.Invoke();
                _onClosed?.Invoke();
                _onClosed = null;
            });
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            buyButton.onClick.RemoveListener(OnClickBuy);
        }
    }
}