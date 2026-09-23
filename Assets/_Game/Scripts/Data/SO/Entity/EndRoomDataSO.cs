using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Entities
{
    [CreateAssetMenu(fileName = "EndRoom_Data", menuName = "HeroTower/Entities/End Room")]
    public class EndRoomDataSO : EntityDataSO
    {
        [Header("Rewards")]
        [ValidateInput(nameof(IsRewardsListValid),
            "EndRoom thường không dùng Power hoặc Item (level đã kết thúc, không còn điểm để áp dụng). Có thể mở rộng sau nếu thật sự cần.")]
        public List<RewardRoomRewardEntry> rewards = new();
        public bool skipKeyRewardView = true;

        public int GetTotalCoinReward()
        {
            var total = 0;
            if (rewards == null) return total;

            foreach (var reward in rewards)
            {
                if (reward != null && reward.rewardType == RewardRoomRewardType.Coin)
                    total += Mathf.Max(0, reward.value);
            }

            return total;
        }

        private bool IsRewardsListValid(List<RewardRoomRewardEntry> list)
        {
            if (list == null) return true;

            foreach (var reward in list)
            {
                if (reward != null && reward.IsPowerMode)
                    return false;
            }

            return true;
        }
    }
}