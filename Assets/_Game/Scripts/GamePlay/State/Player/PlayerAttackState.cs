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
        private const float EnemyHitMergeWindow = 0.05f;
        private bool _powerApplied;
        private int _remainingPowerHitEvents;
        
        public PlayerAttackState(PlayerStateMachine sm) : base(sm) { }

        public void Setup(InteractionResult result, MapNode targetNode)
        {
            _pendingResult = result;
            _targetNode    = targetNode;
            _powerApplied = false;
            _remainingPowerHitEvents = 0;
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
                
                if (isBoss)
                {
                    var boss = enemies[0] as BossEntity;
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
            
            await player.PlayDieAsync(ct);

            sm.DeadState.SetDeathContext(_pendingResult.RevivePower, _targetNode);
            player.SetPower(0, false, false);
            EventBus<LevelFailedEvent>.Raise(new LevelFailedEvent());
            sm.ChangeState(sm.DeadState);
        }
        
        private async UniTask ExecuteWinSequence(bool isBoss, CancellationToken ct)
        {
            var targetPos = _targetNode.transform.position + new Vector3(0, 3f, 0);

            _remainingPowerHitEvents = CountPowerHitEvents();
            
            await player.PlayAttackAsync(ct, targetPos, TriggerPlayerHitAsync);

            if (!_powerApplied)
            {
                GameLogger.LogWarning("[PlayerAttackState] Combat win has no player hit event. Applying power before enemy die.");
                ApplyPower(false, true);
            }

            await UniTask.WhenAll(enemies.Select(e => e.PlayDieAsync(ct)));

            DefeatEntities(_targetNode); 
            player.RefreshSortingForCurrentNode();

            if (HasPrincess(_targetNode))
            {
                player.ResetInteractionCts();
                sm.SaveTheGirlState.Setup(_targetNode);
                sm.ChangeState(sm.SaveTheGirlState);
                return;
            }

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
        
        private UniTask TriggerPlayerHitAsync(AttackHitEvent hitEvent, CancellationToken ct)
        {
            if (hitEvent?.shakeCamera == true)
                GameManager.Instance?.PlayShake(hitEvent.shakeForce);

            if (hitEvent == null || hitEvent.playTargetHurt)
            {
                EventBus<VibrationRequestedEvent>.Raise(new VibrationRequestedEvent
                {
                    Type = VibrationType.Light
                });
                
                _remainingPowerHitEvents--;
                
                if (_remainingPowerHitEvents <= 0)
                    ApplyPower(false, true);

                foreach (var enemy in enemies)
                    enemy?.PlayHurtAsync(ct).Forget();
            }

            return UniTask.CompletedTask;
        }

        private async UniTask PlayMergedEnemyHitsAsync(CancellationToken ct)
        {
            var hitDelays = BuildMergedEnemyHitDelays();

            var elapsed = 0f;
            foreach (var delay in hitDelays)
            {
                var wait = Mathf.Max(0f, delay - elapsed);
                if (wait > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(wait), cancellationToken: ct);

                elapsed = delay;

                player.PlayHurtAsync(ct).Forget();
            }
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

        private int CountPowerHitEvents()
        {
            if (player.SpineAnimator == null)
                return 1;

            var nextAttackIsA = !player.LastAttackWasA;
            var sequence = player.CurrentWeaponData?.GetAttackSequence(nextAttackIsA);

            if (sequence?.steps == null)
                return 0;

            var count = 0;
            foreach (var step in sequence.steps)
            {
                if (step?.hitEvents == null) continue;

                foreach (var hitEvent in step.hitEvents)
                {
                    if (hitEvent == null || hitEvent.playTargetHurt)
                        count++;
                }
            }

            return count;
        }
    }
}
