using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Pet;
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
    internal sealed class RewardRoomInteraction
    {
        private readonly PlayerController _player;

        public RewardRoomInteraction(PlayerController player)
        {
            _player = player;
        }

        public void CollectRewardRoom(MapNode node)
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
                    _ => PlayerInteractionCommon.PlayGetPointSfx(),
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
                    PlayerInteractionCommon.RaiseNodePowerEffect(_player);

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

                await _player.PlayPendingEquipAnimationsAsync(ct);

                if (hasSpecialReward && _player.SpineAnimator != null)
                {
                    PlayerInteractionCommon.PlayClaimItemSfx();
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
                PlayerInteractionCommon.ReturnToIdleIfAlive(_player);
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
                PlayerInteractionCommon.ReturnToIdleIfAlive(_player);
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

            if (_player.Pet != null && _player.Pet.GuardsAmbush)
            {
                await PlayRewardRoomAmbushPetGuardAsync(rewardRoom, enemy, enemySpawnPosition, ct);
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
            AttackVariant? forceAttackVariant = AttackVariant.Chest;

            var remainingHitEvents = _player.CountUpcomingAttackHitEvents(forceAttackVariant);
            var comboHitIndex = 0;
            var enemyDied = false;

            async UniTask OnHitAsync(AttackHitEvent hitEvent, CancellationToken hitCt)
            {
                bool canDamage = !enemyDied && enemy != null && enemy.IsActive;
                bool isDamagingHit = canDamage && (hitEvent == null || hitEvent.playTargetHurt);

                if (isDamagingHit)
                {
                    bool isKillingHit = remainingHitEvents - 1 <= 0;
                    var comboIndex = comboHitIndex++;
                    await CombatHitFeel.PlayPlayerStrikeAsync(_player, new[] { enemy }, hitEvent, comboIndex, isKillingHit, hitCt);
                }

                if (hitEvent?.hitVfxPrefab != null && enemy != null)
                {
                    var vfxPos = enemy.transform.position + new Vector3(0, 3f, 0);
                    enemy.PlayWeaponHitVfx(hitEvent.hitVfxPrefab, vfxPos);
                }

                if (!isDamagingHit) return;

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

            var petBonus = PlayerInteractionCommon.PetBonusPerKill(_player);
            if (petBonus > 0)
            {
                _player.SetPower(_player.CurrentPower + petBonus);
                _player.Pet.PlayKillReaction(new[] { enemySpawnPosition });
            }
        }

        private async UniTask PlayRewardRoomAmbushPetGuardAsync(
            RewardRoomEntity rewardRoom,
            EnemyEntity enemy,
            Vector3 enemySpawnPosition,
            CancellationToken ct)
        {
            if (rewardRoom == null)
                return;

            var pet = _player.Pet;
            pet.MoveToGuardPosition(Vector3.Lerp(_player.transform.position, enemySpawnPosition, 0.5f));
            pet.FaceTarget(enemySpawnPosition);

            await UniTask.WhenAll(enemy.PlayAttackAsync(ct), pet.PlayAnimAsync(PetAnimRole.Protect, ct),
                ShowPetBlocksAsync(enemy, pet, ct));
            await UniTask.Delay(TimeSpan.FromSeconds(0.1f), cancellationToken: ct);

            if (rewardRoom != null)
                rewardRoom.PlayAmbushCloseVFXAsync(enemySpawnPosition, CancellationToken.None).Forget();

            await UniTask.Delay(TimeSpan.FromSeconds(rewardRoom.AmbushDelayVFX), cancellationToken: ct);

            rewardRoom.MarkAmbushResolved();
            rewardRoom.Collect();
            ResolveAmbushEnemy(enemy, true, killedByPlayer: false);
        }

        private static async UniTask ShowPetBlocksAsync(EnemyEntity enemy, PetController pet, CancellationToken ct)
        {
            var elapsed = 0f;
            foreach (var hitEvent in BuildAmbushEnemyHitEvents(enemy))
            {
                var delay = Mathf.Max(0f, hitEvent?.delay ?? AttackHitEvent.DefaultDelay);
                var wait = Mathf.Max(0f, delay - elapsed);
                if (wait > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(wait), cancellationToken: ct);

                elapsed = delay;
                pet.ShowBlock();
            }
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

                await CombatHitFeel.PlayEnemyStrikeAsync(_player, new[] { enemy }, enemy.transform.position, hitEvent, i, isFinalHit, ct);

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
    }
}
