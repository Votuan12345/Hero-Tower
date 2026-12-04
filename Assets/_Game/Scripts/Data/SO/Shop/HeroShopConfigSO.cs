using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Shop
{
    [Serializable]
    public class HeroShopEntry
    {
        [Tooltip("Khớp HeroDataSO.heroId")] public string heroId;
        public PetPriceKind kind;
        [Tooltip("Chỉ Coin")] public int coinPrice;
        [Tooltip("Chỉ Iap (NonConsumable). Trống = chưa bán (nút Mua khoá)")] public string productId;
        [Tooltip("Chỉ Iap: hiện khi store chưa trả giá")] public string fallbackPrice;
    }

    [CreateAssetMenu(fileName = "HeroShopConfig", menuName = "HeroTower/Shop/Hero Shop Config")]
    public class HeroShopConfigSO : ScriptableObject
    {
        public List<HeroShopEntry> entries = new();

        public IReadOnlyList<HeroShopEntry> Entries => entries;

        public bool TryGetByHeroId(string heroId, out HeroShopEntry entry)
        {
            entry = string.IsNullOrEmpty(heroId)
                ? null
                : entries.Find(e => string.Equals(e.heroId, heroId, StringComparison.Ordinal));
            return entry != null;
        }

        public bool TryGetIapByProductId(string productId, out HeroShopEntry entry)
        {
            entry = string.IsNullOrEmpty(productId)
                ? null
                : entries.Find(e => e.kind == PetPriceKind.Iap && string.Equals(e.productId, productId, StringComparison.Ordinal));
            return entry != null;
        }
    }

    public static class HeroShopLogic
    {
        public static bool CanBuyWithCoins(HeroShopEntry entry, bool owned, int currency) =>
            entry != null && entry.kind == PetPriceKind.Coin && !owned && currency >= entry.coinPrice;
    }
}
