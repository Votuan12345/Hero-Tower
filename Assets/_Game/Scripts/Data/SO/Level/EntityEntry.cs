using HeroTower.Entities;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Level
{
    [Serializable]
    public class EntityEntry
    {
        [AssetsOnly, Required]
        [Tooltip("EnemyDataSO / BossEntityDataSO / ItemDataSO / PrincessDataSO")]
        public EntityDataSO data;

        [Tooltip("-1 = dùng power/value mặc định từ SO")]
        [HideIf(nameof(HidePowerOverride))]
        public int powerOverride = -1;

        public float stopOffsetOverride = -1;
        
        [HideIf(nameof(HideItemTypeOverride))]
        public bool useItemTypeOverride = false;

        [HideIf(nameof(HideItemTypeField))]
        public ItemType itemTypeOverride;

        [HideIf(nameof(HideRewardedAdFlag))]
        [Tooltip("Nếu bật, player phải xem rewarded ads thành công mới nhận item này.")]
        public bool requireRewardedAd = false;

        [HideIf(nameof(HideTeleportPairId))]
        [Tooltip("-1 = dùng Pair Id mặc định từ SO. Chỉ set giá trị khác khi cần tách cặp riêng (map có > 2 cổng cùng loại).")]
        public int teleportPairId = -1;

        [HideIf(nameof(HideTeleportPairId))]
        public Vector2 teleportOffset = Vector2.zero;

        [HideIf(nameof(HideLeverTriggerId))]
        [Tooltip("Id định danh riêng cho Lever này. Bắt buộc set, không dùng chung với Lever khác trên cùng map.")]
        public int leverTriggerId = -1;

        [HideIf(nameof(HideRequiredTriggerIds))]
        [Tooltip("Danh sách Trigger Id (từ Lever) cần ĐỦ hết mới kích hoạt (AND). 1 phần tử = case đơn giản.")]
        public List<int> requiredTriggerIds = new();

        [HideIf(nameof(HideExplosionRadiusOverride))]
        [Tooltip("Override rieng ban kinh no cho Bomber nay. <= 0 = dung explosionRadius mac dinh trong BomberDataSO.")]
        public float explosionRadiusOverride = -1f;

        [HideIf(nameof(HideRangeAttackDamageOverride))]
        [Tooltip("Override riêng sát thương ranged attack cho entity này. -1 = dùng rangeAttackDamage/Power mặc định từ SO.")]
        public int rangeAttackDamageOverride = -1;

        [HideIf(nameof(HideRewardRoomOverride))]
        [Tooltip("Bật để override nội dung Reward Room (contentMode, rewards, ambush) riêng cho node này.")]
        public bool overrideRewardRoomContent = false;

        [HideIf(nameof(HideRewardRoomOverrideFields))]
        public RewardRoomContentMode rewardRoomContentModeOverride;

        [HideIf(nameof(HideRewardRoomOverrideFields))]
        public bool rewardRoomMysteryOverride;

        [HideIf(nameof(HideRewardRoomRewardsOverride))]
        public List<RewardRoomRewardEntry> rewardRoomRewardsOverride = new();

        [HideIf(nameof(HideRewardRoomAmbushOverride))]
        public EnemyDataSO rewardRoomAmbushEnemyDataOverride;

        [HideIf(nameof(HideRewardRoomAmbushOverride))]
        public int rewardRoomAmbushPowerOverride = -1;

        [HideIf(nameof(HideRewardRoomAmbushOverride))]
        public Vector2 rewardRoomAmbushSpawnOffsetOverride;

        private bool HideRewardRoomOverride => data is not RewardRoomDataSO;
        private bool HideRewardRoomOverrideFields => HideRewardRoomOverride || !overrideRewardRoomContent;
        private bool HideRewardRoomRewardsOverride => HideRewardRoomOverrideFields || rewardRoomContentModeOverride != RewardRoomContentMode.Rewards;
        private bool HideRewardRoomAmbushOverride => HideRewardRoomOverrideFields || rewardRoomContentModeOverride != RewardRoomContentMode.EnemyAmbush;

        public float GetEffectiveExplosionRadius()
        {
            if (data is BomberDataSO bomberData)
                return explosionRadiusOverride > 0f ? explosionRadiusOverride : bomberData.explosionRadius;

            return -1f;
        }

        public int GetEffectiveRangeAttackDamage()
        {
            if (data is RangeEnemyDataSO rangeData)
                return rangeAttackDamageOverride >= 0 ? rangeAttackDamageOverride : rangeData.rangeAttackDamage;

            return -1;
        }

        private bool HideRequiredTriggerIds => data is not DoorDataSO;  // session Fog sẽ thêm "&& data is not FogDataSO"

        public List<int> GetEffectiveRequiredTriggerIds() => requiredTriggerIds ?? new List<int>();
        private bool HideLeverTriggerId() => data is not LeverDataSO;
        private bool HideExplosionRadiusOverride() => data is not BomberDataSO;
        private bool HideRangeAttackDamageOverride() => data is not RangeEnemyDataSO;
        public int GetEffectiveLeverTriggerId() => leverTriggerId;

        private bool HideTeleportPairId() => data is not TeleportGateDataSO;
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
            if (data is not CoinEntityDataSO coinEntityData) return 0;
            return powerOverride > 0 ? powerOverride : coinEntityData.coinValue;
        }
        
        public int GetEffectiveTeleportPairId()
        {
            if (data is not TeleportGateDataSO gate) return -1;
            return teleportPairId >= 0 ? teleportPairId : gate.teleportPairId;
        }

        public float GetEffectiveStopOffset()
        {
            if (data == null) return 0f;
            return stopOffsetOverride >= 0 ? stopOffsetOverride : data.stopOffset;
        }

        private bool HidePowerOverride => data is not ItemDataSO and not EnemyDataSO and not CoinEntityDataSO;

        public ItemType? GetEffectiveItemType() =>
            useItemTypeOverride ? itemTypeOverride : null;

        private bool HideItemTypeOverride()
        {
            return !(data is ItemDataSO);
        }

        private bool HideItemTypeField() => HideItemTypeOverride() || !useItemTypeOverride;

        private bool HideRewardedAdFlag()
        {
            return data is not ItemDataSO item || !item.IsEquipment;
        }
    }
}
