using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Shop
{
    public enum PetPriceKind
    {
        Coin,
        Iap
    }

    [Serializable]
    public class PetShopEntry
    {
        [Tooltip("Khớp PetDataSO.petId")] public string petId;
        public PetPriceKind kind;
        [Tooltip("Chỉ Coin")] public int coinPrice;
        [Tooltip("Chỉ Iap (NonConsumable)")] public string productId;
        [Tooltip("Chỉ Iap: hiện khi store chưa trả giá")] public string fallbackPrice;
    }

    [CreateAssetMenu(fileName = "PetShopConfig", menuName = "HeroTower/Shop/Pet Shop Config")]
    public class PetShopConfigSO : ScriptableObject
    {
        public List<PetShopEntry> entries = new();

        public IReadOnlyList<PetShopEntry> Entries => entries;

        public bool TryGetByPetId(string petId, out PetShopEntry entry)
        {
            entry = string.IsNullOrEmpty(petId)
                ? null
                : entries.Find(e => string.Equals(e.petId, petId, StringComparison.Ordinal));
            return entry != null;
        }

        public bool TryGetIapByProductId(string productId, out PetShopEntry entry)
        {
            entry = string.IsNullOrEmpty(productId)
                ? null
                : entries.Find(e => e.kind == PetPriceKind.Iap && string.Equals(e.productId, productId, StringComparison.Ordinal));
            return entry != null;
        }
    }
}
