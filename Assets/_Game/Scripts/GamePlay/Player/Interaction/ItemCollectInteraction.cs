using Firebase.Analytics;
using HeroTower.Ads;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Gameplay;
using HeroTower.Map;
using HeroTower.Relic;
using HeroTower.Shared;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;

namespace HeroTower.Player
{
    internal sealed class ItemCollectInteraction
    {
        private readonly PlayerController _player;

        public ItemCollectInteraction(PlayerController player)
        {
            _player = player;
        }

        public void CollectItems(MapNode node)
        {
            var items = node.Entities.OfType<ItemEntity>().ToList();
            if (items.Count == 0)
            {
                _player.StateMachine.ChangeState(_player.StateMachine.IdleState);
                _player.RefreshReachableGroundRings();
                return;
            }

            CollectItemsAsync(items, _player.InteractionToken).Forget();
        }

        public bool TryCollectRewardedAdItem(MapNode node)
        {
            if (!TryGetRewardedAdItem(node, out var rewardedAdItem)) return false;

            _player.ResetInteractionCts();
            CollectRewardedAdItemAsync(rewardedAdItem, _player.InteractionToken).Forget();
            return true;
        }

        private async UniTask CollectItemsAsync(List<ItemEntity> items, CancellationToken ct)
        {
            bool weaponEquipped = false;
            int virtualPower = _player.CurrentPower;
            int finalPower = _player.CurrentPower;
            bool hasLethal = false;
            int lethalRevivePower = 0;
            bool hasSpecialEffect = false;
            InteractionResultType vfxType = InteractionResultType.BuffCollected;
            ItemDataSO vfxItemData = null;
            ItemDataSO receivedWeapon = null;
            bool hasPowerEffect = false;
            var appliedItems = new List<ItemAppliedEvent>();

            _player.SpineAnimator.PlayIdle();

            try
            {
                foreach (var item in items)
                {
                    if (item == null || !item.IsActive) continue;

                    var itemData = item.GetData<ItemDataSO>();
                    var result = InteractionResolver.ResolveItem(item, virtualPower, PlayerInteractionCommon.Relics);

                    if (itemData.itemType == ItemType.Buff || itemData.itemType == ItemType.Multiplier)
                    {
                        LogItemCollect(itemData);
                    }

                    if (result.IsLethal)
                    {
                        await PlayLethalItemInteractionAsync(item, ct);
                        item.Collect();

                        hasLethal = true;
                        lethalRevivePower = result.RevivePower;
                        break;
                    }

                    if (item is TrapEntity trap)
                    {
                        AudioManager.Instance?.PlayPlayerHurt();
                        await UniTask.WhenAll(trap.PlayInteractVisualAsync(ct), _player.PlayHurtAsync(ct));
                    }
                    else if (item.ItemType == ItemType.DeBuff)
                        await item.PlayInteractVisualAsync(ct);

                    item.Collect();

                    int powerBeforeItem = virtualPower;
                    if (result.PowerMultiplier > 0f)
                        virtualPower = RelicMath.RoundHalfUp(virtualPower * result.PowerMultiplier);
                    else if (result.PowerDelta != 0)
                        virtualPower += result.PowerDelta;

                    finalPower = virtualPower;

                    // Skin/Armor là Buff value 0 → không phải node Power (Lucky Step D17). Weapon luôn tính.
                    if (item.ItemType != ItemType.Key && itemData != null && (itemData.value != 0 || itemData.IsWeapon))
                    {
                        hasPowerEffect = true;
                        appliedItems.Add(new ItemAppliedEvent
                        {
                            ItemData = itemData,
                            AppliedDelta = virtualPower - powerBeforeItem,
                            IsNegative = item.ItemType == ItemType.DeBuff
                        });
                    }

                    if (vfxItemData == null)
                    {
                        vfxType = result.ResultType;
                        vfxItemData = itemData;
                    }

                    hasSpecialEffect |= (itemData != null && itemData.IsEquipment)
                                        || result.ResultType == InteractionResultType.KeyCollected;

                    if (itemData == null) continue;

                    if (itemData.IsWeapon)
                    {
                        if (weaponEquipped) continue;
                        weaponEquipped = true;
                        PlayerInteractionCommon.PlayClaimItemSfx();
                        _player.SetWeapon(itemData.weaponData);
                        // Raise sau vòng lặp: mọi item của node đã preview xong mới commit (Weapon Upgrade/Lucky Step).
                        receivedWeapon = itemData;
                    }
                    else if (itemData.IsSkin)
                    {
                        PlayerInteractionCommon.PlayClaimItemSfx();
                        _player.SetSkin(itemData.skinData);
                    }
                }

                if (hasLethal)
                {
                    _player.SetProjectedPower(0);
                    _player.StateMachine.DeadState.SetDeathContext(lethalRevivePower, _player.CurrentNode);
                    _player.SetPower(0, false, false);
                    EventBus<LevelFailedEvent>.Raise(new LevelFailedEvent());
                    _player.StateMachine.ChangeState(_player.StateMachine.DeadState);
                    return;
                }

                _player.SetProjectedPower(finalPower);

                if (vfxItemData != null)
                    _player.PlayCollectVFX(vfxType, vfxItemData);

                var shouldApplyPowerBeforeRewardAnim = finalPower != _player.CurrentPower
                                                       && vfxType != InteractionResultType.DeBuffCollected;

                if (shouldApplyPowerBeforeRewardAnim)
                    _player.SetPower(finalPower, false, false);

                if (hasSpecialEffect && _player.SpineAnimator != null)
                    await _player.SpineAnimator.PlayDanceRewardAsync(ct);
                else
                    await UniTask.Delay(TimeSpan.FromSeconds(0.2f), cancellationToken: ct);

                if (!shouldApplyPowerBeforeRewardAnim && finalPower != _player.CurrentPower)
                    _player.SetPower(finalPower, false, false);

                PlayerInteractionCommon.RaiseItemNodeCommitEvents(_player, appliedItems, receivedWeapon, hasPowerEffect);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (!_player.StateMachine.IsState<PlayerDeadState>())
                {
                    _player.StateMachine.ChangeState(_player.StateMachine.IdleState);
                    _player.RefreshReachableGroundRings();
                }
            }
        }

