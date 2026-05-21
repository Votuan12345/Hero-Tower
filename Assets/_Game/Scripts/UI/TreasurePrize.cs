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
    }
}