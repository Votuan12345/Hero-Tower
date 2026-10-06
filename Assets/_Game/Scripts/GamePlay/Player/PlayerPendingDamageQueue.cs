using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Shared;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace HeroTower.Player
{
    public static class PlayerPendingDamageQueue
    {
        // Delta có dấu: âm = damage, dương = cộng Power (Boom Master).
        private static readonly List<int> _pending = new();
        private static bool _isProcessing;

        public static void Enqueue(int damage)
        {
            if (damage <= 0) return;
            EnqueueDelta(-damage);
        }

        public static void EnqueueDelta(int delta)
        {
            if (delta == 0) return;
            _pending.Add(delta);

            TryProcessImmediately();
        }

        public static void Clear() => _pending.Clear();

        public static void ProcessPendingAsync(PlayerController player)
        {
            if (player == null || _isProcessing || _pending.Count == 0)
                return;
            RunPendingAsync(player).Forget();
        }

        private static void TryProcessImmediately()
        {
            var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null) return;

            if (player.StateMachine.IsState<PlayerIdleState>() || player.IsMovingAlongPath)
                ProcessPendingAsync(player);
        }

        private static async UniTask RunPendingAsync(PlayerController player)
        {
            var wasMoving = player.IsMovingAlongPath;
            if (wasMoving)
                player.PauseMovementInPlace();
            try
            {
                await ProcessPendingCoreAsync(player, player.InteractionToken);
            }
            finally
            {
                if (wasMoving && !player.StateMachine.IsState<PlayerDeadState>())
                {
                    player.ResumeMovementInPlace();
                    player.PlayMoveVisualOnly();
                }
            }
        }

        private static async UniTask ProcessPendingCoreAsync(PlayerController player, CancellationToken ct)
        {
            _isProcessing = true;
            player.SetInputEnabled(false);

            try
            {
                while (_pending.Count > 0)
                {
                    if (player.StateMachine.IsState<PlayerDeadState>())
                        break;

                    var delta = _pending[0];
                    _pending.RemoveAt(0);

                    if (delta > 0)
                    {
                        player.SetPower(player.CurrentPower + delta);
                        continue;
                    }

                    var damage = -delta;
                    var newPower = Mathf.Max(0, player.CurrentPower - damage);
                    var isKillingHit = newPower <= 0;

                    player.ShowDamagePopup(damage);

                    EventBus<VibrationRequestedEvent>.Raise(new VibrationRequestedEvent
                    {
                        Type = VibrationType.Medium
                    });

                    player.SetPower(newPower, false, false);

                    if (isKillingHit)
                    {
                        var deathNode = player.PendingMoveDestination ?? player.CurrentNode;
                        player.StateMachine.DeadState.SetDeathContext(damage + 1, deathNode);
                        player.PlayHitFeedbackAsync(ct).Forget();
                        await player.PlayDieAsync(ct);

                        EventBus<LevelFailedEvent>.Raise(new LevelFailedEvent());
                        player.StateMachine.ChangeState(player.StateMachine.DeadState);
                        return;
                    }

                    await player.PlayHurtAsync(ct);
                }
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                _isProcessing = false;

                if (!player.StateMachine.IsState<PlayerDeadState>())
                    player.SetInputEnabled(true);
            }
        }
    }
}