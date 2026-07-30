using System;
using HeroTower.Booster;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.UI
{
    [Serializable]
    public class TreasurePrize
    {
        [HideIf(nameof(IsBooster))]
        public int coinAmount;
        
        [HideIf(nameof(HideBooster))]
        public BoosterDataSO booster;
        
        public bool IsBooster => booster != null;
        public bool IsValid   => coinAmount > 0 || booster != null;
        
        private bool HideBooster() => coinAmount > 0;
        
        /// <summary>
        /// Coin prizes are always available. Booster prizes require the booster
        /// to be unlocked at the given level (currentLevelId is 0-based,
        /// unlockAtLevel is the real 1-based level — same convention as BoosterDatabaseSO.IsUnlocked).
        /// </summary>
        public bool IsAvailableAt(int currentLevelId)
        {
            if (!IsBooster) return IsValid;
            return currentLevelId + 1 >= booster.unlockAtLevel;
        }
    }
}