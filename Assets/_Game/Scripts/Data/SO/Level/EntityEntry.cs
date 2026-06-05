using UnityEngine;
using System;
using Sirenix.OdinInspector;
using HeroTower.Entities;
using HeroTower.Shared;

namespace HeroTower.Level
{
    [Serializable]
    public class EntityEntry
    {
        [AssetsOnly, Required]
        [Tooltip("EnemyDataSO / BossEntityDataSO / ItemDataSO / PrincessDataSO")]
        public EntityDataSO data;
        
        [Tooltip("-1 = dùng power/value mặc định từ SO")]
        public int powerOverride = -1;
        
        [HideIf(nameof(HideItemTypeOverride))]
        public bool useItemTypeOverride = false;
        
        [HideIf(nameof(HideItemTypeField))]
        public ItemType itemTypeOverride;

        [HideIf(nameof(HideRewardedAdFlag))]
        [Tooltip("Nếu bật, player phải xem rewarded ads thành công mới nhận item này.")]
        public bool requireRewardedAd = false;
        
        public int GetEffectivePower()
        {
            if (data == null) return 0;
            int basePower = data is EnemyDataSO enemy ? enemy.power : 0;
            return powerOverride > 0 ? powerOverride : basePower;
        }
        
        public int GetEffectiveValue()
        {
            if (data is not ItemDataSO item) return 0;
            return powerOverride > 0 ? powerOverride : item.value;
        }

        public int GetEffectCoinValue()
        {
            if(data is not CoinEntityDataSO coinEntityData) return 0;
            return powerOverride > 0 ? powerOverride : coinEntityData.coinValue;
        }
        
        public ItemType? GetEffectiveItemType() =>
            useItemTypeOverride ? itemTypeOverride : null;
        
        private bool HideItemTypeOverride()
        {
            return !(data is ItemDataSO);
        }
        
        private bool HideItemTypeField() => HideItemTypeOverride() || !useItemTypeOverride;

        private bool HideRewardedAdFlag()
        {
            return data is not ItemDataSO item || (!item.IsWeapon && !item.isArmor);
        }
    }
}
