using Cysharp.Threading.Tasks;
using Firebase.Analytics;
using HeroTower.Ads;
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
using HeroTower.UI;

namespace HeroTower.Player
{
    public class PlayerInteractionHandler
    {
        private readonly PlayerController _player;
        private CancellationTokenSource _leverSkipCts;

        public PlayerInteractionHandler(PlayerController player)
        {
            _player = player;
        }

        public void ResolveDestinationInteraction(bool userInitiated)
        {
            var node = _player.CurrentNode;
            var result = InteractionResolver.Resolve(node, _player.CurrentPower, RelicManager.Instance);

            // Forbidden Power (D16): chỉ node user bấm tới và có tương tác.
            if (userInitiated && result.ResultType != InteractionResultType.Empty && node != null)
                EventBus<NodeInteractedEvent>.Raise(new NodeInteractedEvent { NodeId = node.NodeId });

            _player.FaceTarget(node.transform.position);

            if (result.CoinDelta > 0)
                CollectAllCoins(node);

            if (result.IsLethal && !IsItemResult(result.ResultType))
            {
                _player.StateMachine.DeadState.SetDeathContext(result.RevivePower, node);
                _player.SetPower(0, false, false);
                EventBus<LevelFailedEvent>.Raise(new LevelFailedEvent());
                _player.StateMachine.ChangeState(_player.StateMachine.DeadState);
                return;
            }

            if (IsItemResult(result.ResultType) && TryGetRewardedAdItem(node, out var rewardedAdItem))
            {
                _player.ResetInteractionCts();
                CollectRewardedAdItemAsync(rewardedAdItem, _player.InteractionToken).Forget();
                return;
            }

            switch (result.ResultType)
            {
                case InteractionResultType.Empty:
                    _player.SpineAnimator?.PlayIdle();
                    _player.StateMachine.ChangeState(_player.StateMachine.IdleState);
                    _player.RefreshReachableGroundRings();
                    _player.SetInputEnabled(true);
                    break;

                case InteractionResultType.CombatWin:
                    _player.SetProjectedPower(_player.CurrentPower + result.PowerDelta);
                    _player.ResetInteractionCts();
                    _player.StateMachine.AttackState.Setup(result, node);
                    _player.StateMachine.ChangeState(_player.StateMachine.AttackState);
                    break;

                case InteractionResultType.CombatLose:
                    _player.SetProjectedPower(0);
                    _player.ResetInteractionCts();
                    _player.StateMachine.AttackState.Setup(result, node);
                    _player.StateMachine.ChangeState(_player.StateMachine.AttackState);
                    break;

                case InteractionResultType.BuffCollected:
                case InteractionResultType.DeBuffCollected:
                case InteractionResultType.MultiplierCollected:
                case InteractionResultType.KeyCollected:
                    CollectItems(node);
                    break;

                case InteractionResultType.RewardRoomCollected:
                    CollectRewardRoom(node);
                    break;

                case InteractionResultType.PrincessRescued:
                    _player.ResetInteractionCts();
                    _player.StateMachine.SaveTheGirlState.Setup(node);
                    _player.StateMachine.ChangeState(_player.StateMachine.SaveTheGirlState);
                    break;

                case InteractionResultType.EndRoomReached:
                    _player.ResetInteractionCts();
                    _player.StateMachine.EndRoomState.Setup(node);
                    _player.StateMachine.ChangeState(_player.StateMachine.EndRoomState);
                    break;

                case InteractionResultType.TeleportGateReached:
                    _player.ResetInteractionCts();
                    HandleTeleportGate(node);
                    break;

                case InteractionResultType.LeverActivated:
                    CollectLever(node);
                    break;

                case InteractionResultType.PhaseExitReached:
                    EnterPhaseExit();
                    break;
            }
        }

        private void EnterPhaseExit()
        {
            _player.SpineAnimator?.PlayIdle();
            if (GameManager.Instance != null && GameManager.Instance.TryEnterNextPhase())
                return;

            // Data sai / đang transition: không để player kẹt với input tắt (spec Multi-Phase §8.3).
            GameLogger.LogWarning("[PlayerInteractionHandler] Phase exit reached but transition refused.");
            _player.StateMachine.ChangeState(_player.StateMachine.IdleState);
            _player.SetInputEnabled(true);
            _player.RefreshReachableGroundRings();
        }

        public bool PredictsCombatWin(MapNode node, int startPower)
        {
            if (node == null || !node.IsInteractable || !node.HasCombatEntity())
                return false;

            var result = InteractionResolver.Resolve(node, startPower, RelicManager.Instance);
            return result.ResultType == InteractionResultType.CombatWin && !result.IsLethal;
        }

        // Thắng → đứng xa bắn cung. Thua mà node toàn quái Range → vẫn đứng xa để bị bắn từ xa.
        public bool PredictsBowRangedCombat(MapNode node, int startPower)
        {
            if (PredictsCombatWin(node, startPower)) return true;
            if (node == null || !node.IsInteractable || !node.HasCombatEntity()) return false;

            var hasEnemy = false;
            foreach (var entity in node.Entities)
            {
                if (entity is not EnemyEntity) continue;
                if (entity is not RangeEnemyEntity) return false;
                hasEnemy = true;
            }

            return hasEnemy;
        }

