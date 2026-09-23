using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Entities
{
    public enum RewardRoomRewardType
    {
        Coin,
        Key,
        Power,
        Item
    }

    public enum RewardRoomPowerMode
    {
        None,
        Add,
        Multiply
    }

    public enum RewardRoomContentMode
    {
        Rewards,
        EnemyAmbush
    }

    [Serializable]
    public class RewardRoomRewardEntry
    {
        public RewardRoomRewardType rewardType;

        [ShowIf(nameof(ShowItemData))]
        [AssetsOnly]
        public ItemDataSO itemData;

        [ShowIf(nameof(ShowPowerMode))]
        public RewardRoomPowerMode powerMode = RewardRoomPowerMode.None;

        [ShowIf(nameof(ShowValue))]
        [Tooltip("Coin: amount. Key: amount. Power Add: +power. Power Multiply: x value.")]
        public int value = 1;
        
        public bool IsPowerReward => powerMode != RewardRoomPowerMode.None && IsPowerMode;
        public bool IsItemReward => rewardType == RewardRoomRewardType.Item && IsPowerMode;
        public bool IsPowerMode => rewardType is RewardRoomRewardType.Power or RewardRoomRewardType.Item;
        
        public int ApplyPower(int currentPower)
        {
            if (!IsPowerMode) return currentPower;

            return powerMode switch
            {
                RewardRoomPowerMode.Add => currentPower + value,
                RewardRoomPowerMode.Multiply => Mathf.RoundToInt(currentPower * Mathf.Max(1, value)),
                _ => currentPower
            };
        }
        
        #region Editor
        private bool ShowValue()
        {
            return rewardType is RewardRoomRewardType.Coin
                or RewardRoomRewardType.Key
                || powerMode != RewardRoomPowerMode.None;
        }

        private bool ShowPowerMode()
        {
            return rewardType is RewardRoomRewardType.Power or RewardRoomRewardType.Item;
        }

        private bool ShowItemData()
        {
            return rewardType == RewardRoomRewardType.Item;
        }
        #endregion
        
    }

    [CreateAssetMenu(fileName = "RewardRoom_", menuName = "HeroTower/Entities/Reward Room")]
    public class RewardRoomDataSO : EntityDataSO
    {
        [Header("Reward Room")]
        [EnumToggleButtons]
        public RewardRoomContentMode contentMode = RewardRoomContentMode.Rewards;
        
        public bool mystery;
        
        [ShowIf(nameof(IsRewardsMode))]
        public List<RewardRoomRewardEntry> rewards = new();

        [ShowIf(nameof(IsRewardsMode))]
        [Tooltip("Bật: Key không hiện popup icon+label riêng (RewardRoomRewardView) — chỉ cộng số ngầm + chạy KeyFly như cũ.")]
        public bool skipKeyRewardView = true;

        [Header("Enemy Ambush")]
        [ShowIf(nameof(IsEnemyAmbushMode))]
        [AssetsOnly]
        [ValidateInput(nameof(IsAmbushEnemyDataValid), "Assign a regular EnemyDataSO. Boss ambush is not supported yet.")]
        public EnemyDataSO ambushEnemyData;

        [ShowIf(nameof(IsEnemyAmbushMode))]
        [Tooltip("-1 = use enemy default power.")]
        public int ambushPowerOverride = -1;

        [ShowIf(nameof(IsEnemyAmbushMode))]
        public Vector2 ambushSpawnOffset = Vector2.zero;
        
        public bool IsRewardsMode => contentMode == RewardRoomContentMode.Rewards;
        public bool IsEnemyAmbushMode => contentMode == RewardRoomContentMode.EnemyAmbush;
        public bool HasAmbushEnemy => IsEnemyAmbushMode && ambushEnemyData != null;

        public int GetAmbushEnemyPower()
        {
            if (!HasAmbushEnemy)
                return 0;

            return ambushPowerOverride > 0
                ? ambushPowerOverride
                : ambushEnemyData.power;
        }

        public int GetTotalPower()
        {
            int power = 0;

            if (!IsRewardsMode)
                return power;

            foreach (var reward in rewards)
            {
                if(reward == null) continue;
                if(!reward.IsPowerMode) continue;
                
                power = reward.ApplyPower(power);
            }
            
            return power;
        }
        
        public int GetTotalPowerAdd()
        {
            int totalAdd = 0;

            if (!IsRewardsMode)
                return totalAdd;

            foreach (var reward in rewards)
            {
                if (reward == null) continue;
                if (!reward.IsPowerReward) continue;
                if (reward.powerMode != RewardRoomPowerMode.Add) continue;

                totalAdd += reward.value;
            }

            return totalAdd;
        }

        public int GetTotalPowerMultiplier()
        {
            int totalMultiplier = 1;

            if (!IsRewardsMode)
                return totalMultiplier;

            foreach (var reward in rewards)
            {
                if (reward == null) continue;
                if (!reward.IsPowerReward) continue;
                if (reward.powerMode != RewardRoomPowerMode.Multiply) continue;

                totalMultiplier *= Mathf.Max(1, reward.value);
            }

            return totalMultiplier;
        }

        public bool HasPowerAddReward()
        {
            return GetTotalPowerAdd() != 0;
        }

        public bool HasPowerMultiplyReward()
        {
            return GetTotalPowerMultiplier() > 1;
        }

        public string GetPreviewPowerLabel()
        {
            if (!IsRewardsMode || rewards == null || rewards.Count == 0 || mystery)
                return "?";

            var totalAdd = 0;
            var totalMultiplier = 1;

            foreach (var reward in rewards)
            {
                if (reward == null || !reward.IsPowerReward)
                    continue;

                switch (reward.powerMode)
                {
                    case RewardRoomPowerMode.Add:
                        totalAdd += Mathf.Max(0, reward.value);
                        break;
                    case RewardRoomPowerMode.Multiply:
                        totalMultiplier *= Mathf.Max(1, reward.value);
                        break;
                }
            }

            if (totalMultiplier > 1)
                return $"x{totalMultiplier}";
            
            if (totalAdd > 0)
                return $"+{totalAdd}";

            return "?";
        }

        private bool IsAmbushEnemyDataValid(EnemyDataSO enemyData)
        {
            if (!IsEnemyAmbushMode)
                return true;

            return enemyData != null && enemyData is not BossEntityDataSO;
        }
    }
}
