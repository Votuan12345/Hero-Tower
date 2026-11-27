using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Gameplay;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Player
{
    internal static class CombatHitFeel
    {
        // Đòn gây sát thương của player: hitstop → shake → rung → knockback / văng khi chết.
        public static async UniTask<CombatFeelPreset> PlayPlayerStrikeAsync(
            PlayerController player,
            IReadOnlyList<EnemyEntity> targets,
            AttackHitEvent hitEvent,
            int comboIndex,
            bool isKillingHit,
            CancellationToken ct)
        {
            var feelType = hitEvent?.feelType ?? CombatFeelSequenceType.Combo;
            var preset = player.PlayerAttackFeelDatabase?.GetPreset(feelType, comboIndex, isKillingHit);

            if (preset != null && preset.hitStopDuration > 0f)
                await PlayHitStopAsync(player, targets, preset.hitStopDuration, ct);

            if (preset != null && preset.shakeType != CameraShakeType.None)
                EventBus<CameraShakeRequestedEvent>.Raise(new CameraShakeRequestedEvent { Type = preset.shakeType });

            EventBus<VibrationRequestedEvent>.Raise(new VibrationRequestedEvent
            {
                Type = VibrationType.Light
            });

            var playerPos = player.transform.position;
            var deathLaunch = isKillingHit ? AttackHitEvent.ResolveDeathLaunch(hitEvent, preset) : null;
            foreach (var target in targets)
            {
                if (target == null) continue;
                if (isKillingHit && target.TryPlayDeathLaunch(playerPos, deathLaunch)) continue;
                target.PlayKnockback(playerPos, preset?.knockbackDistance ?? -1f, preset?.knockbackDuration ?? -1f);
            }

            return preset;
        }

        // Đòn quái trúng player: knockback → hitstop → shake.
        public static async UniTask<CombatFeelPreset> PlayEnemyStrikeAsync(
            PlayerController player,
            IReadOnlyList<EnemyEntity> attackers,
            Vector3 knockbackSource,
            AttackHitEvent hitEvent,
            int hitIndex,
            bool isFinalHit,
            CancellationToken ct)
        {
            var feelType = hitEvent?.feelType ?? CombatFeelSequenceType.Combo;
            var preset = player.EnemyAttackFeelDatabase?.GetPreset(feelType, hitIndex, isFinalHit);

            player.PlayKnockback(knockbackSource, preset?.knockbackDistance ?? -1f, preset?.knockbackDuration ?? -1f);

            if (preset != null && preset.hitStopDuration > 0f)
                await PlayHitStopAsync(player, attackers, preset.hitStopDuration, ct);

            if (preset != null && preset.shakeType != CameraShakeType.None)
                EventBus<CameraShakeRequestedEvent>.Raise(new CameraShakeRequestedEvent { Type = preset.shakeType });

            return preset;
        }

        public static async UniTask PlayHitStopAsync(
            PlayerController player,
            IReadOnlyList<EnemyEntity> enemies,
            float duration,
            CancellationToken ct)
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
