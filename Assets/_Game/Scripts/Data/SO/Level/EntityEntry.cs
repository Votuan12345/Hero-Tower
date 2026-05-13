using UnityEngine;
using System;
using Sirenix.OdinInspector;
using HeroTower.Entities;

namespace HeroTower.Level
{
    [Serializable]
    public class EntityEntry
    {
        [AssetsOnly, Required]
        [Tooltip("EnemyDataSO / BossEntityDataSO / ItemDataSO / PrincessDataSO")]
        public EntityDataSO data;

        [Tooltip("-1 = dùng power mặc định từ SO")]
        public int powerOverride = -1;

        public int GetEffectivePower()
        {
            if (data == null) return 0;
            int basePower = data is EnemyDataSO enemy ? enemy.power : 0;
            return powerOverride > 0 ? powerOverride : basePower;
        }
    }
}