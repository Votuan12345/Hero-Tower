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
    /// <summary>
    /// Hang doi damage tu cac nguon "passive/khong dong bo voi Player state" (vi du: Bomb no
    /// dung luc Player dang ban - combat, reward room, save-the-girl...). Damage khong ap ngay
    /// ma cho toi khi Player quay ve IdleState moi xu ly, tranh dung do voi cac state khac dang chay.
    /// GameManager.HandleIdleStateEntered la noi duy nhat goi ProcessPendingAsync.
    /// </summary>
    public static class PlayerPendingDamageQueue
    {
        private static readonly List<int> _pending = new();
        private static bool _isProcessing;

        public static void Enqueue(int damage)
        {
            if (damage <= 0) return;
            _pending.Add(damage);
        }

        public static void Clear() => _pending.Clear();

        public static void ProcessPendingAsync(PlayerController player)
        {
            if (player == null || _isProcessing || _pending.Count == 0)
                return;

            ProcessPendingCoreAsync(player, player.InteractionToken).Forget();
        }

        private static async UniTaskVoid ProcessPendingCoreAsync(PlayerController player, CancellationToken ct)
        {
            _isProcessing = true;
            player.SetInputEnabled(false);

            try
            {
                while (_pending.Count > 0)
                {
                    if (player.StateMachine.IsState<PlayerDeadState>())
                        break;

                    var damage = _pending[0];
                    _pending.RemoveAt(0);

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
                        player.StateMachine.DeadState.SetDeathContext(damage + 1, player.CurrentNode);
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