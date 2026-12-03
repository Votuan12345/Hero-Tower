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
        private readonly WorldVfxPool _groundHitVfxPool = new("GroundHitVfxPool");

        private bool _powerApplied;
        private int _comboHitIndex;
        private int _remainingPowerHitEvents;
        private int _totalPowerHitEvents;
        private bool _playerDeathStarted;
        private UniTask _playerDeathTask;
        private bool _petReactionStarted;
        private UniTask _petReactionTask;

        private const float EnemyHitMergeWindow = 0.05f;
        private const float HitStopDuration = HitStopUtility.DefaultDuration;
        private const float DefaultPowerDrainComboShare = 0.55f;

        private readonly struct MergedEnemyHit
        {
            public readonly float Delay;
            public readonly AttackHitEvent Source;
            public readonly EnemyEntity Attacker;

            public MergedEnemyHit(float delay, AttackHitEvent source, EnemyEntity attacker)
            {
                Delay = delay;
                Source = source;
                Attacker = attacker;
            }
        }

        public PlayerAttackState(PlayerStateMachine sm) : base(sm)
        {
        }

        internal void DisposeGroundHitVfxPool() => _groundHitVfxPool.Dispose();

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
            _petReactionStarted = false;
            _petReactionTask = default;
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
            if (IsRangedLose())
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
            StartPetKillReaction(ct);
            await AwaitPowerOrbVFXAsync(ct);

            if (ct.IsCancellationRequested) return;

            ApplyPower();

            DefeatEntities(_targetNode);
            player.RefreshSortingForCurrentNode();
            await _petReactionTask;
            if (ct.IsCancellationRequested) return;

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
            else if (_pendingResult.PowerDelta - _pendingResult.PetBonus != 0)
                player.SetPower(player.CurrentPower + _pendingResult.PowerDelta - _pendingResult.PetBonus, isVFX, isSFX);
        }

        // Slime hút song song với orb bay vào player (bắt đầu lúc quái đầu tiên ngã). Cả hai đều cộng dồn vào CurrentPower nên thứ tự không ảnh hưởng tổng.
        private void StartPetKillReaction(CancellationToken ct)
        {
            if (_petReactionStarted) return;
            _petReactionStarted = true;

            int bonus = _pendingResult.PetBonus;
            if (player.Pet == null || bonus <= 0) return;

            var killedAt = _targetNode.Entities.OfType<EnemyEntity>().Select(e => e.transform.position).ToList();
            _petReactionTask = player.Pet.PlayKillReactionAsync(killedAt, () => player.SetPower(player.CurrentPower + bonus), ct);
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

            if (hitEvent != null && hitEvent.ShouldPlayGroundHitVfx(isDamagingHit, isKillingHit))
            {
                foreach (var enemy in enemies)
                {
                    if (enemy == null) continue;
                    PlayGroundHitVfxAsync(hitEvent, enemy.transform.position, hitEvent.GetHitVfxWorldScale(enemy.GetDisplayHeight())).Forget();
                }
            }

            if (isDamagingHit)
            {
                var comboIndex = _comboHitIndex++;
                await CombatHitFeel.PlayPlayerStrikeAsync(player, enemies, hitEvent, comboIndex, isKillingHit, ct);
            }

            if (hitEvent?.hitVfxPrefab != null)
            {
                foreach (var enemy in enemies)
                {
                    if(enemy == null) continue;
                    var targetPos = enemy.GetAttackTargetPosition();
                    enemy.PlayWeaponHitVfx(hitEvent.hitVfxPrefab, targetPos, hitEvent.GetHitVfxWorldScale(enemy.GetDisplayHeight()));
                }
            }
    
            if (isDamagingHit)
            {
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

        // Spawn ở world (không gắn quái): quái bị hất văng khi chết, VFX vẫn nằm tại chỗ chân lúc trúng.
        private async UniTaskVoid PlayGroundHitVfxAsync(AttackHitEvent hitEvent, Vector3 position, float worldScale)
        {
            var prefab = hitEvent.groundHitVfxPrefab;
            var ct = player != null ? player.GetCancellationTokenOnDestroy() : CancellationToken.None;
            if (hitEvent.groundHitVfxDelay > 0f
                && await UniTask.Delay(TimeSpan.FromSeconds(hitEvent.groundHitVfxDelay), cancellationToken: ct).SuppressCancellationThrow())
                return;

            if (ct.IsCancellationRequested) return;

            var instance = _groundHitVfxPool.Spawn(prefab, position, worldScale > 0f ? worldScale : 1f);
            if (instance == null) return;

            await UniTask.Delay(TimeSpan.FromSeconds(Mathf.Max(0.1f, hitEvent.groundHitVfxLifetime)), cancellationToken: ct)
                .SuppressCancellationThrow();
            _groundHitVfxPool.Release(instance);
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

                if (hit.Source?.hitVfxPrefab != null && hit.Attacker != null)
                    hit.Attacker.PlayWeaponHitVfx(hit.Source.hitVfxPrefab, player.GetCenterPosition());

                await CombatHitFeel.PlayEnemyStrikeAsync(player, enemies, knockbackSource, hit.Source, i, isFinalKillingHit, ct);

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

        // Node toàn quái đánh xa: cầm cung → mọi quái bắn; không cung → quái Range giữ đòn cận cũ, quái đánh xa khác vẫn bắn.
        private bool IsRangedLose()
        {
            bool hasBow = player.CurrentWeapon == WeaponType.Bow;
            return enemies.Count > 0 &&
                   enemies.All(e => e.IsRangedAttacker && (hasBow || e is not RangeEnemyEntity));
        }

        private async UniTask PlayRangedEnemyHitsAsync(CancellationToken ct)
        {
            var attackers = enemies.Where(e => e != null).ToList();
            var hitsDone = 0;

            async UniTask OnHitAsync(EnemyEntity source, CancellationToken hitCt)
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
                e.PlayRangedAttackAsync(player.transform.position, player.GetCenterPosition(), OnHitAsync, ct)));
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
                        hitEvent, enemy));
                }
            }

            if (raw.Count == 0 && !hasConfiguredHitEvents)
                raw.Add(new MergedEnemyHit(AttackHitEvent.DefaultDelay, null, null));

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
            StartPetKillReaction(ct);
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

    }
}
