using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Pet;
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

        public PlayerRangeAttackState(PlayerStateMachine sm) : base(sm)
        {
        }

        public void Setup(List<RangeEnemyEntity> attackers)
        {
            _attackers = attackers;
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
            var attackers = _attackers;
            _attackers = null;

            if (attackers == null || attackers.Count == 0)
            {
                ReturnToIdle();
                return;
            }

            var playerDied = false;
            var killingDamage = 0;
            var pet = player.Pet != null && player.Pet.BlocksSneakShot ? player.Pet : null;

            async UniTask OnEnemyHitAsync(RangeEnemyEntity source, CancellationToken hitCt)
            {
                if (playerDied || source == null) return;

                if (pet != null)
                {
                    pet.BlockHit(source.transform.position);
                    return;
                }

                var damage = Mathf.Max(0, source.RangeAttackDamage);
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
                    await player.PlayHurtAsync(hitCt);
                }
            }

            var shooters = new List<RangeEnemyEntity>(attackers.Count);
            foreach (var enemy in attackers)
                if (enemy != null && enemy.IsAwake)
                    shooters.Add(enemy);

            var ground = player.transform.position;
            var aim = player.GetCenterPosition();
            if (pet != null && shooters.Count > 0)
            {
                var shooterPositions = new List<Vector3>(shooters.Count);
                foreach (var enemy in shooters)
                    shooterPositions.Add(enemy.transform.position);
                aim = pet.BeginGuard(shooterPositions);
                ground = pet.GuardGround;
            }

            try
            {
                var tasks = new List<UniTask>(shooters.Count);
                foreach (var enemy in shooters)
                    tasks.Add(enemy.PlayRangeAttackAsync(ground, aim, OnEnemyHitAsync, ct));

                if (tasks.Count > 0)
                    await UniTask.WhenAll(tasks);
            }
            finally
            {
                pet?.EndGuard();
            }

            if (playerDied)
            {
                sm.DeadState.SetDeathContext(killingDamage + 1, player.CurrentNode);
                EventBus<LevelFailedEvent>.Raise(new LevelFailedEvent());
                sm.ChangeState(sm.DeadState);
                return;
            }

            ReturnToIdle();
        }

        private void ReturnToIdle()
        {
            if (sm.IsState<PlayerDeadState>())
                return;

            sm.ChangeState(sm.IdleState);
            player.RefreshReachableGroundRings();
        }
    }
}