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
        private int _comboHitIndex;
        private int _remainingPowerHitEvents;
        private int _totalPowerHitEvents;
        private bool _playerDeathStarted;
        private UniTask _playerDeathTask;

        private const float EnemyHitMergeWindow = 0.05f;
        private const float HitStopDuration = HitStopUtility.DefaultDuration;
        private const float DefaultPowerDrainComboShare = 0.55f;

        private readonly struct MergedEnemyHit
        {
            public readonly float Delay;
            public readonly AttackHitEvent Source;

            public MergedEnemyHit(float delay, AttackHitEvent source)
            {
                Delay = delay;
                Source = source;
            }
        }

        public PlayerAttackState(PlayerStateMachine sm) : base(sm)
        {
        }

        public void Setup(InteractionResult result, MapNode targetNode)
        {
            _pendingResult = result;
            _targetNode = targetNode;
            _powerApplied = false;
            _comboHitIndex = 0;
            _remainingPowerHitEvents = 0;
            _totalPowerHitEvents = 0;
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

        private async UniTaskVoid ExecuteAsync(CancellationToken ct)
        {
            try
            {
                bool isWin = _pendingResult.ResultType == InteractionResultType.CombatWin;
                enemies.AddRange(_targetNode.Entities.OfType<EnemyEntity>());
                bool isBoss = enemies.Count == 1 && enemies[0] is BossEntity;

                var wakeTasks = enemies.OfType<RangeEnemyEntity>().Select(r => r.EnsureAwakeAsync()).ToList();
                if (wakeTasks.Count > 0)
                    await UniTask.WhenAll(wakeTasks).AttachExternalCancellation(ct);

                foreach (var e in enemies)
                {
                    e.FaceTarget(player.transform.position);
                }

                var boss = enemies[0] as BossEntity;

                if (isBoss)
                {
                    PlayGoalCameraZoom(boss.transform.position, ct);
                    await boss.PlayRoarAsync(ct);
                }

                if (isWin)
                    await ExecuteWinSequence(isBoss, ct);
                else
                    await ExecuteLoseSequence(ct);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private async UniTask ExecuteLoseSequence(CancellationToken ct)
        {
            if (IsBowRangedLose())
            {
                await PlayRangedEnemyHitsAsync(ct);
            }
            else if (enemies.Count > 0)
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
            AttackVariant? forcedVariant = isBoss ? AttackVariant.C : null;
            _remainingPowerHitEvents = player.CountUpcomingAttackHitEvents(forcedVariant);
            _totalPowerHitEvents = _remainingPowerHitEvents;

            var nodePosition = _targetNode.transform.position;
            var targetPositions = enemies.Select(e => e.GetAttackTargetPosition()).ToList();
            
            await player.PlayAttackAsync(ct, targetPositions, nodePosition, ProjectileTrajectoryType.Straight, TriggerPlayerHitAsync, forcedVariant);

            if (ct.IsCancellationRequested) return;

            if (_enemyDeathTasks.Count == 0)
            {
                GameLogger.LogWarning(
                    "[PlayerAttackState] Combat win has no killing hit event. Starting enemy die after attack.");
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

            CombatFeelPreset preset = null;
            if (isDamagingHit)
            {
                bool isKillingHit = _remainingPowerHitEvents - 1 <= 0;
                var feelType = hitEvent?.feelType ?? CombatFeelSequenceType.Combo;
                preset = player.PlayerAttackFeelDatabase?.GetPreset(feelType, _comboHitIndex, isKillingHit);
                _comboHitIndex++;

                if (preset != null && preset.hitStopDuration > 0f)
                    await PlayHitStopAsync(preset.hitStopDuration, ct);

                if (preset != null && preset.shakeType != CameraShakeType.None)
                    EventBus<CameraShakeRequestedEvent>.Raise(new CameraShakeRequestedEvent { Type = preset.shakeType });
            }

            if (hitEvent?.hitVfxPrefab != null)
            {
                foreach (var enemy in enemies)
                {
                    if(enemy == null) continue;
                    var targetPos = enemy.GetAttackTargetPosition();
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
                bool isKillingHit = _remainingPowerHitEvents - 1 <= 0;
                var deathLaunch = isKillingHit ? AttackHitEvent.ResolveDeathLaunch(hitEvent, preset) : null;
                foreach (var enemy in enemies)
                {
                    if (enemy == null) continue;
                    if (isKillingHit && enemy.TryPlayDeathLaunch(playerPos, deathLaunch)) continue;
                    enemy.PlayKnockback(playerPos, preset?.knockbackDistance ?? -1f, preset?.knockbackDuration ?? -1f);
                }

                PlayEnemyPowerDrain(_totalPowerHitEvents - _remainingPowerHitEvents);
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
            var hits = BuildMergedEnemyHits();
            var knockbackSource = _targetNode.transform.position;

            var elapsed = 0f;
            for (var i = 0; i < hits.Count; i++)
            {
                var hit = hits[i];
                var wait = Mathf.Max(0f, hit.Delay - elapsed);
                if (wait > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(wait), cancellationToken: ct);

                elapsed = hit.Delay;

                bool isFinalKillingHit = i == hits.Count - 1;

                if (!isFinalKillingHit)
                    AudioManager.Instance?.PlayPlayerHurt();

                var feelType = hit.Source?.feelType ?? CombatFeelSequenceType.Combo;
                var preset = player.EnemyAttackFeelDatabase?.GetPreset(feelType, i, isFinalKillingHit);

                player.PlayKnockback(knockbackSource, preset?.knockbackDistance ?? -1f,
                    preset?.knockbackDuration ?? -1f);

                if (preset != null && preset.hitStopDuration > 0f)
                    await PlayHitStopAsync(preset.hitStopDuration, ct);

                if (preset != null && preset.shakeType != CameraShakeType.None)
                    EventBus<CameraShakeRequestedEvent>.Raise(new CameraShakeRequestedEvent { Type = preset.shakeType });

                PlayPlayerPowerDrain(i, hits.Count);

                if (isFinalKillingHit)
                {
                    player.PlayHitFeedbackAsync(ct).Forget();
                    StartPlayerDeath(ct);
                }
                else
                {
                    player.PlayHurtAsync(ct).Forget();
                }
            }
        }

        private bool IsBowRangedLose() =>
            player.CurrentWeapon == WeaponType.Bow && enemies.Count > 0 && enemies.All(e => e is RangeEnemyEntity);

        private async UniTask PlayRangedEnemyHitsAsync(CancellationToken ct)
        {
            var attackers = enemies.OfType<RangeEnemyEntity>().ToList();
            var hitsDone = 0;

            async UniTask OnHitAsync(RangeEnemyEntity source, CancellationToken hitCt)
            {
                if (_playerDeathStarted) return;

                var hitIndex = hitsDone++;
                bool isFinalKillingHit = hitsDone >= attackers.Count;
                var preset = player.EnemyAttackFeelDatabase?.GetPreset(CombatFeelSequenceType.Combo, hitIndex, isFinalKillingHit);

                player.PlayKnockback(source.transform.position, preset?.knockbackDistance ?? -1f,
                    preset?.knockbackDuration ?? -1f);

                if (preset != null && preset.shakeType != CameraShakeType.None)
                    EventBus<CameraShakeRequestedEvent>.Raise(new CameraShakeRequestedEvent { Type = preset.shakeType });

                PlayPlayerPowerDrain(hitIndex, attackers.Count);

                if (isFinalKillingHit)
                {
                    player.PlayHitFeedbackAsync(ct).Forget();
                    StartPlayerDeath(ct);
                }
                else
                {
                    AudioManager.Instance?.PlayPlayerHurt();
                    await player.PlayHurtAsync(hitCt);
                }
            }

            await UniTask.WhenAll(attackers.Select(e =>
                e.PlayRangeAttackAsync(player.transform.position, player.GetCenterPosition(), OnHitAsync, ct)));
        }

        private void PlayEnemyPowerDrain(int hitsDone)
        {
            var share = player.PlayerAttackFeelDatabase?.powerDrainComboShare ?? DefaultPowerDrainComboShare;
            var fromFraction = PowerDrainSchedule.RemainingFraction(hitsDone, _totalPowerHitEvents, share);
            var toFraction = PowerDrainSchedule.RemainingFraction(hitsDone + 1, _totalPowerHitEvents, share);
            var isFinal = hitsDone + 1 >= _totalPowerHitEvents;

            if (enemies.Count > 1)
            {
                var totalPower = 0;
                foreach (var enemy in enemies)
                    if (enemy != null) totalPower += enemy.Power;

                if (_targetNode.TryPlayPowerDrain(PowerDrainSchedule.Apply(totalPower, fromFraction),
                        PowerDrainSchedule.Apply(totalPower, toFraction), isFinal))
                    return;
            }

            foreach (var enemy in enemies)
            {
                if (enemy == null) continue;
                enemy.PlayPowerDrain(PowerDrainSchedule.Apply(enemy.Power, fromFraction),
                    PowerDrainSchedule.Apply(enemy.Power, toFraction), isFinal);
            }
        }

        private void PlayPlayerPowerDrain(int hitsDone, int totalHits)
        {
            var share = player.EnemyAttackFeelDatabase?.powerDrainComboShare ?? DefaultPowerDrainComboShare;
            var power = player.CurrentPower;
            player.PlayPowerDrain(
                PowerDrainSchedule.Apply(power, PowerDrainSchedule.RemainingFraction(hitsDone, totalHits, share)),
                PowerDrainSchedule.Apply(power, PowerDrainSchedule.RemainingFraction(hitsDone + 1, totalHits, share)),
                hitsDone + 1 >= totalHits);
        }

        private List<MergedEnemyHit> BuildMergedEnemyHits()
        {
            var raw = new List<MergedEnemyHit>();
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
                    raw.Add(new MergedEnemyHit(Mathf.Max(0f, hitEvent?.delay ?? AttackHitEvent.DefaultDelay),
                        hitEvent));
                }
            }

            if (raw.Count == 0 && !hasConfiguredHitEvents)
                raw.Add(new MergedEnemyHit(AttackHitEvent.DefaultDelay, null));

            raw.Sort((a, b) => a.Delay.CompareTo(b.Delay));

            var merged = new List<MergedEnemyHit>();
            foreach (var hit in raw)
            {
                if (merged.Count == 0 || hit.Delay - merged[^1].Delay > EnemyHitMergeWindow)
                    merged.Add(hit);
            }

            return merged;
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

        private async UniTask PlayHitStopAsync(float duration, CancellationToken ct)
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

            await HitStopUtility.PlayAsync(duration, ct, freezeActions.ToArray());
        }
    }
}