using System;
using System.Collections.Generic;
using HeroTower.Entities;
using UnityEngine;

namespace HeroTower.Player
{
    public readonly struct ArrowShotTarget
    {
        public readonly Vector3 Position;
        public readonly float DurationMultiplier;
        public readonly bool TriggersHit;
        public readonly float LateralOffset;

        public ArrowShotTarget(Vector3 position, float durationMultiplier, bool triggersHit, float lateralOffset = 0f)
        {
            Position = position;
            DurationMultiplier = durationMultiplier;
            TriggersHit = triggersHit;
            LateralOffset = lateralOffset;
        }
    }
    
    public readonly struct BowStepShotPlan
    {
        public readonly AttackHitEvent HitEvent;
        public readonly IReadOnlyList<ArrowShotTarget> Shots;
        public readonly bool UsesProjectileFlightTiming;
        public readonly ArrowProjectile FlyArrowPrefab;
        public readonly ArrowIconTranform IdleArrowTransform;
        public readonly ArrowIconTranform FlyArrowTransform;
        public readonly bool AimEnabled;
        public readonly Vector3 AimPosition;
        /// <summary>Co gia tri = ngam co dinh theo goc nay (do), khong theo target.</summary>
        public readonly float? FixedAimAngle;

        public bool HasHit => HitEvent != null;

        public BowStepShotPlan(
            AttackHitEvent hitEvent,
            IReadOnlyList<ArrowShotTarget> shots,
            bool usesProjectileFlightTiming,
            ArrowProjectile flyArrowPrefab,
            ArrowIconTranform idleArrowTransform,
            ArrowIconTranform flyArrowTransform,
            bool aimEnabled,
            Vector3 aimPosition,
            float? fixedAimAngle)
        {
            HitEvent = hitEvent;
            Shots = shots;
            UsesProjectileFlightTiming = usesProjectileFlightTiming;
            FlyArrowPrefab = flyArrowPrefab;
            IdleArrowTransform = idleArrowTransform;
            FlyArrowTransform = flyArrowTransform;
            AimEnabled = aimEnabled;
            AimPosition = aimPosition;
            FixedAimAngle = fixedAimAngle;
        }
    }

    public static class BowShotPlanner
    {
        private const float DefaultLateralSpacing = 0.35f;

        public static IReadOnlyList<ArrowShotTarget> BuildTargets(
            AttackHitEvent hitEvent,
            IReadOnlyList<Vector3> targetPositions,
            Vector3 nodePosition)
        {
            var mode = hitEvent?.shotMode ?? BowShotMode.Single;

            if (mode == BowShotMode.GroupPerEnemy && targetPositions != null && targetPositions.Count > 1)
                return BuildGroupPerEnemy(hitEvent, targetPositions);

            if (mode == BowShotMode.ConvergingVolley)
                return BuildConvergingVolley(hitEvent, targetPositions, nodePosition);

            return BuildSingle(targetPositions, nodePosition);
        }
        
        public static IReadOnlyList<BowStepShotPlan> BuildStepPlans(
            WeaponDataSO weaponData,
            WeaponAttackSequence sequence,
            AttackVariant variant,
            IReadOnlyList<Vector3> targetPositions,
            Vector3 nodePosition)
        {
            if (sequence?.steps == null || sequence.steps.Count == 0)
                return Array.Empty<BowStepShotPlan>();

            var sequenceFlyArrowPrefab = weaponData?.GetFlyArrowPrefab(variant);
            var aimPosition = ResolveGroupAnchorPosition(targetPositions, nodePosition);
            var plans = new BowStepShotPlan[sequence.steps.Count];

            for (var i = 0; i < sequence.steps.Count; i++)
            {
                var step = sequence.steps[i];
                var hitEvent = FindStepHitEvent(step);
                var shots = BuildTargets(hitEvent, targetPositions, nodePosition);

                var usesProjectileFlightTiming = ResolveUsesProjectileFlightTiming(step, sequence);
                var flyArrowPrefab = step?.flyArrowPrefabOverride != null
                    ? step.flyArrowPrefabOverride
                    : sequenceFlyArrowPrefab;
                var idleArrowTransform = step?.overrideArrowTransform == true && step.idleArrowTransformOverride != null
                    ? step.idleArrowTransformOverride
                    : weaponData?.idleArrowTransform;

                var flyArrowTransform = step?.overrideArrowTransform == true && step.flyArrowTransformOverride != null
                    ? step.flyArrowTransformOverride
                    : weaponData?.flyArrowTransform;

                plans[i] = new BowStepShotPlan(
                    hitEvent, shots, usesProjectileFlightTiming, flyArrowPrefab, idleArrowTransform, flyArrowTransform,
                    aimEnabled: step != null && !step.disableAim, aimPosition,
                    fixedAimAngle: step != null && step.disableAim && step.fixedAim ? step.fixedAimAngle : null);
            }

            return plans;
        }

