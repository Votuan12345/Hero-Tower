using System;
using HeroTower.Entities;
using UnityEngine;

namespace HeroTower.Booster
{
    [CreateAssetMenu(fileName = "GodBlessing", menuName = "HeroTower/Booster/God Blessing")]
    public class GodBlessingDataSO : BoosterDataSO
    {
        public const string ID = "god_blessing";
        public override string BoosterId => ID;
        
        [Header("God Blessing Config")]
        [Tooltip("Hệ số nhân power khi activate. Default = 2 (nhân đôi).")]
        public int powerMultiplier = 2;
        
        public SkinDataSO skinData;
        public WeaponDataSO weaponData;
    }
}
