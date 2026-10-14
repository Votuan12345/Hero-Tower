using System.Collections.Generic;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Relic
{
    public enum CoinFallbackAdMode
    {
        ReplacesCoinSlot,
        ConsumesAdSlot
    }

    [CreateAssetMenu(fileName = "RelicDatabase", menuName = "HeroTower/Relic/Relic Database")]
    public class RelicDatabaseSO : ScriptableObject
    {
        [SerializeField] private List<RelicDataSO> relics = new();

        [Header("Energy")]
        [SerializeField, Min(1)] private int maxEnergy = 10;
        [SerializeField, Min(1)] private int maxRelics = 5;
        [Tooltip("Energy nhận theo tier I / II / III / IV.")]
        [SerializeField] private int[] energyPerTier = { 1, 2, 3, 4 };

        [Header("Reroll")]
        [SerializeField, Min(0)] private int rerollCoinCost = 200;
        [SerializeField, Min(0)] private int maxAdRerollsPerRun = 2;
        [Tooltip("Lượt Ads thay Coin (khi thiếu Coin) dùng lượt Coin hay trừ vào lượt RV.")]
        [SerializeField] private CoinFallbackAdMode coinFallbackAdMode = CoinFallbackAdMode.ReplacesCoinSlot;

        public IReadOnlyList<RelicDataSO> Relics => relics;
        public int MaxEnergy => maxEnergy;
        public int MaxRelics => maxRelics;
        public int RerollCoinCost => rerollCoinCost;
        public int MaxAdRerollsPerRun => maxAdRerollsPerRun;
        public CoinFallbackAdMode CoinFallbackAdMode => coinFallbackAdMode;

        public int GetEnergyForTier(EnemyEnergyTier tier)
        {
            int index = (int)tier - 1;
            if (energyPerTier == null || index < 0 || index >= energyPerTier.Length)
                return 0;

            return energyPerTier[index];
        }

        public RelicDataSO Find(string relicId)
        {
            if (string.IsNullOrEmpty(relicId))
                return null;

            for (int i = 0; i < relics.Count; i++)
            {
                if (relics[i] != null && relics[i].relicId == relicId)
                    return relics[i];
            }

            return null;
        }
    }
}
