using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Shared;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace HeroTower.Player
{
    public class PlayerRangeAttackState : PlayerBaseState
    {
        private List<RangeEnemyEntity> _attackers;
        private Action _resumeAfter;
        private Action _onCompleted;

        public PlayerRangeAttackState(PlayerStateMachine sm) : base(sm)
        {
        }

        public void Setup(List<RangeEnemyEntity> attackers, Action resumeAfter, Action onCompleted = null)
        {
            _attackers = attackers;
            _resumeAfter = resumeAfter;
            _onCompleted = onCompleted;
        }

        public override void OnEnter()
        {
            player.SetInputEnabled(false);
            player.SpineAnimator?.PlayIdle();
            ExecuteAsync(player.InteractionToken).Forget();
        }

        private async UniTaskVoid ExecuteAsync(CancellationToken ct)
        {
            try
            {
                await PlayAttackersAsync(ct);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private async UniTask PlayAttackersAsync(CancellationToken ct)
        {
            try
            {
                if (_attackers == null || _attackers.Count == 0)
                {
                    _resumeAfter?.Invoke();
                    return;
                }

                var playerDied = false;
                var killingDamage = 0;

                async UniTask OnEnemyHitAsync(RangeEnemyEntity source, CancellationToken hitCt)
                {
                    if (playerDied || source == null) return;

                    var damage = Mathf.Max(0, source.Power);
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
                        playerDied = true;
                        killingDamage = damage;
                        player.PlayHitFeedbackAsync(hitCt).Forget();
                        await player.PlayDieAsync(hitCt);
                    }
                    else
                    {
                        player.PlayHurtAsync(hitCt).Forget();
                    }
                }

                var tasks = new List<UniTask>(_attackers.Count);
                foreach (var enemy in _attackers)
                {
                    if (enemy == null) continue;
                    tasks.Add(enemy.PlayRangeAttackAsync(player.transform.position, OnEnemyHitAsync, ct));
                }

                if (tasks.Count > 0)
                    await UniTask.WhenAll(tasks);

                if (playerDied)
                {
                    sm.DeadState.SetDeathContext(killingDamage + 1, player.CurrentNode);
                    EventBus<LevelFailedEvent>.Raise(new LevelFailedEvent());
                    sm.ChangeState(sm.DeadState);
                    return;
                }

                _resumeAfter?.Invoke();
            }
            finally
            {
                _onCompleted?.Invoke();
            }
        }
    }
}