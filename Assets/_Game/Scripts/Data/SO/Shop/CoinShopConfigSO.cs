using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Shop
{
    public enum CoinPackKind
    {
        Iap,
        RewardedAd,
        RemoveAds
    }

    [Serializable]
    public class CoinPackEntry
    {
        public string packId;
        public CoinPackKind kind;
        [Tooltip("Iap / RemoveAds")] public string productId;
        [Tooltip("Iap / RewardedAd. RemoveAds lấy thưởng từ IAPManager")] public int coinAmount;
        [Tooltip("Rỗng = không có nhãn")] public string badge;
        [Tooltip("Hiện khi store chưa trả giá")] public string fallbackPrice;
        [Tooltip("Chỉ Iap. Rỗng = không log Adjust")] public string adjustToken;
    }

    [CreateAssetMenu(fileName = "CoinShopConfig", menuName = "HeroTower/Shop/Coin Shop Config")]
    public class CoinShopConfigSO : ScriptableObject
    {
        [Tooltip("Thứ tự = thứ tự hiển thị")] public List<CoinPackEntry> packs = new();

        [Header("Rewarded pack (0 = không giới hạn)")]
        public int rewardedCooldownSeconds = 1800;
        public int rewardedDailyLimit = 5;
        public string rewardedPlacementId = "CoinShop_Free";

        public IReadOnlyList<CoinPackEntry> Packs => packs;

        public CoinPackEntry RewardedPack => packs.Find(p => p.kind == CoinPackKind.RewardedAd);

        public bool TryGetIapPack(string productId, out CoinPackEntry pack)
        {
            pack = packs.Find(p => p.kind == CoinPackKind.Iap && string.Equals(p.productId, productId, StringComparison.Ordinal));
            return pack != null;
        }
    }
}
