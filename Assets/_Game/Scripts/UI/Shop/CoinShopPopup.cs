using System;
using System.Collections.Generic;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Shop;
using UnityEngine;

namespace HeroTower.UI
{
    public class CoinShopPopup : PopupUI
    {
        [SerializeField] private RectTransform content;
        [SerializeField] private CoinPackItemView itemPrefab;

        private readonly List<CoinPackItemView> _items = new();
        private CoinPackItemView _rewardedItem;
        private CoinShopConfigSO _config;
        private bool _isOpen;
        private float _prevTimeScale = 1f;
        private float _refreshTimer;

        private void OnEnable()
        {
            EventBus<RemoveAdsPurchasedEvent>.Subscribe(HandleRemoveAdsPurchased);
            EventBus<CoinPackPurchasedEvent>.Subscribe(HandleCoinPackPurchased);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            EventBus<RemoveAdsPurchasedEvent>.Unsubscribe(HandleRemoveAdsPurchased);
            EventBus<CoinPackPurchasedEvent>.Unsubscribe(HandleCoinPackPurchased);
            RestoreTimeScale();
        }

        public override void Show(Action callback = null)
        {
            if (_isOpen) return;

            _config = IAPManager.Instance != null ? IAPManager.Instance.CoinShopConfig : null;
            if (_config == null)
            {
                Debug.LogWarning("[CoinShopPopup] CoinShopConfig chưa gán trên IAPManager.");
                return;
            }

            _isOpen = true;
            _prevTimeScale = Time.timeScale;
            Time.timeScale = 0f;

            BuildItems();
            base.Show(callback);
        }

        public override void Hide(Action callback = null)
        {
            RestoreTimeScale();
            base.Hide(callback);
        }

        private void RestoreTimeScale()
        {
            if (!_isOpen) return;

            _isOpen = false;
            Time.timeScale = _prevTimeScale;
        }

        private void Update()
        {
            if (!_isOpen || _rewardedItem == null) return;

            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer > 0f) return;

            _refreshTimer = 1f;
            RefreshRewarded();
        }

        private void BuildItems()
        {
            var packs = _config.Packs;
            while (_items.Count < packs.Count)
                _items.Add(Instantiate(itemPrefab, content));

            _rewardedItem = null;
            var hasRemoveAds = DataManager.Instance != null && DataManager.Instance.HasRemoveAds;

            for (int i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                if (i >= packs.Count)
                {
                    item.gameObject.SetActive(false);
                    continue;
                }

                var pack = packs[i];
                item.gameObject.SetActive(pack.kind != CoinPackKind.RemoveAds || !hasRemoveAds);
                item.Bind(pack, GetPrice(pack), HandleItemClicked);

                if (pack.kind == CoinPackKind.RewardedAd && _rewardedItem == null)
                    _rewardedItem = item;
            }

            _refreshTimer = 0f;
            RefreshRewarded();
        }

        private static string GetPrice(CoinPackEntry pack)
        {
            if (pack.kind == CoinPackKind.RewardedAd) return string.Empty;

            var price = IAPManager.Instance != null ? IAPManager.Instance.GetLocalizedPrice(pack.productId) : string.Empty;
            return string.IsNullOrEmpty(price) ? pack.fallbackPrice : price;
        }

        private void RefreshRewarded()
        {
            if (_rewardedItem == null || DataManager.Instance == null) return;

            var record = DataManager.Instance.RewardedCoinPack;
            var secondsLeft = record.SecondsUntilAvailable(DateTime.UtcNow, _config.rewardedCooldownSeconds);
            var outOfClaims = record.ClaimsLeftToday(DateTime.Now, _config.rewardedDailyLimit) <= 0;
            _rewardedItem.SetRewardedState(secondsLeft <= 0 && !outOfClaims, secondsLeft, outOfClaims);
        }

        private void HandleItemClicked(CoinPackEntry pack)
        {
            if (!_canClick) return;
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);

            if (pack.kind == CoinPackKind.RewardedAd)
            {
                ShowRewardedPack();
                return;
            }

            IAPManager.Instance?.BuyPack(pack.productId);
        }

        private void ShowRewardedPack()
        {
            if (ManagerAds.ins == null) return;

            var config = _config;
            ManagerAds.ins.ShowRewarded(ok =>
            {
                if (ok) DataManager.Instance?.TryClaimRewardedCoinPack(config);
                RefreshRewarded();
            }, config.rewardedPlacementId);
        }

        private void HandleRemoveAdsPurchased(RemoveAdsPurchasedEvent evt)
        {
            foreach (var item in _items)
            {
                if (item.Entry != null && item.Entry.kind == CoinPackKind.RemoveAds)
                    item.gameObject.SetActive(false);
            }
        }

        private void HandleCoinPackPurchased(CoinPackPurchasedEvent evt)
        {
            if (_isOpen)
                AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
        }
    }
}
