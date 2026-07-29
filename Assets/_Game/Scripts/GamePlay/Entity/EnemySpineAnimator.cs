using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Entities
{
    public class EnemySpineAnimator : MonoBehaviour
    {
        [SerializeField] protected SkeletonAnimation mainSkeleton;
        [SerializeField] protected SkeletonAnimation dieSkeleton; 
        
        protected const float DieFadeDelay = 0.1f;
        protected const float FadeDieDuration = 0.15f;
        
        protected const string AnimIdle  = "idle";
        protected const string AnimFight = "fight";
        protected const string AnimHurt  = "hurt";
        protected const string AnimDie   = "die";
        
        private int _flashVersion;
        private bool _hasFlashRestoreColor;
        private Color _flashRestoreColor;
        private SkeletonAnimation _flashRestoreTarget;
        
        // ─── Lifecycle ───────────────────────────────────────────────────────────
        public virtual void Init()
        {
            ResetToIdle();
        }

        // ─── Public API ──────────────────────────────────────────────────────────
        public virtual void PlayIdle()
        {
            mainSkeleton.AnimationState.SetAnimation(0, AnimIdle, loop: true);
        }

        public UniTask PlayAttackAsync(CancellationToken ct)
            => PlayOneShotAsync(mainSkeleton, AnimFight, ct);

        public UniTask PlayHurtAsync(CancellationToken ct, bool returnToIdle = true)
            => PlayOneShotAsync(mainSkeleton, AnimHurt, ct, returnToIdle);

        public async UniTask PlayHitFlashAsync(Color flashColor, float duration, CancellationToken ct)
        {
            var target = GetHitFlashTarget();
            var skeleton = target?.Skeleton;
            if (skeleton == null)
                return;

            var version = ++_flashVersion;
            RestoreHitFlashColor();

            if (!_hasFlashRestoreColor)
            {
                _flashRestoreColor = GetSkeletonColor(skeleton);
                _hasFlashRestoreColor = true;
                _flashRestoreTarget = target;
            }

            SetSkeletonColor(skeleton, flashColor);

            try
            {
                if (duration > 0f)
                    await UniTask.Delay(System.TimeSpan.FromSeconds(duration), cancellationToken: ct);
            }
            catch (System.OperationCanceledException) { }
            finally
            {
                if (_flashVersion == version)
                    RestoreHitFlashColor();
            }
        }

        public virtual async UniTask PlayDieAsync(CancellationToken ct, System.Func<UniTask> onFallen = null)
        {
            SkeletonAnimation fadeTarget;
            
            SetTimeScale(1.5f);
            if (dieSkeleton != null)
            {
                mainSkeleton.gameObject.SetActive(false);
                ResetSkeletonForReuse(dieSkeleton);
                dieSkeleton.gameObject.SetActive(true);
                fadeTarget = dieSkeleton;
                await PlayOneShotAsync(dieSkeleton, AnimDie, ct);
            }
            else
            {
                fadeTarget = mainSkeleton;
                await PlayOneShotAsync(mainSkeleton, AnimDie, ct);
            }
            
            ResetTimeScale();
            ResetHitFlash();

            if (onFallen != null)
                await onFallen();
            
            await UniTask.Delay(
                System.TimeSpan.FromSeconds(DieFadeDelay),
                cancellationToken: ct); 
            
            await FadeSkeletonAlphaAsync(
                fadeTarget,
                targetAlpha: 0f,
                duration: FadeDieDuration,
                ct);
        }

        
        protected UniTask PlayOneShotAsync(string animName, CancellationToken ct)
            => PlayOneShotAsync(mainSkeleton, animName, ct);
        
        // ─── Internal ────────────────────────────────────────────────────────────
        protected static async UniTask PlayOneShotAsync(SkeletonAnimation skeleton,
            string animName, CancellationToken ct, bool returnToIdle = true)
        {
            if (skeleton == null || skeleton.AnimationState == null || skeleton.Skeleton?.Data == null)
                return;
            
            var anim = skeleton.Skeleton.Data.FindAnimation(animName);
            if (anim == null)
            {
                GameLogger.LogWarning($"Animation not found: {animName}");
                return;
            }
            
            var tcs = new UniTaskCompletionSource();
            
            var trackEntry = skeleton.AnimationState.SetAnimation(0, animName, loop: false);
            trackEntry.Complete  += _ => tcs.TrySetResult();
            trackEntry.Interrupt += _ => tcs.TrySetResult();
            trackEntry.End       += _ => tcs.TrySetResult();

            try
            {
                // Fallback timeout: avoid hard-lock if Spine event callback is missed.
                var timeoutSec = Mathf.Max(0.1f, anim.Duration + 0.35f);
                var timeoutTask = UniTask.Delay(
                    System.TimeSpan.FromSeconds(timeoutSec),
                    cancellationToken: ct);
                var completed = await UniTask.WhenAny(
                    tcs.Task.AttachExternalCancellation(ct),
                    timeoutTask);
                if (completed != 0)
                    GameLogger.LogWarning($"[EnemySpineAnimator] Timeout waiting '{animName}' on {skeleton.name}");
            }
            catch (System.OperationCanceledException)
            {
                throw;
            }

            if (returnToIdle && animName != AnimDie)
            {
                skeleton.AnimationState.AddAnimation(0, AnimIdle, loop: true, delay: 0f);
            }
        }

        protected virtual void SetupBeforeIdleAnimation()
        {
            if (!mainSkeleton.gameObject.activeSelf)
            {
                mainSkeleton.gameObject.SetActive(true);
            }
        }

        protected static Color GetSkeletonColor(Skeleton skeleton)
            => new(skeleton.R, skeleton.G, skeleton.B, skeleton.A);

        public static void SetSkeletonColor(Skeleton skeleton, Color color)
        {
            skeleton.R = color.r;
            skeleton.G = color.g;
            skeleton.B = color.b;
            skeleton.A = color.a;
        }

        protected void ResetHitFlash()
        {
            _flashVersion++;
            RestoreHitFlashColor();
        }
        
        protected void ResetTimeScale()
        {
            SetTimeScale(1f);
        }

        private SkeletonAnimation GetHitFlashTarget()
        {
            if (dieSkeleton != null && dieSkeleton.gameObject.activeInHierarchy)
                return dieSkeleton;

            return mainSkeleton;
        }

        private void RestoreHitFlashColor()
        {
            if (_hasFlashRestoreColor && _flashRestoreTarget?.Skeleton != null)
                SetSkeletonColor(_flashRestoreTarget.Skeleton, _flashRestoreColor);

            _hasFlashRestoreColor = false;
            _flashRestoreTarget = null;
        }

        protected static void SetSkeletonAlpha(SkeletonAnimation skeletonAnimation, float alpha)
        {
            if (skeletonAnimation?.Skeleton == null)
                return;

            var skeleton = skeletonAnimation.Skeleton;
            skeleton.A = alpha;
        }
        
        public virtual void SetTimeScale(float scale)
        {
            if (mainSkeleton != null) mainSkeleton.timeScale = scale;
            if (dieSkeleton != null) dieSkeleton.timeScale = scale;
        }

        protected static async UniTask FadeSkeletonAlphaAsync(
            SkeletonAnimation skeletonAnimation,
            float targetAlpha,
            float duration,
            CancellationToken ct)
        {
            if (skeletonAnimation?.Skeleton == null)
                return;

            var skeleton = skeletonAnimation.Skeleton;

            float startAlpha = skeleton.A;

            if (duration <= 0f)
            {
                skeleton.A = targetAlpha;
                return;
            }

            float elapsed = 0f;

            while (elapsed < duration)
            {
                ct.ThrowIfCancellationRequested();

                elapsed += Time.deltaTime;

                float t = Mathf.Clamp01(elapsed / duration);
                skeleton.A = Mathf.Lerp(startAlpha, targetAlpha, t);

                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }

            skeleton.A = targetAlpha;
        }

        public virtual void ResetToIdle()
        {
            ResetHitFlash();
            ResetSkeletonForReuse(mainSkeleton);
            ResetTimeScale();
            
            if (dieSkeleton != null)
            {
                ResetSkeletonForReuse(dieSkeleton);
                dieSkeleton.gameObject.SetActive(false);
            }

            mainSkeleton.gameObject.SetActive(true);

            PlayIdle();
        }

        private static void ResetSkeletonForReuse(SkeletonAnimation skeletonAnimation)
        {
            if (skeletonAnimation == null)
                return;

            skeletonAnimation.AnimationState?.ClearTracks();

            if (skeletonAnimation.Skeleton != null)
            {
                skeletonAnimation.Skeleton.SetToSetupPose();
            }

            SetSkeletonAlpha(skeletonAnimation, 1f);
            skeletonAnimation.Update(0f);
        }
    }
}
