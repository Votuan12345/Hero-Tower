using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Gameplay;
using HeroTower.Map;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Player
{
    public class PlayerAttackState : PlayerBaseState
    {
        private InteractionResult _pendingResult;
        private MapNode _targetNode;
        private readonly List<EnemyEntity> enemies = new();
        private readonly List<UniTask> _enemyDeathTasks = new();
        private readonly List<UniTask> _powerOrbTasks = new();
        
        private bool _powerApplied;
        private int _remainingPowerHitEvents;
        private bool _playerDeathStarted;
        private UniTask _playerDeathTask;
        
        private const float EnemyHitMergeWindow = 0.05f;
        private const float HitStopDuration = HitStopUtility.DefaultDuration;
        
        public PlayerAttackState(PlayerStateMachine sm) : base(sm) { }

        public void Setup(InteractionResult result, MapNode targetNode)
        {
            _pendingResult = result;
            _targetNode    = targetNode;
            _powerApplied = false;
            _remainingPowerHitEvents = 0;
            _playerDeathStarted = false;
            _playerDeathTask = default;
            _enemyDeathTasks.Clear();
            _powerOrbTasks.Clear();
        }

        public override void OnEnter()
        {
            enemies.Clear();
            player.SetInputEnabled(false);
            player.SpineAnimator?.PlayIdle();
            ExecuteAsync(player.InteractionToken).Forget();
        }

        // ─────────────────────────────────────────────────────────────────────────
        private async UniTaskVoid ExecuteAsync(CancellationToken ct)
        {
            try
            {
                bool isWin  = _pendingResult.ResultType == InteractionResultType.CombatWin;
                enemies.AddRange(_targetNode.Entities.OfType<EnemyEntity>());
                bool isBoss = enemies.Count == 1 && enemies[0] is BossEntity;

                // ── Boss Roar ─────────────────────────────────────────────────────
                foreach (var e in enemies)
                {
                    e.FaceTarget(player.transform.position);
                }
                
                var boss = enemies[0] as BossEntity;
                
                if (isBoss)
                {
                    if (boss != null) await boss.PlayRoarAsync(ct);
                }

                if (isWin)
                    await ExecuteWinSequence(isBoss, ct);
                else
                    await ExecuteLoseSequence(ct);
            }
            catch (OperationCanceledException) { }
        }

        private async UniTask ExecuteLoseSequence(CancellationToken ct)
        {
            if (enemies.Count > 0)
            {
                await UniTask.WhenAll(
                    UniTask.WhenAll(enemies.Select(e => e.PlayAttackAsync(ct))),
                    PlayMergedEnemyHitsAsync(ct)
                );
            }
            
            if (ct.IsCancellationRequested) return;
            
            if (!_playerDeathStarted)
            {
                player.PlayHitFeedbackAsync(ct).Forget();
                StartPlayerDeath(ct);
            }

            await AwaitPlayerDeathAsync(ct);

            if (ct.IsCancellationRequested) return;
            
            sm.DeadState.SetDeathContext(_pendingResult.RevivePower, _targetNode);
            player.SetPower(0, false, false);
            EventBus<LevelFailedEvent>.Raise(new LevelFailedEvent());
            sm.ChangeState(sm.DeadState);
        }
        
        private async UniTask ExecuteWinSequence(bool isBoss, CancellationToken ct)
        {
            var targetPos = _targetNode.transform.position + new Vector3(0, 3f, 0);

            _remainingPowerHitEvents = player.CountUpcomingAttackHitEvents();
            
            await player.PlayAttackAsync(ct, targetPos, TriggerPlayerHitAsync);

            if (ct.IsCancellationRequested) return;
            
            if (_enemyDeathTasks.Count == 0)
            {
                GameLogger.LogWarning("[PlayerAttackState] Combat win has no killing hit event. Starting enemy die after attack.");
                StartEnemyDeath(ct);

                foreach (var enemy in enemies)
                    enemy?.PlayHitFeedbackAsync(ct).Forget();
            }
            
            await AwaitEnemyDeathAsync(ct);
            await AwaitPowerOrbVFXAsync(ct);

            if (ct.IsCancellationRequested) return;
            
            ApplyPower();

            DefeatEntities(_targetNode); 
            player.RefreshSortingForCurrentNode();

            if (HasPrincess(_targetNode))
            {
                player.ResetInteractionCts();
                sm.SaveTheGirlState.Setup(_targetNode);
                sm.ChangeState(sm.SaveTheGirlState);
                return;
            }

            player.RefreshReachableGroundRings();
            player.SpineAnimator?.PlayIdle();
            
            sm.ChangeState(sm.IdleState);
        }

        // ─────────────────────────────────────────────────────────────────────────
        private void ApplyPower(bool isVFX = true, bool isSFX = true)
        {
            if (_powerApplied)
                return;

            _powerApplied = true;

            if (_pendingResult.PowerMultiplier > 0f)
                player.SetPower(Mathf.RoundToInt(player.CurrentPower * _pendingResult.PowerMultiplier), isVFX, isSFX);
            else if (_pendingResult.PowerDelta != 0)
                player.SetPower(player.CurrentPower + _pendingResult.PowerDelta, isVFX, isSFX);
        }

        private static void DefeatEntities(MapNode node)
        {
            var targets = node.Entities.OfType<EnemyEntity>().ToList();
            foreach (var e in targets)
                e.OnDefeated();
        }

        private static bool HasPrincess(MapNode node)
        {
            return node != null && node.Entities.OfType<PrincessEntity>().Any();
        }
        
        private async UniTask TriggerPlayerHitAsync(AttackHitEvent hitEvent, CancellationToken ct)
        {
            bool isDamagingHit = hitEvent == null || hitEvent.playTargetHurt;
            bool isKillingHit = isDamagingHit && _remainingPowerHitEvents - 1 <= 0;

            if (isKillingHit)
                await PlayKillingHitStopAsync(ct);
            
            if (hitEvent?.shakeCamera == true)
            {
                GameManager.Instance?.PlayShake(hitEvent.shakeForce);
            }

            if (hitEvent?.hitVfxPrefab != null)
            {
                foreach (var enemy in enemies)
                {
                    if(enemy == null) continue;
                    var targetPos = enemy.transform.position + new Vector3(0, 3f, 0);
                    enemy.PlayWeaponHitVfx(hitEvent.hitVfxPrefab, targetPos);
                }
            }
            
            if (isDamagingHit)
            {
                EventBus<VibrationRequestedEvent>.Raise(new VibrationRequestedEvent
                {
                    Type = VibrationType.Light
                });
                
                var playerPos = player.transform.position;
                foreach (var enemy in enemies)
                    enemy?.PlayKnockback(playerPos);
                
                _remainingPowerHitEvents--;
                
                if (_remainingPowerHitEvents <= 0)
                {
                    StartEnemyDeath(ct);

                    foreach (var enemy in enemies)
                        enemy?.PlayHitFeedbackAsync(ct).Forget();
                }
                else
                {
                    foreach (var enemy in enemies)
                        enemy?.PlayHurtAsync(ct).Forget();
                }
            }
        }

        private async UniTask PlayMergedEnemyHitsAsync(CancellationToken ct)
        {
            var hitDelays = BuildMergedEnemyHitDelays();
            var knockbackSource = _targetNode.transform.position;
            
            var elapsed = 0f;
            for (var i = 0; i < hitDelays.Count; i++)
            {
                var delay = hitDelays[i];
                var wait = Mathf.Max(0f, delay - elapsed);
                if (wait > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(wait), cancellationToken: ct);

                elapsed = delay;

                bool isFinalKillingHit = i == hitDelays.Count - 1;
                player.PlayKnockback(knockbackSource);
                
                if (isFinalKillingHit)
                {
                    await PlayKillingHitStopAsync(ct);
                    
                    player.PlayHitFeedbackAsync(ct).Forget();
                    StartPlayerDeath(ct);
                }
                else
                {
                    player.PlayHurtAsync(ct).Forget();
                }
            }
        }

        private void StartEnemyDeath(CancellationToken ct)
        {
            if (_enemyDeathTasks.Count > 0)
                return;

            foreach (var enemy in enemies)
            {
                if (enemy == null)
                    continue;

                _enemyDeathTasks.Add(enemy.PlayDieAsync(ct, OnEnemyFallenAsync));
            }
        }

        private UniTask OnEnemyFallenAsync(EnemyEntity enemy, CancellationToken ct)
        {
            if (enemy == null || enemy.PowerOrbCount <= 0)
                return UniTask.CompletedTask;

            _powerOrbTasks.Add(player.PlayPowerOrbCollectAsync(enemy, ct));
            return UniTask.CompletedTask;
        }

        private async UniTask AwaitEnemyDeathAsync(CancellationToken ct)
        {
            if (_enemyDeathTasks.Count == 0)
                StartEnemyDeath(ct);

            if (_enemyDeathTasks.Count > 0)
                await UniTask.WhenAll(_enemyDeathTasks);
        }

        private async UniTask AwaitPowerOrbVFXAsync(CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            if (_powerOrbTasks.Count > 0)
                await UniTask.WhenAll(_powerOrbTasks);
        }

        private void StartPlayerDeath(CancellationToken ct)
        {
            if (_playerDeathStarted)
                return;

            _playerDeathStarted = true;
            _playerDeathTask = player.PlayDieAsync(ct);
        }

        private async UniTask AwaitPlayerDeathAsync(CancellationToken token)
        {
            if (_playerDeathStarted && !token.IsCancellationRequested)
                await _playerDeathTask;
        }

        private List<float> BuildMergedEnemyHitDelays()
        {
            var delays = new List<float>();
            var hasConfiguredHitEvents = false;

            foreach (var enemy in enemies)
            {
                if (enemy == null) continue;
                hasConfiguredHitEvents |= enemy.HasConfiguredAttackHitEvents;

                var hitEvents = enemy.GetAttackHitEvents();
                if (hitEvents == null) continue;

                foreach (var hitEvent in hitEvents)
                {
                    if (hitEvent != null && !hitEvent.playTargetHurt) continue;
                    delays.Add(Mathf.Max(0f, hitEvent?.delay ?? AttackHitEvent.DefaultDelay));
                }
            }

            if (delays.Count == 0 && !hasConfiguredHitEvents)
                delays.Add(AttackHitEvent.DefaultDelay);

            delays.Sort();

            var merged = new List<float>();
            foreach (var delay in delays)
            {
                if (merged.Count == 0 || delay - merged[^1] > EnemyHitMergeWindow)
                    merged.Add(delay);
            }

            return merged;
        }
        
        private async UniTask PlayKillingHitStopAsync(CancellationToken ct)
        {
            var freezeActions = new List<Action<float>>
            {
                player.SpineAnimator.SetTimeScale,
                scale => player.SetWeaponVfxPaused(scale <= 0f)
            };

            foreach (var enemy in enemies)
            {
                if (enemy == null) continue;
                freezeActions.Add(enemy.SetAnimationTimeScale);
                freezeActions.Add(scale => enemy.SetActiveVfxPaused(scale <= 0f));
            }

            await HitStopUtility.PlayAsync(HitStopDuration, ct, freezeActions.ToArray());
        }
    }
}
