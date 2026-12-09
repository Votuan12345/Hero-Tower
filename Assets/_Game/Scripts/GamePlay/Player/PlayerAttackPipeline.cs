using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Entities;
using HeroTower.Hero;
using HeroTower.Shared;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HeroTower.Player
{
    public sealed class PlayerAttackPipeline
    {
        private readonly PlayerSpineAnimator _spine;
        private readonly PlayerWeaponVFXController _weaponVfx;
        private readonly float _fallbackAttackDuration;
        private readonly PlayerCloneAttackController _clones;
        private bool _lastAttackWasA;

        public PlayerAttackPipeline(PlayerSpineAnimator spine, PlayerWeaponVFXController weaponVfx, float fallbackAttackDuration,
            PlayerCloneAttackController clones = null)
        {
            _spine = spine;
            _weaponVfx = weaponVfx;
            _fallbackAttackDuration = fallbackAttackDuration;
            _clones = clones;
        }

        public void ResetVariant() => _lastAttackWasA = false;

        public AttackVariant PeekNextVariant(AttackVariant? forcedVariant)
        {
            if (forcedVariant.HasValue)
                return forcedVariant.Value;

            return !_lastAttackWasA ? AttackVariant.A : AttackVariant.B;
        }

        public AttackVariant NextVariant(AttackVariant? forcedVariant)
        {
            var variant = PeekNextVariant(forcedVariant);

            if (!forcedVariant.HasValue)
                _lastAttackWasA = !_lastAttackWasA;

            return variant;
        }

        public async UniTask PlayAsync(
            WeaponDataSO weapon,
            CancellationToken ct,
            IReadOnlyList<Vector3> targetPositions,
            Vector3 nodePosition,
            ProjectileTrajectoryType arrowType,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit,
            AttackVariant? forcedVariant,
            AttackApproach approach = default)
        {
            var attackWeapon = WeaponTypeOf(weapon);
            var hitTasks = new List<UniTask>();

            if (_spine != null)
            {
                var variant = NextVariant(forcedVariant);

                var sequence = weapon?.GetAttackSequence(variant);
                bool hasSequenceData = sequence?.HasSteps == true;

                void OnStepStarted(WeaponAttackStep step, CancellationToken token)
                {
                    _weaponVfx.PlayAttackStepVFX(step, hasSequenceData, token);

                    ScheduleAttackStepAudio(step, token);
                    ScheduleWorldTargetVFX(step, nodePosition, _spine.transform, _weaponVfx?.BowVfxAnchor, token);
                }

                void OnStepEnded(WeaponAttackStep step) => _weaponVfx.DisableStepEndVFX(step);
                void OnMotionStarted(WeaponAttackStep step, CancellationToken token) => _weaponVfx.PlayAttackMotionVFX(step, token);

                if (attackWeapon == WeaponType.Bow)
                {
                    await PlayBowAttackAsync(
                        weapon, sequence, variant, targetPositions, nodePosition,
                        arrowType, onHit, hitTasks, ct,
                        OnStepStarted, OnStepEnded, OnMotionStarted, approach);
                }
                else
                {
                    void OnStepStartedMelee(WeaponAttackStep step, CancellationToken token)
                    {
                        OnStepStarted(step, token);
                        ScheduleAttackStepHits(step, attackWeapon, onHit, hitTasks, token);
                        ScheduleCloneAttack(step, targetPositions, nodePosition, attackWeapon, onHit, hitTasks, token);
                    }

                    var motionTarget = targetPositions != null && targetPositions.Count > 0 ? targetPositions[0] : nodePosition;
                    await _spine.PlayAttackAsync(weapon, variant, ct, OnStepStartedMelee, OnStepEnded, OnMotionStarted, motionTarget, approach);
                }
            }
            else
            {
                NextVariant(forcedVariant);
                ScheduleAttackHit(new AttackHitEvent(), attackWeapon, onHit, hitTasks, ct);
                await UniTask.Delay(TimeSpan.FromSeconds(_fallbackAttackDuration), cancellationToken: ct);
            }

            if (hitTasks.Count > 0)
                await UniTask.WhenAll(hitTasks);
        }

        public int CountUpcomingHitEvents(WeaponDataSO weapon, AttackVariant? forcedVariant)
        {
            if (_spine == null)
                return 1;

            var sequence = weapon?.GetAttackSequence(PeekNextVariant(forcedVariant));
            var isBow = WeaponTypeOf(weapon) == WeaponType.Bow;
            var count = CountHitEvents(sequence, isBow, CountArrowReleases);

            if (!isBow && sequence?.steps != null)
                foreach (var step in sequence.steps)
                    if (step?.cloneAttack != null)
                        count += CloneAttackPlanner.CountHits(CloneAttackPlanner.Build(step.cloneAttack, _spine.GetAnimationDuration));

            return count;
        }

        private void ScheduleCloneAttack(
            WeaponAttackStep step,
            IReadOnlyList<Vector3> targetPositions,
            Vector3 nodePosition,
            WeaponType weaponType,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit,
            List<UniTask> hitTasks,
            CancellationToken ct)
        {
            if (step?.cloneAttack == null) return;

            var plans = CloneAttackPlanner.Build(step.cloneAttack, _spine.GetAnimationDuration);
            foreach (var plan in plans)
            foreach (var hit in plan.Hits)
                ScheduleAttackHit(hit, weaponType, onHit, hitTasks, ct);

            var target = targetPositions != null && targetPositions.Count > 0 ? targetPositions[0] : nodePosition;
            _clones?.Play(plans, step.cloneAttack, target, ct);
        }

        public static int CountHitEvents(WeaponAttackSequence sequence, bool isBow, Func<string, int> countArrowReleases)
        {
            if (sequence?.steps == null)
                return 0;

            var count = 0;
            foreach (var step in sequence.steps)
            {
                if (step == null) continue;

                if (isBow)
                {
                    count += BowShotPlanner.CountStepHitSignals(step, countArrowReleases(step.animationName));
                    continue;
                }

                if (step.hitEvents == null) continue;

                foreach (var hitEvent in step.hitEvents)
                {
                    if (hitEvent == null || hitEvent.playTargetHurt)
                        count += BowShotPlanner.CountHitSignals(hitEvent);
                }
            }

            return count;
        }

        private static WeaponType WeaponTypeOf(WeaponDataSO weapon) => weapon?.weaponType ?? WeaponType.Unarmed;

        private async UniTask PlayBowAttackAsync(
            WeaponDataSO weapon,
            WeaponAttackSequence sequence,
            AttackVariant variant,
            IReadOnlyList<Vector3> targetPositions,
            Vector3 nodePosition,
            ProjectileTrajectoryType arrowType,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit,
            List<UniTask> hitTasks,
            CancellationToken ct,
            Action<WeaponAttackStep, CancellationToken> onStepStarted,
            Action<WeaponAttackStep> onStepEnded,
            Action<WeaponAttackStep, CancellationToken> onMotionStarted,
            AttackApproach approach)
        {
            var weaponType = WeaponTypeOf(weapon);
            var stepPlans = BowShotPlanner.BuildStepPlans(weapon, sequence, variant, targetPositions, nodePosition,
                CountArrowReleases);

            var durationReferencePosition = targetPositions != null && targetPositions.Count > 1
                ? nodePosition
                : targetPositions != null && targetPositions.Count > 0
                    ? targetPositions[0]
                    : nodePosition;

            void OnStepStartedForBow(WeaponAttackStep step, CancellationToken token)
            {
                onStepStarted(step, token);

                if (!BowShotPlanner.ResolveUsesProjectileFlightTiming(step))
                    ScheduleAttackStepHits(step, weaponType, onHit, hitTasks, token);
            }

            void OnArrowReleased(int stepIndex, bool isFinal, float duration, CancellationToken token)
            {
                if (stepIndex < 0 || stepIndex >= stepPlans.Count) return;

                var plan = stepPlans[stepIndex];
                var hitEvent = isFinal ? plan.FinalHitEvent : plan.HitEvent;
                if (!plan.UsesProjectileFlightTiming || hitEvent == null) return;

                hitTasks.Add(PlayBowHitAsync(duration, hitEvent, weaponType, onHit, token));
            }

            void OnRelease(WeaponAttackStep step, bool isFinal, CancellationToken token) =>
                _weaponVfx.PlayReleaseVFX(step, isFinal, token);

            await _spine.PlayBowAttackAsync(
                weapon, variant, stepPlans, durationReferencePosition, arrowType, ct,
                OnStepStartedForBow, onStepEnded, onMotionStarted, OnArrowReleased, OnRelease, approach);
        }

        private int CountArrowReleases(string animName) =>
            _spine != null ? _spine.CountAnimationEvents(animName, _spine.ReleaseEventName) : 0;

        private static void ScheduleAttackStepHits(
            WeaponAttackStep step,
            WeaponType weaponType,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit,
            List<UniTask> hitTasks,
            CancellationToken ct)
        {
            if (hitTasks == null)
                return;

            if (step?.hitEvents == null || step.hitEvents.Count == 0)
                return;

            foreach (var hitEvent in step.hitEvents)
                ScheduleAttackHit(hitEvent, weaponType, onHit, hitTasks, ct);
        }

        private static void ScheduleAttackHit(
            AttackHitEvent hitEvent,
            WeaponType weaponType,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit,
            List<UniTask> hitTasks,
            CancellationToken ct)
        {
            if (hitTasks == null)
                return;

            hitTasks.Add(PlayAttackHitAsync(hitEvent ?? new AttackHitEvent(), weaponType, onHit, ct));
        }

        private static void ScheduleAttackStepAudio(WeaponAttackStep step, CancellationToken ct)
        {
            if (step?.audioEvents == null || step.audioEvents.Count == 0)
                return;

            foreach (var audioEvent in step.audioEvents)
                PlayAttackStepAudioAsync(audioEvent, ct).Forget();
        }

        private static void ScheduleWorldTargetVFX(WeaponAttackStep step, Vector3 anchorWorldPosition, Transform caster, Transform bowAnchor,
            CancellationToken ct)
        {
            if (step?.worldTargetVfxEvents == null || step.worldTargetVfxEvents.Count == 0)
                return;

            foreach (var vfxEvent in step.worldTargetVfxEvents)
                PlayWorldTargetVFXAsync(vfxEvent, anchorWorldPosition, caster, bowAnchor, ct).Forget();
        }

        private static async UniTaskVoid PlayWorldTargetVFXAsync(WeaponAttackWorldVFXEvent vfxEvent, Vector3 anchorWorldPosition, Transform caster,
            Transform bowAnchor, CancellationToken ct)
        {
            if (vfxEvent?.vfxPrefab == null)
                return;

            try
            {
                if (vfxEvent.delay > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(vfxEvent.delay), cancellationToken: ct);

                ct.ThrowIfCancellationRequested();

                bool travel = vfxEvent.travelFromCaster && caster != null;
                var target = anchorWorldPosition + vfxEvent.worldOffset;
                var from = travel && vfxEvent.travelFromBowAnchor && bowAnchor != null
                    ? bowAnchor.position
                    : WorldVfxTravel.SpawnPosition(anchorWorldPosition, travel ? caster.position : anchorWorldPosition, vfxEvent.worldOffset, travel);

                var rotation = Quaternion.Euler(vfxEvent.localRotation);
                if (travel && vfxEvent.alignToTravel)
                    rotation = Quaternion.Euler(0f, 0f, WorldVfxTravel.HeadingDegrees(from, target)) * rotation;

                var instance = Object.Instantiate(vfxEvent.vfxPrefab, from, rotation, null);
                instance.transform.localScale = vfxEvent.localScale;

                if (travel)
                    await TravelAsync(instance, from, target, vfxEvent.travelDuration, ct);

                float remaining = vfxEvent.autoDestroyAfter - (travel ? vfxEvent.travelDuration : 0f);
                if (vfxEvent.autoDestroyAfter > 0f)
                {
                    if (remaining > 0f)
                        await UniTask.Delay(TimeSpan.FromSeconds(remaining), cancellationToken: CancellationToken.None);
                    if (instance != null)
                        Object.Destroy(instance);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        private static async UniTask TravelAsync(GameObject instance, Vector3 from, Vector3 to, float duration, CancellationToken ct)
        {
            float elapsed = 0f;
            while (instance != null && elapsed < duration)
            {
                if (ct.IsCancellationRequested)
                {
                    Object.Destroy(instance);
                    throw new OperationCanceledException(ct);
                }

                elapsed += Time.deltaTime;
                instance.transform.position = WorldVfxTravel.Evaluate(from, to, elapsed / duration);
                await UniTask.Yield(PlayerLoopTiming.Update);
            }
        }

        private static async UniTaskVoid PlayAttackStepAudioAsync(WeaponAttackAudioEvent audioEvent, CancellationToken ct)
        {
            if (audioEvent?.clip == null)
                return;

            try
            {
                if (audioEvent.delay > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(audioEvent.delay), cancellationToken: ct);

                ct.ThrowIfCancellationRequested();
                AudioManager.Instance?.PlaySFX(audioEvent.clip);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private static async UniTask PlayAttackHitAsync(
            AttackHitEvent hitEvent,
            WeaponType weaponType,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit,
            CancellationToken ct)
        {
            var delay = Mathf.Max(0f, hitEvent?.delay ?? AttackHitEvent.DefaultDelay);
            if (delay > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: ct);

            if (hitEvent?.hitSfxOverride != null)
                AudioManager.Instance?.PlaySFX(hitEvent.hitSfxOverride);
            else
                AudioManager.Instance?.PlayPlayerAttack(weaponType);

            ct.ThrowIfCancellationRequested();

            if (onHit != null)
                await onHit(hitEvent, ct);
        }

        private static async UniTask PlayBowHitAsync(
            float flightDuration,
            AttackHitEvent hitEvent,
            WeaponType weaponType,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit,
            CancellationToken ct)
        {
            var offset = hitEvent?.delay ?? 0f;

            var wait = Mathf.Max(0f, flightDuration + offset);

            if (wait > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(wait), cancellationToken: ct);

            ct.ThrowIfCancellationRequested();

            if (hitEvent?.hitSfxOverride != null)
                AudioManager.Instance?.PlaySFX(hitEvent.hitSfxOverride);
            else
                AudioManager.Instance?.PlayPlayerAttack(weaponType);

            if (onHit != null)
                await onHit(hitEvent ?? new AttackHitEvent(), ct);
        }
    }
}
