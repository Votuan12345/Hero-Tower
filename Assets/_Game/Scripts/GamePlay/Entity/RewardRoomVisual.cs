using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HeroTower.Entities
{
    public class RewardRoomVisual : MonoBehaviour
    {
        [Header("Chest")]
        [SerializeField] private GameObject closedChest;
        [SerializeField] private GameObject openedChest;

        [Header("Reward Views")]
        [SerializeField] private List<RewardRoomRewardView> rewardViews = new();
        [SerializeField] private float rewardStepDelay = 0.08f;

        [Header("Default Icons")]
        [SerializeField] private Sprite coinIcon;
        [SerializeField] private Sprite keyIcon;
        [SerializeField] private Sprite powerAddIcon;
        [SerializeField] private Sprite powerMultiplyIcon;
        [SerializeField] private Sprite fallbackItemIcon;

        public void ResetVisual()
        {
            if (closedChest != null) closedChest.SetActive(true);
            if (openedChest != null) openedChest.SetActive(false);

            foreach (var view in rewardViews)
                view?.HideImmediate();
        }

        public async UniTask PlayOpenAsync(IReadOnlyList<RewardRoomRewardEntry> rewards, CancellationToken ct)
        {
            if (closedChest != null) closedChest.SetActive(false);
            if (openedChest != null) openedChest.SetActive(true);

            if (rewards == null || rewards.Count == 0)
                return;

            var viewIndex = 0;
            foreach (var reward in rewards)
            {
                ct.ThrowIfCancellationRequested();
                if (reward == null) continue;

                if (viewIndex >= rewardViews.Count)
                {
                    GameLogger.LogWarning("[RewardRoomVisual] Not enough reward views to display all rewards.");
                    break;
                }

                var view = rewardViews[viewIndex++];
                if (view == null) continue;

                view.Setup(GetRewardIcon(reward), GetRewardLabel(reward));
                await view.PlayAsync();

                if (rewardStepDelay > 0f)
                    await UniTask.Delay(System.TimeSpan.FromSeconds(rewardStepDelay), cancellationToken: ct);
            }
        }

        private Sprite GetRewardIcon(RewardRoomRewardEntry reward)
        {
            return reward.rewardType switch
            {
                RewardRoomRewardType.Coin => coinIcon,
                RewardRoomRewardType.Key => keyIcon,
                RewardRoomRewardType.Power => reward.powerMode == RewardRoomPowerMode.Multiply
                    ? powerMultiplyIcon
                    : powerAddIcon,
                RewardRoomRewardType.Item => reward.itemData != null && reward.itemData.icon != null
                    ? reward.itemData.icon
                    : fallbackItemIcon,
                _ => fallbackItemIcon
            };
        }

        private static string GetRewardLabel(RewardRoomRewardEntry reward)
        {
            return reward.rewardType switch
            {
                RewardRoomRewardType.Coin => $"+{Mathf.Max(0, reward.value)}",
                RewardRoomRewardType.Key => $"+{Mathf.Max(0, reward.value)}",
                RewardRoomRewardType.Power => reward.powerMode == RewardRoomPowerMode.Multiply
                    ? $"x{Mathf.Max(1, reward.value)}"
                    : $"+{Mathf.Max(0, reward.value)}",
                RewardRoomRewardType.Item => GetItemRewardLabel(reward),
                _ => string.Empty
            };
        }

        private static string GetItemRewardLabel(RewardRoomRewardEntry reward)
        {
            if (reward.itemData == null)
                return string.Empty;

            if (reward.powerMode == RewardRoomPowerMode.Multiply)
                return $"x{Mathf.Max(1, reward.value)}";

            if (reward.powerMode == RewardRoomPowerMode.Add)
                return $"+{Mathf.Max(0, reward.value)}";

            if (!string.IsNullOrEmpty(reward.itemData.displayName))
                return reward.itemData.displayName;

            return reward.itemData.name;
        }
    }
}
