using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Spine;
using Spine.Unity;
using UnityEngine;
using AnimationState = Spine.AnimationState;

namespace Game.Core
{
    public sealed class SpineHitFlashState
    {
        internal int Version;
        internal bool HasRestoreColor;
        internal Color RestoreColor;
        internal Skeleton RestoreTarget;
    }

    public static class SpineAnimationUtility
    {
        // ─────────────────────────────────────────────────────────────────────
        // Animation
        // ─────────────────────────────────────────────────────────────────────

        public static UniTask PlayOneShotAsync(
            SkeletonAnimation skeleton,
            string animName,
            CancellationToken ct,
            string nextAnimation = null,
            bool loopNextAnimation = true)
        {
            if (skeleton == null)
                return UniTask.CompletedTask;

            return PlayOneShotAsync(
                skeleton.Skeleton,
                skeleton.AnimationState,
                skeleton.name,
                animName,
                ct,
                nextAnimation,
                loopNextAnimation);
        }

        public static UniTask PlayOneShotAsync(
            SkeletonGraphic skeleton,
            string animName,
            CancellationToken ct,
            string nextAnimation = null,
            bool loopNextAnimation = true)
        {
            if (skeleton == null)
                return UniTask.CompletedTask;

            return PlayOneShotAsync(
                skeleton.Skeleton,
                skeleton.AnimationState,
                skeleton.name,
                animName,
                ct,
                nextAnimation,
                loopNextAnimation);
        }

        private static async UniTask PlayOneShotAsync(
            Skeleton skeleton,
            AnimationState animationState,
            string objectName,
            string animName,
            CancellationToken ct,
            string nextAnimation,
            bool loopNextAnimation)
        {
            if (skeleton == null || animationState == null || skeleton.Data == null)
                return;

            var anim = skeleton.Data.FindAnimation(animName);

            if (anim == null)
            {
#if UNITY_EDITOR
                Debug.LogWarning(
                    $"[SpineAnimationUtility] Animation not found: {animName}");
#endif
                return;
            }

            var tcs = new UniTaskCompletionSource();

            var trackEntry = animationState.SetAnimation(
                0,
                animName,
                loop: false);

            trackEntry.Complete += _ => tcs.TrySetResult();
            trackEntry.Interrupt += _ => tcs.TrySetResult();
            trackEntry.End += _ => tcs.TrySetResult();

            var timeoutSec = Mathf.Max(
                0.1f,
                anim.Duration + 0.35f);

            var timeoutTask = UniTask.Delay(
                TimeSpan.FromSeconds(timeoutSec),
                cancellationToken: ct);

            var completed = await UniTask.WhenAny(
                tcs.Task.AttachExternalCancellation(ct),
                timeoutTask);

            if (completed != 0)
            {
#if UNITY_EDITOR
                Debug.LogWarning(
                    $"[SpineAnimationUtility] Timeout waiting '{animName}' on {objectName}");
#endif
            }

            if (!string.IsNullOrWhiteSpace(nextAnimation))
            {
                animationState.AddAnimation(
                    0,
                    nextAnimation,
                    loop: loopNextAnimation,
                    delay: 0f);
            }
        }

        public static void TryPlayLoop(
            SkeletonAnimation skeleton,
            string animName)
        {
            if (skeleton == null)
                return;

            TryPlayLoop(
                skeleton.Skeleton,
                skeleton.AnimationState,
                animName);
        }

        public static void TryPlayLoop(
            SkeletonGraphic skeleton,
            string animName)
        {
            if (skeleton == null)
                return;

            TryPlayLoop(
                skeleton.Skeleton,
                skeleton.AnimationState,
                animName);
        }

        private static void TryPlayLoop(
            Skeleton skeleton,
            AnimationState animationState,
            string animName)
        {
            if (skeleton == null ||
                animationState == null ||
                skeleton.Data == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(animName))
            {
#if UNITY_EDITOR
                Debug.LogWarning(
                    "[SpineAnimationUtility] Animation name is empty.");
#endif
                return;
            }

            if (skeleton.Data.FindAnimation(animName) == null)
            {
#if UNITY_EDITOR
                Debug.LogWarning(
                    $"[SpineAnimationUtility] Animation not found: {animName}");
#endif
                return;
            }

            animationState.SetAnimation(
                0,
                animName,
                loop: true);
        }

        public static bool HasAnimation(
            SkeletonAnimation skeleton,
            string animName)
        {
            return skeleton != null &&
                   HasAnimation(skeleton.Skeleton, animName);
        }

        public static bool HasAnimation(
            SkeletonGraphic skeleton,
            string animName)
        {
            return skeleton != null &&
                   HasAnimation(skeleton.Skeleton, animName);
        }

