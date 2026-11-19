using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Entities
{
    [System.Serializable]
    public class RewardRoomRewardViewLayout
    {
        public bool isGlow;

        public bool overrideIconLocalPosition;
        public Vector3 iconLocalPosition;

        public bool overrideIconScale;
        public Vector3 iconLocalScale = Vector3.one;

        public bool overrideLabelLocalPosition;
        public Vector3 labelLocalPosition;
    }

    [System.Serializable]
    public class RewardRoomItemTypeViewLayout
    {
        public ItemType itemType;
        public RewardRoomRewardViewLayout layout = new();
    }

    public class RewardRoomVisual : MonoBehaviour
    {
        [Header("Reward Views")]
        [SerializeField] private List<RewardRoomRewardView> rewardViews = new();
        [SerializeField] private float rewardStepDelay = 0.08f;

        [Header("Reward Layouts")]
        [SerializeField] private RewardRoomRewardViewLayout defaultLayout = new();
        [SerializeField] private RewardRoomRewardViewLayout coinLayout = new();
        [SerializeField] private RewardRoomRewardViewLayout keyLayout = new();
        [SerializeField] private RewardRoomRewardViewLayout powerAddLayout = new();
        [SerializeField] private RewardRoomRewardViewLayout powerMultiplyLayout = new();
        [SerializeField] private RewardRoomRewardViewLayout itemDefaultLayout = new();
        [SerializeField] private List<RewardRoomItemTypeViewLayout> itemTypeLayouts = new();

        [Header("Default Icons")]
        [SerializeField] private Sprite coinIcon;
        [SerializeField] private Sprite keyIcon;
        [SerializeField] private Sprite powerAddIcon;
        [SerializeField] private Sprite powerMultiplyIcon;
        [SerializeField] private Sprite fallbackItemIcon;

        private System.Func<ItemDataSO, Sprite> _itemIconResolver;

        public void SetItemIconResolver(System.Func<ItemDataSO, Sprite> resolver) => _itemIconResolver = resolver;

        public void ResetVisual()
        {
            foreach (var view in rewardViews)
                view?.HideImmediate();
        }

        public async UniTask PlayOpenAsync(
            IReadOnlyList<RewardRoomRewardEntry> rewards,
            CancellationToken ct,
            Action<RewardRoomRewardEntry> onRewardShown = null,
            Action<RewardRoomRewardEntry> onRewardHidden = null)
        {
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

                view.Setup(GetRewardIcon(reward), GetRewardLabel(reward), GetRewardLayout(reward));
                
                onRewardShown?.Invoke(reward);
                await view.PlayAsync();
                onRewardHidden?.Invoke(reward);

                if (rewardStepDelay > 0f)
                    await UniTask.Delay(System.TimeSpan.FromSeconds(rewardStepDelay), cancellationToken: ct);
            }
        }

        private Sprite GetItemIcon(ItemDataSO item)
        {
            if (item == null) return fallbackItemIcon;
            var heroIcon = _itemIconResolver?.Invoke(item);
            if (heroIcon != null) return heroIcon;
            return item.icon != null ? item.icon : fallbackItemIcon;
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
                RewardRoomRewardType.Item => GetItemIcon(reward.itemData),
                _ => fallbackItemIcon
            };
        }

        private RewardRoomRewardViewLayout GetRewardLayout(RewardRoomRewardEntry reward)
        {
            if (reward == null)
                return defaultLayout;

            return reward.rewardType switch
            {
                RewardRoomRewardType.Coin => coinLayout ?? defaultLayout,
                RewardRoomRewardType.Key => keyLayout ?? defaultLayout,
                RewardRoomRewardType.Power => reward.powerMode == RewardRoomPowerMode.Multiply
                    ? powerMultiplyLayout ?? defaultLayout
                    : powerAddLayout ?? defaultLayout,
                RewardRoomRewardType.Item => GetItemRewardLayout(reward),
                _ => defaultLayout
            };
        }

        private RewardRoomRewardViewLayout GetItemRewardLayout(RewardRoomRewardEntry reward)
        {
            var itemType = reward.itemData != null ? reward.itemData.itemType : (ItemType?)null;
            if (itemType.HasValue && itemTypeLayouts != null)
            {
                foreach (var itemLayout in itemTypeLayouts)
                {
                    if (itemLayout != null && itemLayout.itemType == itemType.Value)
                        return itemLayout.layout ?? itemDefaultLayout ?? defaultLayout;
                }
            }

            return itemDefaultLayout ?? defaultLayout;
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
