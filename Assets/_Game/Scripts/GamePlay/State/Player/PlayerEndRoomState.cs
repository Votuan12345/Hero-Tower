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

                PlayGoalCameraZoom(endRoom != null ? endRoom.transform.position : player.transform.position, ct);

                if (endRoom != null)
                {
                    EventBus<CameraShakeRequestedEvent>.Raise(new CameraShakeRequestedEvent { Type = CameraShakeType.LightHit });

                    var openDirection = ChestOpenDirectionResolver.GetOpposite(
                        endRoom.transform.position, player.transform.position, endRoom.IsFaceRight);

                    var visibleRewards = BuildVisibleRewards(endRoom.Rewards, endRoom.SkipKeyRewardView, out var keyAmount);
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
                                keyAmount += Mathf.Max(0, reward.value);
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

                    if (keyAmount > 0) 
                        await GameManager.Instance.GrantKeyRewardAsync(keyAmount, endRoom.CoinFlyWorldPosition, ct);

                    if (coinAmount > 0)
                        await GameManager.Instance.GrantCoinRewardAsync(coinAmount, endRoom.CoinFlyWorldPosition, ct);

                    // Multi-Phase: phase chưa phải cuối → rương mờ dần rồi biến mất trước khi lia camera tới cửa thoát.
                    var phaseRun = GameManager.Instance.PhaseRun;
                    if (phaseRun != null && phaseRun.IsMultiPhase && !phaseRun.IsLastPhase)
                        await endRoom.FadeOutAndRemoveAsync(ct);
                }

                EventBus<EndRoomRescuedEvent>.Raise(new EndRoomRescuedEvent
                {
                    NodeId = _targetNode.NodeId
                });
            }
            catch (OperationCanceledException) { }
        }

        private static List<RewardRoomRewardEntry> BuildVisibleRewards(
            IReadOnlyList<RewardRoomRewardEntry> rewards, bool skipKeyView, out int precomputedKeyAmount)
        {
            var result = new List<RewardRoomRewardEntry>();
            var mergedCoinValue = 0;
            precomputedKeyAmount = 0;

            foreach (var reward in rewards)
            {
                if (reward == null) continue;

                if (reward.rewardType == RewardRoomRewardType.Coin)
                {
                    mergedCoinValue += Mathf.Max(0, reward.value);
                    continue;
                }

                if (reward.rewardType == RewardRoomRewardType.Key && skipKeyView)
                {
                    precomputedKeyAmount += Mathf.Max(0, reward.value);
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
    }
}
