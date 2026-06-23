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
        
        [SerializeField] protected List<GameObject> disableObjectsWhenDead;
        
        protected const float PostDieDelay = 0.25f;
        
        protected const string AnimIdle  = "idle";
        protected const string AnimFight = "fight";
        protected const string AnimHurt  = "hurt";
        protected const string AnimDie   = "die";
        
        private int _flashVersion;
        private bool _hasFlashRestoreColor;
        private Color _flashRestoreColor;
        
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
            var skeleton = mainSkeleton?.Skeleton;
            if (skeleton == null)
                return;

            var version = ++_flashVersion;
            if (!_hasFlashRestoreColor)
            {
                _flashRestoreColor = GetSkeletonColor(skeleton);
                _hasFlashRestoreColor = true;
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
                if (_flashVersion == version && mainSkeleton?.Skeleton != null)
                {
                    SetSkeletonColor(mainSkeleton.Skeleton, _flashRestoreColor);
                    _hasFlashRestoreColor = false;
                }
            }
        }

        public virtual async UniTask PlayDieAsync(CancellationToken ct)
        {
            ShowDisableObjectsWhenDead(false);
              
            if (dieSkeleton != null)
            {
                mainSkeleton.gameObject.SetActive(false);
                dieSkeleton.gameObject.SetActive(true);
                await PlayOneShotAsync(dieSkeleton, AnimDie, ct);
            }
            else
            {
                await PlayOneShotAsync(mainSkeleton, AnimDie, ct);
            }
            
            await UniTask.Delay(
                System.TimeSpan.FromSeconds(PostDieDelay),
                cancellationToken: ct); 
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
                skeleton.AnimationState.AddAnimation(0, AnimIdle, loop: true, delay: 0f);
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

            if (_hasFlashRestoreColor && mainSkeleton?.Skeleton != null)
                SetSkeletonColor(mainSkeleton.Skeleton, _flashRestoreColor);

            _hasFlashRestoreColor = false;
        }

        public virtual void ResetToIdle()
        {
            if (dieSkeleton != null) dieSkeleton.gameObject.SetActive(false);
            mainSkeleton.gameObject.SetActive(true);
            ResetHitFlash();
            PlayIdle();

            ShowDisableObjectsWhenDead(true);
        }
        
        protected virtual void ShowDisableObjectsWhenDead(bool show)
        {
            if (disableObjectsWhenDead != null && disableObjectsWhenDead.Count > 0)
            {
                foreach (var obj in disableObjectsWhenDead)
                {
                    if(obj == null) continue;
                    obj.SetActive(show);
                }
            }
        }
    }
}