        public int CalculateProjectedPower(MapNode node, int startPower)
        {
            if (node == null || !node.IsInteractable)
                return startPower;

            var result = InteractionResolver.Resolve(node, startPower, RelicManager.Instance);
            if (result.IsLethal || result.ResultType == InteractionResultType.CombatLose)
                return 0;

            if (result.ResultType == InteractionResultType.CombatWin)
                return startPower + result.PowerDelta;

            if (result.ResultType == InteractionResultType.RewardRoomCollected)
                return startPower;

            if (result.ResultType == InteractionResultType.TeleportGateReached
                || result.ResultType == InteractionResultType.PhaseExitReached)
                return startPower;

            var power = startPower;
            foreach (var item in node.Entities.OfType<ItemEntity>().ToList())
            {
                if (item == null || !item.IsActive) continue;
                if (item.RequireRewardedAd) continue;

                var itemResult = InteractionResolver.ResolveItem(item, power, RelicManager.Instance);
                if (itemResult.IsLethal)
                    return 0;

                if (itemResult.PowerMultiplier > 0f)
                    power = RelicMath.RoundHalfUp(power * itemResult.PowerMultiplier);
                else if (itemResult.PowerDelta != 0)
                    power += itemResult.PowerDelta;
            }

            return power;
        }

        private static void CollectAllCoins(MapNode node)
        {
            var coins = node.Entities.OfType<CoinEntity>().ToList();
            foreach (var coin in coins)
                coin.Collect();
        }

        private void CollectItems(MapNode node)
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

