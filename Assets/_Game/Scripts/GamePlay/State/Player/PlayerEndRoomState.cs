using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Shared;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;

namespace HeroTower.Player
{
    public class PlayerEndRoomState : PlayerBaseState
    {
        private MapNode _targetNode;

        public PlayerEndRoomState(PlayerStateMachine sm) : base(sm) { }

        public void Setup(MapNode node) => _targetNode = node;

        public override void OnEnter()
        {
            player.SetInputEnabled(false);
            ExecuteAsync(player.InteractionToken).Forget();
        }

        private async UniTaskVoid ExecuteAsync(CancellationToken ct)
        {
            try
            {
                player.SpineAnimator.PlayIdle();

                var endRoom = _targetNode.Entities
                    .OfType<EndRoomEntity>()
                    .FirstOrDefault();

                if (endRoom != null)
                {
                    var openDirection = GetOppositeOpenDirection(
                        endRoom.transform.position, player.transform.position, endRoom.IsFaceRight);

                    var visibleRewards = BuildVisibleRewards(endRoom.Rewards);
                    var coinAmount = 0;
                    var nodeId = _targetNode.NodeId;
                    var applyIndex = 0;

                    void ApplyRevealedReward(RewardRoomRewardEntry reward)
                    {
                        if (reward == null) return;

                        switch (reward.rewardType)
                        {
                            case RewardRoomRewardType.Coin:
                                coinAmount = Mathf.Max(0, reward.value);
                                break;
                            case RewardRoomRewardType.Key:
                                EventBus<ItemCollectedEvent>.Raise(new ItemCollectedEvent
                                {
                                    ItemType = ItemType.Key,
                                    Value = Mathf.Max(0, reward.value),
                                    NodeId = nodeId
                                });
                                break;
                            default:
                                GameLogger.LogWarning(
                                    $"[EndRoom] Reward type '{reward.rewardType}' chưa được hỗ trợ ở EndRoom — bỏ qua.");
                                break;
                        }
                    }

                    await endRoom.PlayOpenAsync(
                           openDirection,
                           visibleRewards,
                           ct,
                           onRewardShown: _ => AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxGetPoint),
                           onRewardHidden: _ =>
                           {
                               if (applyIndex < visibleRewards.Count)
                                   ApplyRevealedReward(visibleRewards[applyIndex++]);
                           });
                    while (applyIndex < visibleRewards.Count)
                        ApplyRevealedReward(visibleRewards[applyIndex++]);

                    if (coinAmount > 0)
                        await GameManager.Instance.PlayCoinRewardFlyAsync(coinAmount, endRoom.CoinFlyWorldPosition, ct);
                }

                EventBus<EndRoomRescuedEvent>.Raise(new EndRoomRescuedEvent
                {
                    NodeId = _targetNode.NodeId
                });
            }
            catch (OperationCanceledException) { }
        }

        private static List<RewardRoomRewardEntry> BuildVisibleRewards(IReadOnlyList<RewardRoomRewardEntry> rewards)
        {
            var result = new List<RewardRoomRewardEntry>();
            var mergedCoinValue = 0;

            foreach (var reward in rewards)
            {
                if (reward == null) continue;

                if (reward.rewardType == RewardRoomRewardType.Coin)
                {
                    mergedCoinValue += Mathf.Max(0, reward.value);
                    continue;
                }

                result.Add(reward);
            }

            if (mergedCoinValue > 0)
            {
                result.Add(new RewardRoomRewardEntry
                {
                    rewardType = RewardRoomRewardType.Coin,
                    value = mergedCoinValue
                });
            }

            return result;
        }

        private static ChestOpenDirection GetOppositeOpenDirection(
            Vector3 chestPosition, Vector3 playerPosition, bool isModelMirrored)
        {
            var delta = playerPosition - chestPosition;

            if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
            {
                var direction = delta.x >= 0f ? ChestOpenDirection.Left : ChestOpenDirection.Right;
                return isModelMirrored ? Flip(direction) : direction;
            }

            return delta.y >= 0f ? ChestOpenDirection.Down : ChestOpenDirection.Up;
        }

        private static ChestOpenDirection Flip(ChestOpenDirection direction)
        {
            return direction == ChestOpenDirection.Left ? ChestOpenDirection.Right : ChestOpenDirection.Left;
        }
    }
}
