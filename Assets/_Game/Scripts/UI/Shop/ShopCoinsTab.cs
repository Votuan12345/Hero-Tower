using System;
using System.Collections.Generic;
using Cysharp.Text;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Shop;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class ShopCoinsTab : MonoBehaviour
    {
        [Serializable]
        private class CoinPackSlot
        {
            [Tooltip("Khớp CoinPackEntry.packId")] public string packId;
            public GameObject root;
            public Button button;
            public TextMeshProUGUI priceText;
            public TextMeshProUGUI coinText;
        }

        [SerializeField] private List<CoinPackSlot> slots = new();
        [SerializeField] private string watchAdsText = "Free";
        [SerializeField] private string outOfClaimsText = "Hết lượt";

        private CoinShopConfigSO _config;
        private CoinPackSlot _rewardedSlot;
        private float _refreshTimer;

        private void Awake()
        {
            foreach (var slot in slots)
            {
                var packId = slot.packId;
                slot.button.onClick.AddListener(() => HandleSlotClicked(packId));
            }
        }

        private void OnEnable()
        {
            EventBus<RemoveAdsPurchasedEvent>.Subscribe(HandleRemoveAdsPurchased);
            Bind();
        }

        private void OnDisable() => EventBus<RemoveAdsPurchasedEvent>.Unsubscribe(HandleRemoveAdsPurchased);

        private void Update()
        {
            if (_rewardedSlot == null) return;

            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer > 0f) return;

            _refreshTimer = 1f;
            RefreshRewarded();
        }

        private void Bind()
        {
            _config = IAPManager.Instance != null ? IAPManager.Instance.CoinShopConfig : null;
            _rewardedSlot = null;
            if (_config == null)
            {
                Debug.LogWarning("[ShopCoinsTab] CoinShopConfig chưa gán trên IAPManager.");
                return;
            }

            var hasRemoveAds = DataManager.Instance != null && DataManager.Instance.HasRemoveAds;

            foreach (var slot in slots)
            {
                var pack = FindPack(slot.packId);
                var visible = pack != null && (pack.kind != CoinPackKind.RemoveAds || !hasRemoveAds);
                if (slot.root != null) slot.root.SetActive(visible);
                if (pack == null) continue;

                switch (pack.kind)
                {
                    case CoinPackKind.RewardedAd:
                        _rewardedSlot ??= slot;
                        slot.coinText?.SetText(pack.coinAmount.ToString());
                        break;
                    case CoinPackKind.RemoveAds:
                        slot.priceText?.SetText(GetPrice(pack));
                        if (IAPManager.Instance != null)
                            slot.coinText?.SetText(ZString.Concat("+", IAPManager.Instance.RemoveAdsBundleCoinReward, " Coins"));
                        break;
                    default:
                        slot.priceText?.SetText(GetPrice(pack));
                        slot.coinText?.SetText(pack.coinAmount.ToString());
                        break;
                }
            }

            _refreshTimer = 0f;
            RefreshRewarded();
        }

        private CoinPackEntry FindPack(string packId)
        {
            foreach (var pack in _config.Packs)
            {
                if (pack.packId == packId) return pack;
            }

            return null;
        }

        private static string GetPrice(CoinPackEntry pack)
        {
            var price = IAPManager.Instance != null ? IAPManager.Instance.GetLocalizedPrice(pack.productId) : string.Empty;
            return string.IsNullOrEmpty(price) ? pack.fallbackPrice : price;
        }

        private void RefreshRewarded()
        {
            if (_rewardedSlot == null || DataManager.Instance == null) return;

            var record = DataManager.Instance.RewardedCoinPack;
            var secondsLeft = record.SecondsUntilAvailable(DateTime.UtcNow, _config.rewardedCooldownSeconds);
            var outOfClaims = record.ClaimsLeftToday(DateTime.Now, _config.rewardedDailyLimit) <= 0;
            var available = secondsLeft <= 0 && !outOfClaims;

            _rewardedSlot.button.interactable = available;
            if (_rewardedSlot.priceText == null) return;

            if (outOfClaims) _rewardedSlot.priceText.SetText(outOfClaimsText);
            else if (available) _rewardedSlot.priceText.SetText(watchAdsText);
            else
            {
                var total = Mathf.CeilToInt((float)secondsLeft);
                _rewardedSlot.priceText.SetText(ZString.Format("{0:00}:{1:00}", total / 60, total % 60));
            }
        }

        private void HandleSlotClicked(string packId)
        {
            if (_config == null) return;

            var pack = FindPack(packId);
            if (pack == null) return;

            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);

            if (pack.kind == CoinPackKind.RewardedAd)
            {
                ShowRewarded();
                return;
            }

            IAPManager.Instance?.BuyPack(pack.productId);
        }

        private void ShowRewarded()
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
            foreach (var slot in slots)
            {
                var pack = _config != null ? FindPack(slot.packId) : null;
                if (pack != null && pack.kind == CoinPackKind.RemoveAds && slot.root != null)
                    slot.root.SetActive(false);
            }
        }
    }
}