        private async UniTask PlayLethalItemInteractionAsync(ItemEntity item, CancellationToken ct)
        {
            var visualTask = item != null
                ? item.PlayInteractVisualAsync(ct)
                : UniTask.CompletedTask;
            var feedbackTask = _player.PlayHitFeedbackAsync(ct);
            var dieTask = _player.PlayDieAsync(ct);

            await UniTask.WhenAll(visualTask, feedbackTask, dieTask);
        }

        private static bool TryGetRewardedAdItem(MapNode node, out ItemEntity rewardedAdItem)
        {
            rewardedAdItem = node?.Entities
                .OfType<ItemEntity>()
                .FirstOrDefault(item => item != null && item.IsActive && item.RequireRewardedAd);

            return rewardedAdItem != null;
        }

        private async UniTaskVoid CollectRewardedAdItemAsync(ItemEntity item, CancellationToken ct)
        {
            _player.SetInputEnabled(false);

            try
            {
                bool success = await RewardedAdsAwaiter.ShowAsync("REWARD_ITEM_" + item.EntityId, ct);

                if (!success)
                {
                    _player.SetProjectedPower(_player.CurrentPower);
                    RemoveSkippedRewardedAdItem(item);
                    _player.SpineAnimator.PlayIdle();

                    GameLogger.Log("[RewardedAd] Item reward skipped. Reward was not granted.");
                    return;
                }

                if (item == null || !item.IsActive)
                {
                    _player.SetProjectedPower(_player.CurrentPower);
                    return;
                }

                await CollectItemsAsync(new List<ItemEntity> { item }, ct);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                PlayerInteractionCommon.ReturnToIdleIfAlive(_player);
            }
        }

        private static void RemoveSkippedRewardedAdItem(ItemEntity item)
        {
            if (item == null || !item.IsActive) return;

            item.OnRemoved();
            item.RequestDespawn();
        }

        private void LogItemCollect(ItemDataSO itemData)
        {
            string[] parts = itemData.displayName.Split(' ');
            string itemName = itemData.displayName.ToLower().Replace(" ", "_");
            string itemType = parts[0].ToLower();
            int itemTier = parts[1]
                switch
            {
                "I" => 1,
                "II" => 2,
                "III" => 3,
                "IV" => 4,
                "V" => 5,
                _ => 0
            };

            FirebaseAnalytics.LogEvent("item_collect",
                new Parameter("item_name", itemName),
                new Parameter("item_type", itemType),
                new Parameter("item_tier", itemTier));
        }
    }
}