        private static bool HasAnimation(
            Skeleton skeleton,
            string animName)
        {
            return skeleton != null &&
                   skeleton.Data != null &&
                   !string.IsNullOrWhiteSpace(animName) &&
                   skeleton.Data.FindAnimation(animName) != null;
        }

        // ─────────────────────────────────────────────────────────────────────
        // Reset
        // ─────────────────────────────────────────────────────────────────────

        public static void ResetForReuse(
            SkeletonAnimation skeleton)
        {
            if (skeleton == null)
                return;

            ResetForReuse(
                skeleton.Skeleton,
                skeleton.AnimationState);

            skeleton.Update(0f);
        }

        public static void ResetForReuse(
            SkeletonGraphic skeleton)
        {
            if (skeleton == null)
                return;

            ResetForReuse(
                skeleton.Skeleton,
                skeleton.AnimationState);

            skeleton.Update(0f);
        }

        private static void ResetForReuse(
            Skeleton skeleton,
            AnimationState animationState)
        {
            if (skeleton == null)
                return;

            animationState?.ClearTracks();
            skeleton.SetToSetupPose();

            skeleton.A = 1f;
        }

        // ─────────────────────────────────────────────────────────────────────
        // Alpha
        // ─────────────────────────────────────────────────────────────────────

        public static void SetAlpha(
            SkeletonAnimation skeleton,
            float alpha)
        {
            if (skeleton?.Skeleton == null)
                return;

            skeleton.Skeleton.A = alpha;
        }

        public static void SetAlpha(
            SkeletonGraphic skeleton,
            float alpha)
        {
            if (skeleton?.Skeleton == null)
                return;

            skeleton.Skeleton.A = alpha;
        }

        public static void SetAlpha(
            Skeleton skeleton,
            float alpha)
        {
            if (skeleton == null)
                return;

            skeleton.A = alpha;
        }

        // ─────────────────────────────────────────────────────────────────────
        // Color
        // ─────────────────────────────────────────────────────────────────────

        public static Color GetColor(
            Skeleton skeleton)
        {
            return new Color(
                skeleton.R,
                skeleton.G,
                skeleton.B,
                skeleton.A);
        }

        public static void SetColor(
            Skeleton skeleton,
            Color color)
        {
            if (skeleton == null)
                return;

            skeleton.R = color.r;
            skeleton.G = color.g;
            skeleton.B = color.b;
            skeleton.A = color.a;
        }

        // ─────────────────────────────────────────────────────────────────────
        // Hit Flash
        // ─────────────────────────────────────────────────────────────────────

        public static UniTask PlayHitFlashAsync(
            SpineHitFlashState state,
            SkeletonAnimation target,
            Color flashColor,
            float duration,
            CancellationToken ct)
        {
            return PlayHitFlashAsync(
                state,
                target?.Skeleton,
                flashColor,
                duration,
                ct);
        }

        public static UniTask PlayHitFlashAsync(
            SpineHitFlashState state,
            SkeletonGraphic target,
            Color flashColor,
            float duration,
            CancellationToken ct)
        {
            return PlayHitFlashAsync(
                state,
                target?.Skeleton,
                flashColor,
                duration,
                ct);
        }

        private static async UniTask PlayHitFlashAsync(
            SpineHitFlashState state,
            Skeleton target,
            Color flashColor,
            float duration,
            CancellationToken ct)
        {
            if (state == null || target == null)
                return;

            var version = ++state.Version;

            RestoreHitFlashColor(state);

            if (!state.HasRestoreColor)
            {
                state.RestoreColor = GetColor(target);
                state.HasRestoreColor = true;
                state.RestoreTarget = target;
            }

            SetColor(target, flashColor);

            try
            {
                if (duration > 0f)
                {
                    await UniTask.Delay(
                        TimeSpan.FromSeconds(duration),
                        cancellationToken: ct);
                }
            }
            catch (OperationCanceledException)
            {
                // Flash cancellation should not break the caller's flow.
            }
            finally
            {
                if (state.Version == version)
                    RestoreHitFlashColor(state);
            }
        }

        public static void RestoreHitFlashColor(
            SpineHitFlashState state)
        {
            if (state == null)
                return;

            if (state.HasRestoreColor &&
                state.RestoreTarget != null)
            {
                SetColor(
                    state.RestoreTarget,
                    state.RestoreColor);
            }

            state.HasRestoreColor = false;
            state.RestoreTarget = null;
        }

        public static void ResetHitFlash(
            SpineHitFlashState state)
        {
            if (state == null)
                return;

            state.Version++;
            RestoreHitFlashColor(state);
        }
    }
}