        /// <summary>1 target = chinh target do; nhieu target = vi tri node (diem neo ca nhom).</summary>
        public static Vector3 ResolveGroupAnchorPosition(IReadOnlyList<Vector3> targetPositions, Vector3 nodePosition)
        {
            if (targetPositions == null || targetPositions.Count == 0) return nodePosition;
            return targetPositions.Count > 1 ? nodePosition : targetPositions[0];
        }

        public static bool ResolveUsesProjectileFlightTiming(
            WeaponAttackStep step,
            WeaponAttackSequence sequence)
        {
            return step != null && step.overrideProjectileFlightTiming
                ? step.projectileFlightTiming
                : (sequence?.usesProjectileFlightTiming ?? true);
        }

        private static AttackHitEvent FindStepHitEvent(WeaponAttackStep step)
        {
            if (step?.hitEvents == null) return null;

            foreach (var hitEvent in step.hitEvents)
            {
                if (hitEvent != null && hitEvent.playTargetHurt)
                    return hitEvent;
            }

            return null;
        }

        public static int CountHitSignals(AttackHitEvent hitEvent)
        {
            return hitEvent?.shotMode == BowShotMode.ConvergingVolley
                ? Mathf.Max(1, hitEvent.multiShotCount)
                : 1;
        }

        private static IReadOnlyList<ArrowShotTarget> BuildSingle(IReadOnlyList<Vector3> targetPositions, Vector3 nodePosition)
        {
            var position = targetPositions != null && targetPositions.Count > 0
                ? targetPositions[0]
                : nodePosition;

            return new[] { new ArrowShotTarget(position, 1f, triggersHit: true) };
        }

        private static IReadOnlyList<ArrowShotTarget> BuildGroupPerEnemy(AttackHitEvent hitEvent, IReadOnlyList<Vector3> targetPositions)
        {
            var spacing = hitEvent?.multiShotLateralSpacing ?? DefaultLateralSpacing;
            var offsets = BuildSymmetricOffsets(targetPositions.Count, spacing);

            var result = new ArrowShotTarget[targetPositions.Count];
            for (var i = 0; i < targetPositions.Count; i++)
            {
                bool isLast = i == targetPositions.Count - 1;
                result[i] = new ArrowShotTarget(targetPositions[i], 1f, triggersHit: isLast, offsets[i]);
            }
            return result;
        }

        private static IReadOnlyList<ArrowShotTarget> BuildConvergingVolley(
            AttackHitEvent hitEvent,
            IReadOnlyList<Vector3> targetPositions,
            Vector3 nodePosition)
        {
            var targetPosition = targetPositions != null && targetPositions.Count > 1
                ? nodePosition
                : targetPositions != null && targetPositions.Count > 0
                    ? targetPositions[0]
                    : nodePosition;

            var count = Mathf.Max(1, hitEvent?.multiShotCount ?? 1);
            var spread = Mathf.Clamp01(hitEvent?.multiShotDurationSpread ?? 0f);
            var spacing = hitEvent?.multiShotLateralSpacing ?? DefaultLateralSpacing;
            var offsets = BuildSymmetricOffsets(count, spacing);

            var result = new ArrowShotTarget[count];
            for (var i = 0; i < count; i++)
            {
                bool isLast = i == count - 1;

                var multiplier = isLast ? 1f : UnityEngine.Random.Range(1f - spread, 1f);
                result[i] = new ArrowShotTarget(targetPosition, multiplier, triggersHit: true, offsets[i]);
            }
            return result;
        }

        private static float[] BuildSymmetricOffsets(int count, float spacing)
        {
            var offsets = new float[count];
            if (count <= 1 || spacing <= 0f)
                return offsets;

            var start = -(count - 1) * 0.5f * spacing;
            for (var i = 0; i < count; i++)
                offsets[i] = start + i * spacing;

            return offsets;
        }
    }
}