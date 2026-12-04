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
    public class PlayerInteractionHandler
    {
        private readonly PlayerController _player;
        private readonly ItemCollectInteraction _items;
        private readonly LeverInteraction _lever;
        private readonly BowTrapInteraction _bowTrap;
        private readonly RewardRoomInteraction _rewardRoom;

        public PlayerInteractionHandler(PlayerController player)
        {
            _player = player;
            _items = new ItemCollectInteraction(player);
            _lever = new LeverInteraction(player);
            _bowTrap = new BowTrapInteraction(player);
            _rewardRoom = new RewardRoomInteraction(player);
        }

        public void DisposeVfx() => _bowTrap.DisposeVfx();

        public void ResolveDestinationInteraction(bool userInitiated)
        {
            var node = _player.CurrentNode;
            var result = InteractionResolver.Resolve(node, _player.CurrentPower, PlayerInteractionCommon.Relics,
                PlayerInteractionCommon.PetBonusPerKill(_player));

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

            if (IsItemResult(result.ResultType) && _items.TryCollectRewardedAdItem(node))
                return;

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
                    _items.CollectItems(node);
                    break;

                case InteractionResultType.RewardRoomCollected:
                    _rewardRoom.CollectRewardRoom(node);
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
                    _lever.CollectLever(node);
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

            var result = InteractionResolver.Resolve(node, startPower, PlayerInteractionCommon.Relics,
                PlayerInteractionCommon.PetBonusPerKill(_player));
            return result.ResultType == InteractionResultType.CombatWin && !result.IsLethal;
        }

        // Thắng → đứng xa bắn cung. Thua mà node toàn quái đánh xa → vẫn đứng xa để bị bắn từ xa.
        public bool PredictsBowRangedCombat(MapNode node, int startPower)
        {
            if (PredictsCombatWin(node, startPower)) return true;
            if (node == null || !node.IsInteractable || !node.HasCombatEntity()) return false;

            var hasEnemy = false;
            foreach (var entity in node.Entities)
            {
                if (entity is not EnemyEntity enemy) continue;
                if (!enemy.IsRangedAttacker) return false;
                hasEnemy = true;
            }

            return hasEnemy;
        }

        public int CalculateProjectedPower(MapNode node, int startPower)
        {
            if (node == null || !node.IsInteractable)
                return startPower;

            var result = InteractionResolver.Resolve(node, startPower, PlayerInteractionCommon.Relics,
                PlayerInteractionCommon.PetBonusPerKill(_player));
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

                var itemResult = InteractionResolver.ResolveItem(item, power, PlayerInteractionCommon.Relics);
                if (itemResult.IsLethal)
                    return 0;

                if (itemResult.PowerMultiplier > 0f)
                    power = RelicMath.RoundHalfUp(power * itemResult.PowerMultiplier);
                else if (itemResult.PowerDelta != 0)
                    power += itemResult.PowerDelta;
            }

            return power;
        }

        public void SkipLeverCameraFocus() => _lever.SkipLeverCameraFocus();

        public UniTask RevealPhaseExitAsync(DoorEntity door, CancellationToken ct) => _lever.RevealPhaseExitAsync(door, ct);

        public bool TryBuildBowTrapApproach(List<MapNode> path, out List<MapNode> approachPath, out TrapEntity trap, out MapNode trapNode) =>
            _bowTrap.TryBuildBowTrapApproach(path, out approachPath, out trap, out trapNode);

        public void FireBowAtTrap(TrapEntity trap, MapNode trapNode) => _bowTrap.FireBowAtTrap(trap, trapNode);

        private static void CollectAllCoins(MapNode node)
        {
            var coins = node.Entities.OfType<CoinEntity>().ToList();
            foreach (var coin in coins)
                coin.Collect();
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

        private static bool IsItemResult(InteractionResultType resultType)
        {
            return resultType is InteractionResultType.BuffCollected
                or InteractionResultType.DeBuffCollected
                or InteractionResultType.MultiplierCollected
                or InteractionResultType.KeyCollected;
        }
    }
}
