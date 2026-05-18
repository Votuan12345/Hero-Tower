using UnityEngine;

namespace HeroTower.Booster
{
    public abstract class BoosterDataSO : ScriptableObject
    {
        public abstract string BoosterId { get; }
        
        [Header("Base Info")]
        public string displayName;
        [TextArea] public string description;
        public Sprite icon;
        public int unlockAtLevel;
        public int coinCost;
    }
}