        private void CollectRewardRoom(MapNode node)
        {
            var rewardRoom = node.Entities.OfType<RewardRoomEntity>().FirstOrDefault();
            if (rewardRoom == null || !rewardRoom.IsActive)
            {
                _player.StateMachine.ChangeState(_player.StateMachine.IdleState);
                _player.RefreshReachableGroundRings();
                return;
            }

            _player.ResetInteractionCts();
            if (rewardRoom.IsEnemyAmbush)
                CollectRewardRoomAmbushAsync(rewardRoom, _player.InteractionToken).Forget();
            else
                CollectRewardRoomAsync(rewardRoom, _player.InteractionToken).Forget();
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
                    var result = InteractionResolver.ResolveItem(item, virtualPower, RelicManager.Instance);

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
                        PlayClaimItemSfx();
                        _player.SetWeapon(itemData.weaponData);
                        // Raise sau vòng lặp: mọi item của node đã preview xong mới commit (Weapon Upgrade/Lucky Step).
                        receivedWeapon = itemData;
                    }
                    else if (itemData.IsSkin)
                    {
                        PlayClaimItemSfx();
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

                RaiseItemNodeCommitEvents(appliedItems, receivedWeapon, hasPowerEffect);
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

        private void RaiseItemNodeCommitEvents(List<ItemAppliedEvent> appliedItems, ItemDataSO receivedWeapon, bool hasPowerEffect)
        {
            foreach (var applied in appliedItems)
                EventBus<ItemAppliedEvent>.Raise(applied);

            if (receivedWeapon != null)
            {
                EventBus<WeaponReceivedEvent>.Raise(new WeaponReceivedEvent
                {
                    WeaponItem = receivedWeapon,
                    Source = WeaponSource.Map
                });
            }

            if (hasPowerEffect)
                RaiseNodePowerEffect();
        }

        private void RaiseNodePowerEffect() =>
            EventBus<NodePowerEffectEvent>.Raise(new NodePowerEffectEvent { NodeId = _player.CurrentNode?.NodeId });

        private void CollectLever(MapNode node)
        {
            var lever = node.Entities.OfType<LeverEntity>().FirstOrDefault(l => l != null && l.IsActive && !l.IsActivated);
            if (lever == null)
            {
                _player.StateMachine.ChangeState(_player.StateMachine.IdleState);
                _player.RefreshReachableGroundRings();
                return;
            }

            _player.ResetInteractionCts();
            ActivateLeverAsync(lever, _player.InteractionToken).Forget();
        }

        public void SkipLeverCameraFocus() => _leverSkipCts?.Cancel();

        private async UniTaskVoid ActivateLeverAsync(LeverEntity lever, CancellationToken ct)
        {
            _player.SetInputEnabled(false);
            _player.SpineAnimator?.PlayIdle();

            var target = ResolveSingleLeverCameraTarget(lever.TriggerId);

            try
            {
                await RunCameraFocusAsync(
                    target.HasTarget,
                    target.WorldPosition,
                    token => RunLeverActivationSequenceAsync(lever, target, token),
                    ct);
            }
            finally
            {
                if (!_player.StateMachine.IsState<PlayerDeadState>())
                {
                    _player.SetInputEnabled(true);
                    _player.StateMachine.ChangeState(_player.StateMachine.IdleState);
                    _player.RefreshReachableGroundRings();
                }
            }
        }

        // Multi-Phase: mở cửa thoát phase + camera lia tới cửa giống lever (có nút Skip).
        // Không đổi state player — caller (GameManager) gọi ResumeAfterPhaseGoal sau đó.
        public async UniTask RevealPhaseExitAsync(DoorEntity door, CancellationToken ct)
        {
            if (door == null) return;

            door.Open();
            await RunCameraFocusAsync(
                true,
                door.transform.position,
                token => door.WaitForOpenAsync().AttachExternalCancellation(token),
                ct);
        }

        // Pan camera tới target song song với sequence; nút Skip huỷ phần chờ và trả camera ngay.
        // Dùng chung cho lever và cửa thoát phase. Cancellation (Skip / Home / Restart) được nuốt tại đây.
        private async UniTask RunCameraFocusAsync(
            bool hasTarget,
            Vector3 worldTarget,
            Func<CancellationToken, UniTask> sequence,
            CancellationToken ct)
        {
            var cameraController = _player.CameraController;
            var cameraFocused = false;

            _leverSkipCts?.Cancel();
            _leverSkipCts?.Dispose();
            _leverSkipCts = CancellationTokenSource.CreateLinkedTokenSource(ct); // linked -> ct thật (Home/Restart) huỷ vẫn kéo theo huỷ skip token
            var skipToken = _leverSkipCts.Token;

            try
            {
                if (hasTarget && cameraController != null)
                {
                    cameraController.SetInputEnabled(false);
                    cameraController.FocusWorldPositionAsync(worldTarget, ct).Forget(); // pan song song với sequence
                    cameraFocused = true;
                    EventBus<LeverCameraFocusChangedEvent>.Raise(new LeverCameraFocusChangedEvent { Active = true });
                }

                await sequence(ct).AttachExternalCancellation(skipToken);

                if (cameraFocused)
                    await cameraController.ReturnToFollowAsync(skipToken);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                EventBus<LeverCameraFocusChangedEvent>.Raise(new LeverCameraFocusChangedEvent { Active = false });

                _leverSkipCts?.Dispose();
                _leverSkipCts = null;

                if (cameraFocused && cameraController != null)
                {
                    cameraController.SnapToFollowTarget();
                    cameraController.SetInputEnabled(true);
                }
            }
        }

        private static async UniTask RunLeverActivationSequenceAsync(LeverEntity lever, LeverCameraTarget target, CancellationToken ct)
        {
            await lever.ActivateAsync(ct);

            if (target.Door != null)
                await target.Door.WaitForOpenAsync().AttachExternalCancellation(ct);
            else if (target.Fog != null)
                await target.Fog.WaitForClearAsync().AttachExternalCancellation(ct);
        }

        private static LeverCameraTarget ResolveSingleLeverCameraTarget(int triggerId)
        {
            var mapController = MapController.Current;
            if (mapController == null) return LeverCameraTarget.None;

            DoorEntity matchedDoor = null;
            FogArea matchedFog = null;
            var matchCount = 0;

            foreach (var node in mapController.GetAllNodes())
            {
                foreach (var entity in node.Entities)
                {
                    if (entity is DoorEntity door && door.WouldOpenOnTrigger(triggerId))
                    {
                        matchedDoor = door;
                        matchCount++;
                    }
                }
            }

            foreach (var fog in mapController.GetAllFogAreas())
            {
                if (fog != null && fog.WouldClearOnTrigger(triggerId))
                {
                    matchedFog = fog;
                    matchCount++;
                }
            }

            if (matchCount != 1)
                return LeverCameraTarget.None; // 0 hoặc >1 -> giữ nguyên behavior cũ, không pan

            return matchedDoor != null
                ? LeverCameraTarget.ForDoor(matchedDoor)
                : LeverCameraTarget.ForFog(matchedFog);
        }

        public bool TryBuildBowTrapApproach(
            List<MapNode> path,
            out List<MapNode> approachPath,
            out TrapEntity trap,
            out MapNode trapNode)
        {
            approachPath = null;
            trap = null;
            trapNode = null;

            if (path == null || path.Count < 2) return false;
            if (_player.CurrentWeapon != WeaponType.Bow) return false;

            trapNode = path[^1];
            trap = trapNode?.Entities.OfType<TrapEntity>().FirstOrDefault(t => t != null && t.IsActive);
            if (trap == null) return false;

            approachPath = path.GetRange(0, path.Count - 1);
            return true;
        }

        public void FireBowAtTrap(TrapEntity trap, MapNode trapNode)
        {
            _player.ResetInteractionCts();
            FireBowAtTrapAsync(trap, trapNode, _player.InteractionToken).Forget();
        }

        private async UniTaskVoid FireBowAtTrapAsync(TrapEntity trap, MapNode trapNode, CancellationToken ct)
        {
            _player.SetInputEnabled(false);
            _player.ClearProjectedPower();
            _player.FaceTarget(trap.transform.position);
            _player.SpineAnimator.PlayIdle();

            try
            {
                var trapPosition = trap.transform.position;

                var arrowHit = new UniTaskCompletionSource();
                UniTask OnArrowHit(AttackHitEvent _, CancellationToken __)
                {
                    arrowHit.TrySetResult();
                    return UniTask.CompletedTask;
                }

                var attack = _player.PlayAttackAsync(ct, new[] { trapPosition }, trapPosition, ProjectileTrajectoryType.Straight,
                    onHit: OnArrowHit, forcedVariant: AttackVariant.B).Preserve();

                // Bẫy nổ ngay lúc mũi tên trúng, phần còn lại của anim bắn chạy song song.
                await UniTask.WhenAny(arrowHit.Task, attack);

                // Boom Master: bẫy bom bị bắn vẫn đảo dấu → player nhận phần cộng như khi đi vào bẫy.
                var bombResult = trap.IsBomb
                    ? InteractionResolver.ResolveItem(trap, _player.CurrentPower, RelicManager.Instance)
                    : InteractionResult.Empty;
                var trapData = trap.GetData<ItemDataSO>();

                await trap.PlayInteractVisualAsync(ct);
                trap.Collect();
                await attack;

                trapNode.MarkVisited();
                await _player.MoveToNodeCenterAsync(trapNode, ct);

                if (bombResult.PowerDelta > 0)
                {
                    var powerBefore = _player.CurrentPower;
                    _player.PlayCollectVFX(bombResult.ResultType, trapData);
                    _player.SetPower(powerBefore + bombResult.PowerDelta, false, false);

                    RaiseItemNodeCommitEvents(new List<ItemAppliedEvent>
                    {
                        new ItemAppliedEvent
                        {
                            ItemData = trapData,
                            AppliedDelta = bombResult.PowerDelta,
                            IsNegative = true
                        }
                    }, null, hasPowerEffect: true);
                }

                // Bắn bẫy rồi mới vào node (không qua luồng arrival thường) → Range Enemy trong tầm dậy và bắn player.
                var rangeAttackers = RangeEnemyEntity.ResolveAttackersOnArrival(trapNode);
                if (rangeAttackers != null && rangeAttackers.Count > 0)
                    _player.SetPendingRangeAttackers(rangeAttackers);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (!_player.StateMachine.IsState<PlayerDeadState>())
                {
                    _player.SpineAnimator.PlayIdle();
                    _player.SetInputEnabled(true);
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

        private async UniTaskVoid CollectRewardRoomAsync(RewardRoomEntity rewardRoom, CancellationToken ct)
        {
            _player.SetInputEnabled(false);
            _player.SpineAnimator?.PlayIdle();

            try
            {
                var visibleRewards = BuildVisibleRewardRoomRewards(rewardRoom, out var pendingKeyAmount);
                var visibleRewardEntries = visibleRewards.Select(reward => reward.Reward).ToList();
                var rewardApplyIndex = 0;
                var rewardRoomPower = _player.CurrentPower;
                bool hasSpecialReward = pendingKeyAmount > 0;
                ItemDataSO firstItemReward = null;
                var pendingCoinAmount = 0;
                var hadPowerEffect = false;

                void ApplyRevealedReward(VisibleRewardRoomReward visibleReward)
                {
                    var reward = visibleReward.Reward;
                    if (reward == null)
                        return;

                    if (reward.rewardType == RewardRoomRewardType.Coin)
                    {
                        pendingCoinAmount = Mathf.Max(0, reward.value);
                        return;
                    }

                    if (reward.rewardType == RewardRoomRewardType.Key) 
                    {
                        if (GameManager.Instance?.TryClaimRewardRoomKey(_player.CurrentNode?.NodeId, visibleReward.RewardIndex) != true)
                            return;

                        pendingKeyAmount += Mathf.Max(0, reward.value);
                        hasSpecialReward = true;
                        return;
                    }

                    // Tính Power (preview relic) trước khi trao Weapon — commit Weapon không được đi trước preview.
                    var nextPower = Mathf.Max(1, ApplyRewardRoomPower(reward, rewardRoomPower));
                    hadPowerEffect |= reward.IsPowerReward;

                    ApplyRewardRoomEntry(reward, visibleReward.RewardIndex, ref hasSpecialReward, ref firstItemReward);

                    if (nextPower == rewardRoomPower)
                        return;

                    rewardRoomPower = nextPower;
                    _player.SetPower(rewardRoomPower, false, false);
                }

                var openDirection = ChestOpenDirectionResolver.GetOpposite(
                    rewardRoom.transform.position, _player.transform.position, rewardRoom.IsFaceRight);

                await rewardRoom.PlayOpenAsync(
                    openDirection,
                    visibleRewardEntries,
                    ct,
                    _ => PlayGetPointSfx(),
                    _ =>
                    {
                        if (rewardApplyIndex >= visibleRewards.Count)
                            return;

                        ApplyRevealedReward(visibleRewards[rewardApplyIndex++]);
                    });

                while (rewardApplyIndex < visibleRewards.Count)
                    ApplyRevealedReward(visibleRewards[rewardApplyIndex++]);

                rewardRoom.Collect();
                _player.SetProjectedPower(rewardRoomPower);

                if (hadPowerEffect)
                    RaiseNodePowerEffect();

                if (hasSpecialReward)
                    _player.PlayCollectVFX(InteractionResultType.BuffCollected, firstItemReward, playSfx: false);

                UniTask CoinFlyIfAnyAsync() => pendingCoinAmount > 0
                    ? GameManager.Instance.GrantCoinRewardAsync(pendingCoinAmount, rewardRoom.CoinFlyWorldPosition,
                        ct)
                    : UniTask.CompletedTask;

                UniTask KeyFlyIfAnyAsync() => pendingKeyAmount > 0
                    ? GameManager.Instance.GrantKeyRewardAsync(pendingKeyAmount, rewardRoom.CoinFlyWorldPosition, ct)
                    : UniTask.CompletedTask;

                async UniTask KeyThenCoinFlyAsync()
                {
                    await KeyFlyIfAnyAsync();
                    await CoinFlyIfAnyAsync();
                }

                if (hasSpecialReward && _player.SpineAnimator != null)
                {
                    PlayClaimItemSfx();
                    await UniTask.WhenAll(_player.SpineAnimator.PlayDanceRewardAsync(ct), KeyThenCoinFlyAsync());
                }
                else
                {
                    await UniTask.WhenAll(
                        UniTask.Delay(TimeSpan.FromSeconds(0.2f), cancellationToken: ct),
                        KeyThenCoinFlyAsync());
                }
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (!_player.StateMachine.IsState<PlayerDeadState>())
                {
                    _player.SetInputEnabled(true);
                    _player.StateMachine.ChangeState(_player.StateMachine.IdleState);
                    _player.RefreshReachableGroundRings();
                }
            }
        }

        private async UniTaskVoid CollectRewardRoomAmbushAsync(RewardRoomEntity rewardRoom, CancellationToken ct)
        {
            _player.SetInputEnabled(false);
            _player.SpineAnimator?.PlayIdle();

            try
            {
                if (rewardRoom == null || !rewardRoom.IsActive)
                    return;

                var node = rewardRoom.OccupiedNode ?? _player.CurrentNode;
                var enemyData = rewardRoom.AmbushEnemyData;
                var powerOverride = rewardRoom.AmbushPowerOverride;
                var delayVFX = rewardRoom.AmbushDelayVFX;
                var delayCombat = rewardRoom.DelayCombat;

                if (node == null || enemyData == null)
                {
                    GameLogger.LogError("[RewardRoom] Ambush reward room is missing node or enemy data.");
                    rewardRoom.Collect();
                    return;
                }

                var spawnPosition = (Vector3)rewardRoom.AmbushSpawnOffset + node.transform.position;
                var openDirection = ChestOpenDirectionResolver.GetOpposite(
                    rewardRoom.transform.position, _player.transform.position, rewardRoom.IsFaceRight);

                if (!rewardRoom.AmbushChestOpened)
                {
                    if (rewardRoom.ShouldPlayOrbToSpawn(spawnPosition))
                    {
                        await rewardRoom.PlayOpenAsync(openDirection, System.Array.Empty<RewardRoomRewardEntry>(), ct);
                        await rewardRoom.PlayOrbToSpawnAsync(spawnPosition, ct);
                        rewardRoom.ShowAmbushVfx(spawnPosition);
                    }
                    else
                    {
                        await UniTask.WhenAll(rewardRoom.PlayOpenAsync(openDirection, Array.Empty<RewardRoomRewardEntry>(), ct),
                            rewardRoom.PlayAmbushOpenVFXAsync(spawnPosition, ct));
                    }

                    rewardRoom.MarkAmbushChestOpened();
                }
                else
                {
                    rewardRoom.ShowAmbushVfx(node.transform.position);
                }

                if (delayVFX > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(delayVFX), cancellationToken: ct);

                rewardRoom.HideModel();

                bool targetFaceRight = _player.transform.position.x >= spawnPosition.x;

                var enemy = GameManager.Instance?.SpawnRewardRoomAmbushEnemy(
                    enemyData,
                    node,
                    spawnPosition,
                    targetFaceRight,
                    powerOverride);

                if (enemy == null)
                {
                    GameLogger.LogError($"[RewardRoom] Failed to spawn ambush enemy '{enemyData.name}'.");
                    return;
                }

                enemy.SetPowerDisplayAsPenalty(true);
                _player.RefreshSortingForCurrentNode();
                _player.ClearProjectedPower();

                await UniTask.Delay(TimeSpan.FromSeconds(delayCombat), cancellationToken: ct);

                rewardRoom.HideAmbushVfx();
                await PlayRewardRoomAmbushEnemyInteractionAsync(rewardRoom, enemy, node, spawnPosition, ct);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (!_player.StateMachine.IsState<PlayerDeadState>())
                {
                    _player.SetInputEnabled(true);
                    _player.StateMachine.ChangeState(_player.StateMachine.IdleState);
                    _player.RefreshReachableGroundRings();
                }
            }
        }

        private async UniTask PlayRewardRoomAmbushEnemyInteractionAsync(
            RewardRoomEntity rewardRoom,
            EnemyEntity enemy,
            MapNode node,
            Vector3 enemySpawnPosition,
            CancellationToken ct)
        {
            if (enemy == null)
                return;

            enemy.FaceTarget(_player.transform.position);

            if (HasSwordEquipped())
            {
                await PlayRewardRoomAmbushCounterAsync(rewardRoom, enemy, enemySpawnPosition, ct);
                _player.RefreshSortingForCurrentNode();
                return;
            }

            var startPower = _player.CurrentPower;
            var damage = Mathf.Max(0, enemy.Power);
            var playerDied = false;

            async UniTask PlayHitsAsync()
            {
                playerDied = await PlayRewardRoomAmbushEnemyHitsAsync(enemy, startPower, damage, ct);
            }

            await UniTask.WhenAll(enemy.PlayAttackAsync(ct), PlayHitsAsync());

            await UniTask.Delay(TimeSpan.FromSeconds(0.1f), cancellationToken: ct);

            if (rewardRoom != null)
            {
                rewardRoom.PlayAmbushCloseVFXAsync(enemySpawnPosition, CancellationToken.None).Forget();
            }

            await UniTask.Delay(TimeSpan.FromSeconds(rewardRoom.AmbushDelayVFX), cancellationToken: ct);

            if (!playerDied)
            {
                rewardRoom.MarkAmbushResolved();
                rewardRoom.Collect();
            }

            ResolveAmbushEnemy(enemy, !playerDied, killedByPlayer: false);
            _player.RefreshSortingForCurrentNode();

            if (!playerDied)
                return;

            _player.StateMachine.DeadState.SetDeathContext(damage + 1, node);
            EventBus<LevelFailedEvent>.Raise(new LevelFailedEvent());
            _player.StateMachine.ChangeState(_player.StateMachine.DeadState);
        }

        private bool HasSwordEquipped() =>
            _player.CurrentWeapon is WeaponType.Sword or WeaponType.Sword_God;

        private async UniTask PlayRewardRoomAmbushCounterAsync(
            RewardRoomEntity rewardRoom,
            EnemyEntity enemy,
            Vector3 enemySpawnPosition,
            CancellationToken ct)
        {
            AttackVariant? forceAttackVariant = AttackVariant.C;

            var remainingHitEvents = _player.CountUpcomingAttackHitEvents(forceAttackVariant);
            var comboHitIndex = 0;
            var enemyDied = false;

            async UniTask OnHitAsync(AttackHitEvent hitEvent, CancellationToken hitCt)
            {
                bool canDamage = !enemyDied && enemy != null && enemy.IsActive;
                bool isDamagingHit = canDamage && (hitEvent == null || hitEvent.playTargetHurt);

                CombatFeelPreset preset = null;
                if (isDamagingHit)
                {
                    bool isKillingHit = remainingHitEvents - 1 <= 0;
                    var feelType = hitEvent?.feelType ?? CombatFeelSequenceType.Combo;
                    preset = _player.PlayerAttackFeelDatabase?.GetPreset(feelType, comboHitIndex, isKillingHit);
                    comboHitIndex++;

                    if (preset != null && preset.hitStopDuration > 0f)
                    {
                        await HitStopUtility.PlayAsync(
                            preset.hitStopDuration, hitCt,
                            _player.SpineAnimator.SetTimeScale,
                            scale => _player.SetWeaponVfxPaused(scale <= 0f),
                            enemy.SetAnimationTimeScale,
                            scale => enemy.SetActiveVfxPaused(scale <= 0f));
                    }

                    if (preset != null && preset.shakeType != CameraShakeType.None)
                        EventBus<CameraShakeRequestedEvent>.Raise(new CameraShakeRequestedEvent { Type = preset.shakeType });
                }

                if (hitEvent?.hitVfxPrefab != null && enemy != null)
                {
                    var vfxPos = enemy.transform.position + new Vector3(0, 3f, 0);
                    enemy.PlayWeaponHitVfx(hitEvent.hitVfxPrefab, vfxPos);
                }

                if (!isDamagingHit) return;

                EventBus<VibrationRequestedEvent>.Raise(new VibrationRequestedEvent
                {
                    Type = VibrationType.Light
                });

                var playerPos = _player.transform.position;
                if (remainingHitEvents - 1 > 0 ||
                    !enemy.TryPlayDeathLaunch(playerPos, AttackHitEvent.ResolveDeathLaunch(hitEvent, preset)))
                    enemy.PlayKnockback(playerPos, preset?.knockbackDistance ?? -1f, preset?.knockbackDuration ?? -1f);

                remainingHitEvents--;

                if (remainingHitEvents <= 0)
                {
                    enemyDied = true;
                    enemy.PlayHitFeedbackAsync(hitCt).Forget();
                    await enemy.PlayDieAsync(hitCt);
                }
                else
                {
                    enemy.PlayHurtAsync(hitCt).Forget();
                }
            }

            enemy.PlayAttackAsync(ct).Forget();

            await _player.PlayAttackAsync(ct, new[] { enemy.transform.position }, enemySpawnPosition, onHit: OnHitAsync, forcedVariant: forceAttackVariant);

            if (!enemyDied)
            {
                GameLogger.LogWarning(
                    "[RewardRoom] Sword counter has no killing hit event. Forcing enemy death after attack.");
                await enemy.PlayDieAsync(ct);
            }

            await UniTask.Delay(TimeSpan.FromSeconds(0.1f), cancellationToken: ct);

            if (rewardRoom != null)
                rewardRoom.PlayAmbushCloseVFXAsync(enemySpawnPosition, CancellationToken.None).Forget();

            await UniTask.Delay(TimeSpan.FromSeconds(rewardRoom.AmbushDelayVFX), cancellationToken: ct);

            rewardRoom.MarkAmbushResolved();
            rewardRoom.Collect();
            ResolveAmbushEnemy(enemy, true, killedByPlayer: true);
        }

        private async UniTask<bool> PlayRewardRoomAmbushEnemyHitsAsync(
            EnemyEntity enemy,
            int startPower,
            int damage,
            CancellationToken ct)
        {
            var hitEvents = BuildAmbushEnemyHitEvents(enemy);
            var finalPower = Mathf.Max(0, startPower - damage);
            var playerWillDie = finalPower <= 0;

            var elapsed = 0f;
            for (var i = 0; i < hitEvents.Count; i++)
            {
                var hitEvent = hitEvents[i];
                var delay = Mathf.Max(0f, hitEvent?.delay ?? AttackHitEvent.DefaultDelay);
                var wait = Mathf.Max(0f, delay - elapsed);
                if (wait > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(wait), cancellationToken: ct);

                elapsed = delay;

                var isFinalHit = i == hitEvents.Count - 1;
                var isKillingHit = isFinalHit && playerWillDie;

                if (!isKillingHit)
                    AudioManager.Instance?.PlayPlayerHurt();

                var feelType = hitEvent?.feelType ?? CombatFeelSequenceType.Combo;
                var preset = _player.EnemyAttackFeelDatabase?.GetPreset(feelType, i, isFinalHit);

                if (preset != null && preset.hitStopDuration > 0f)
                {
                    await HitStopUtility.PlayAsync(
                        preset.hitStopDuration, ct,
                        _player.SpineAnimator.SetTimeScale,
                        scale => _player.SetWeaponVfxPaused(scale <= 0f),
                        enemy.SetAnimationTimeScale,
                        scale => enemy.SetActiveVfxPaused(scale <= 0f));
                }

                if (preset != null && preset.shakeType != CameraShakeType.None)
                    EventBus<CameraShakeRequestedEvent>.Raise(new CameraShakeRequestedEvent { Type = preset.shakeType });

                _player.PlayKnockback(enemy.transform.position, preset?.knockbackDistance ?? -1f, preset?.knockbackDuration ?? -1f);

                if (!isFinalHit)
                {
                    _player.PlayHurtAsync(ct).Forget();
                    continue;
                }

                _player.SetPower(finalPower, false, false);

                if (finalPower <= 0)
                {
                    _player.PlayHitFeedbackAsync(ct).Forget();
                    await _player.PlayDieAsync(ct);
                    return true;
                }

                await _player.PlayHurtAsync(ct);
            }

            return false;
        }

        private static List<AttackHitEvent> BuildAmbushEnemyHitEvents(EnemyEntity enemy)
        {
            var result = new List<AttackHitEvent>();
            var hitEvents = enemy?.GetAttackHitEvents();

            if (hitEvents != null)
            {
                foreach (var hitEvent in hitEvents)
                {
                    if (hitEvent != null && !hitEvent.playTargetHurt)
                        continue;

                    result.Add(hitEvent ?? new AttackHitEvent());
                }
            }

            if (result.Count == 0)
                result.Add(new AttackHitEvent());

            return result;
        }

        private static void ResolveAmbushEnemy(EnemyEntity enemy, bool invokeEvent, bool killedByPlayer)
        {
            if (enemy == null || !enemy.IsActive)
                return;

            if (invokeEvent)
            {
                EventBus<EnemyDefeatedEvent>.Raise(new EnemyDefeatedEvent
                {
                    NodeId = enemy.OccupiedNode?.NodeId,
                    PowerGained = 0
                });
            }

            // Enemy đánh player rồi biến mất (không cầm kiếm / player chết) → không phải kill, không cộng Energy.
            if (!killedByPlayer)
            {
                enemy.OnRemoved();
                enemy.RequestDespawn();
                return;
            }

            // Spec D25: Ambush bị player hạ bằng kiếm = kill không điểm — chỉ cộng Energy.
            using (RelicManager.UseKillSource(KillSource.Ambush))
                enemy.OnDefeated(false);
        }

        private List<VisibleRewardRoomReward> BuildVisibleRewardRoomRewards(RewardRoomEntity rewardRoom, out int precomputedKeyAmount)
        {
            var result = new List<VisibleRewardRoomReward>();
            precomputedKeyAmount = 0;

            if (rewardRoom == null)
                return result;

            var nodeId = rewardRoom.OccupiedNode?.NodeId ?? _player.CurrentNode?.NodeId;
            var skipKeyView = rewardRoom.SkipKeyRewardView;
            var mergedCoinValue = 0;

            for (var rewardIndex = 0; rewardIndex < rewardRoom.Rewards.Count; rewardIndex++)
            {
                var reward = rewardRoom.Rewards[rewardIndex];
                if (reward == null) continue;

                if (reward.rewardType == RewardRoomRewardType.Key)
                {
                    if (GameManager.Instance?.HasClaimedRewardRoomKey(nodeId, rewardIndex) == true)
                        continue;

                    if (skipKeyView) 
                    {
                        if (GameManager.Instance?.TryClaimRewardRoomKey(nodeId, rewardIndex) == true)
                            precomputedKeyAmount += Mathf.Max(0, reward.value);

                        continue;
                    }

                    result.Add(new VisibleRewardRoomReward(reward, rewardIndex)); 
                    continue;
                }

                if (reward.rewardType == RewardRoomRewardType.Coin)
                {
                    mergedCoinValue += Mathf.Max(0, reward.value);
                    continue;
                }

                result.Add(new VisibleRewardRoomReward(reward, rewardIndex));
            }

            if (mergedCoinValue > 0)
            {
                result.Add(new VisibleRewardRoomReward(
                    new RewardRoomRewardEntry { rewardType = RewardRoomRewardType.Coin, value = mergedCoinValue },
                    -1));
            }

            return result;
        }

        private void HandleTeleportGate(MapNode node)
        {
            var gate = node.Entities.OfType<TeleportGateEntity>().FirstOrDefault();
            if (gate == null)
            {
                _player.StateMachine.ChangeState(_player.StateMachine.IdleState);
                _player.RefreshReachableGroundRings();
                return;
            }

            var partner = gate.FindPartner();
            if (partner?.OccupiedNode == null)
            {
                GameLogger.LogWarning(
                    $"[Teleport] Gate tại node '{node.NodeId}' (Pair {gate.PairId}) không tìm thấy đối tác.");
                _player.StateMachine.ChangeState(_player.StateMachine.IdleState);
                _player.RefreshReachableGroundRings();
                return;
            }

            TeleportWithEffectAsync(partner.OccupiedNode, partner.TeleportOffset).Forget();
        }

        private async UniTaskVoid TeleportWithEffectAsync(MapNode destinationNode, Vector2 teleportOffset)
        {
            _player.SetInputEnabled(false);

            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxTeleport);

            try
            {
                await _player.TeleportToNodeWithEffectAsync(destinationNode, teleportOffset, _player.InteractionToken);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (!_player.StateMachine.IsState<PlayerDeadState>())
                {
                    _player.RefreshReachableGroundRings();
                    _player.SetInputEnabled(true);
                }
            }
        }

        private readonly struct VisibleRewardRoomReward
        {
            public readonly RewardRoomRewardEntry Reward;
            public readonly int RewardIndex;

            public VisibleRewardRoomReward(RewardRoomRewardEntry reward, int rewardIndex)
            {
                Reward = reward;
                RewardIndex = rewardIndex;
            }
        }

        // Không có relic → bằng RewardRoomRewardEntry.ApplyPower (factor nguyên). Item Amplifier không áp ở đây (P7).
        private static int ApplyRewardRoomPower(RewardRoomRewardEntry reward, int power)
        {
            if (!reward.IsPowerReward)
                return reward.ApplyPower(power);

            var baseValue = reward.powerMode == RewardRoomPowerMode.Multiply
                ? PowerValue.Multiplier(Mathf.Max(1, reward.value))
                : PowerValue.Additive(reward.value);

            // Entry kiểu Power có thể còn sót itemData cũ trong serialize (field bị ShowIf ẩn).
            var item = reward.rewardType == RewardRoomRewardType.Item ? reward.itemData : null;
            var value = RelicManager.Instance != null
                ? RelicManager.Instance.PreviewRewardRoomPower(item, baseValue)
                : baseValue;

            return value.ApplyTo(power);
        }

        private void ApplyRewardRoomEntry(RewardRoomRewardEntry reward, int rewardIndex, ref bool hasSpecialReward,
            ref ItemDataSO firstItemReward)
        {
            switch (reward.rewardType)
            {
                case RewardRoomRewardType.Power:
                    EventBus<ItemCollectedEvent>.Raise(new ItemCollectedEvent
                    {
                        ItemType = reward.powerMode == RewardRoomPowerMode.Multiply
                            ? ItemType.Multiplier
                            : ItemType.Buff,
                        Value = reward.powerMode == RewardRoomPowerMode.Multiply
                            ? Mathf.Max(1, reward.value)
                            : Mathf.Max(0, reward.value),
                        NodeId = _player.CurrentNode?.NodeId
                    });
                    hasSpecialReward = true;
                    break;
                case RewardRoomRewardType.Item:
                    if (reward.itemData == null) return;

                    if (reward.itemData.IsWeapon)
                    {
                        _player.SetWeapon(reward.itemData.weaponData);
                        EventBus<WeaponReceivedEvent>.Raise(new WeaponReceivedEvent
                        {
                            WeaponItem = reward.itemData,
                            Source = WeaponSource.RewardRoom
                        });
                    }
                    else if (reward.itemData.IsSkin)
                    {
                        _player.SetSkin(reward.itemData.skinData);
                    }

                    EventBus<ItemCollectedEvent>.Raise(new ItemCollectedEvent
                    {
                        ItemType = reward.itemData.itemType,
                        Value = reward.IsPowerReward ? Mathf.Max(0, reward.value) : reward.itemData.value,
                        NodeId = _player.CurrentNode?.NodeId
                    });
                    firstItemReward ??= reward.itemData;
                    hasSpecialReward = true;
                    break;
            }
        }

        private static bool IsItemResult(InteractionResultType resultType)
        {
            return resultType is InteractionResultType.BuffCollected
                or InteractionResultType.DeBuffCollected
                or InteractionResultType.MultiplierCollected
                or InteractionResultType.KeyCollected;
        }

        private static void PlayClaimItemSfx()
        {
            if (AudioManager.Instance == null) return;
            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxClaimItem);
        }

        private static void PlayGetPointSfx()
        {
            if (AudioManager.Instance == null) return;
            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxGetPoint);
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
                if (!_player.StateMachine.IsState<PlayerDeadState>())
                {
                    _player.SetInputEnabled(true);
                    _player.StateMachine.ChangeState(_player.StateMachine.IdleState);
                    _player.RefreshReachableGroundRings();
                }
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

        private readonly struct LeverCameraTarget
        {
            public readonly bool HasTarget;
            public readonly Vector3 WorldPosition;
            public readonly DoorEntity Door;
            public readonly FogArea Fog;

            private LeverCameraTarget(bool hasTarget, Vector3 worldPosition, DoorEntity door, FogArea fog)
            {
                HasTarget = hasTarget;
                WorldPosition = worldPosition;
                Door = door;
                Fog = fog;
            }

            public static LeverCameraTarget None => default;

            public static LeverCameraTarget ForDoor(DoorEntity door) =>
                new(true, door.transform.position, door, null);

            public static LeverCameraTarget ForFog(FogArea fog) =>
                new(true, fog.GetFocusWorldPosition(), null, fog);
        }
    }
}