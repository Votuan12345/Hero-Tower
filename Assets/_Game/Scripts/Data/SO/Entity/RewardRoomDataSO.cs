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
        public bool IsPowerMode => rewardType is  RewardRoomRewardType.Power or RewardRoomRewardType.Item;
        
        public int ApplyPower(int currentPower)
        {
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
        public List<RewardRoomRewardEntry> rewards = new();

        public int GetTotalPower()
        {
            int power = 0;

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
    }
}
