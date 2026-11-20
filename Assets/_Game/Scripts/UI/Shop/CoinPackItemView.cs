using System;
using Cysharp.Text;
using HeroTower.Shop;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class CoinPackItemView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI priceText;
        [SerializeField] private GameObject badgeRoot;
        [SerializeField] private TextMeshProUGUI badgeText;
        [SerializeField] private Button buyButton;
        [SerializeField] private string watchAdsText = "FREE";
        [SerializeField] private string outOfClaimsText = "Hết lượt";

        private CoinPackEntry _entry;
        private Action<CoinPackEntry> _onClick;

        public CoinPackEntry Entry => _entry;

        private void Awake() => buyButton.onClick.AddListener(HandleClick);

        private void OnDestroy() => buyButton.onClick.RemoveListener(HandleClick);

        public void Bind(CoinPackEntry entry, string price, Action<CoinPackEntry> onClick)
        {
            _entry = entry;
            _onClick = onClick;

            if (entry.kind == CoinPackKind.RemoveAds)
                titleText.SetText("REMOVE ADS");
            else
                titleText.SetText(ZString.Concat("+", entry.coinAmount.ToString("N0")));

            var hasBadge = !string.IsNullOrEmpty(entry.badge);
            if (badgeRoot != null) badgeRoot.SetActive(hasBadge);
            if (hasBadge) badgeText?.SetText(entry.badge);

            priceText.SetText(entry.kind == CoinPackKind.RewardedAd ? watchAdsText : price);
            buyButton.interactable = true;
        }

        public void SetRewardedState(bool available, double secondsLeft, bool outOfClaimsToday)
        {
            buyButton.interactable = available;

            if (outOfClaimsToday)
            {
                priceText.SetText(outOfClaimsText);
                return;
            }

            if (available)
            {
                priceText.SetText(watchAdsText);
                return;
            }

            var total = Mathf.CeilToInt((float)secondsLeft);
            priceText.SetText(ZString.Format("{0:00}:{1:00}", total / 60, total % 60));
        }

        private void HandleClick() => _onClick?.Invoke(_entry);
    }
}
