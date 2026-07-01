using System.Threading;
using Spine.Unity;
using UnityEngine;
using Cysharp.Threading.Tasks;

namespace HeroTower.Entities
{
    public class ChestSpineAnimator : MonoBehaviour
    {
        [SerializeField] protected SkeletonAnimation skeletonAnimation;
        [SerializeField] protected GameObject vfxOpenChest;
        
        protected const string AnimIdle = "idle";
        protected const string AnimOpen = "open";
        protected const string AnimClickOpen = "click_open";
        protected const string AnimIdleClick = "idle_click";

        public virtual void Init()
        {
            ResetToIdle();
        }

        protected virtual void ResetToIdle()
        {
            PlayIdleClick();
            if(vfxOpenChest != null) vfxOpenChest.SetActive(false);
        }

        public virtual void PlayIdle()
        {
            PlayLoop(AnimIdle);
        }

        public virtual void PlayIdleClick()
        {
            //PlayLoop(AnimIdleClick);
            PlayIdleClickOneShotAsync(CancellationToken.None).Forget();
        }

        public UniTask PlayIdleClickOneShotAsync(CancellationToken ct)
        {
            return PlayOneShotAsync(skeletonAnimation, AnimIdleClick, ct);
        }

        public UniTask PlayClickOpenAsync(CancellationToken ct)
        {
            return PlayOneShotAsync(skeletonAnimation, AnimClickOpen, ct);
        }

        public UniTask PlayOpenAsync(CancellationToken ct)
        {
            return PlayOneShotAsync(skeletonAnimation, AnimOpen, ct);
        }

        public virtual void ShowVfxOpenChest(bool show)
        {
            if(vfxOpenChest != null) vfxOpenChest.SetActive(show);
        }

        private void PlayLoop(string animName)
        {
            if (skeletonAnimation == null || skeletonAnimation.AnimationState == null ||
                skeletonAnimation.Skeleton?.Data == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(animName) ||
                skeletonAnimation.Skeleton.Data.FindAnimation(animName) == null)
            {
                GameLogger.LogWarning($"Animation not found: {animName}");
                return;
            }

            skeletonAnimation.AnimationState.SetAnimation(0, animName, loop: true);
        }

        protected static async UniTask PlayOneShotAsync(SkeletonAnimation skeleton, string animName,
            CancellationToken ct)
        {
            if (skeleton == null || skeleton.AnimationState == null || skeleton.Skeleton?.Data == null) return;

            if (string.IsNullOrWhiteSpace(animName))
            {
                GameLogger.LogWarning("[ChestSpineAnimator] Empty animation name.");
                return;
            }

            var anim = skeleton.Skeleton.Data.FindAnimation(animName);

            if (anim == null)
            {
                GameLogger.LogWarning($"Animation not found: {animName}");
                return;
            }

            var tcs = new UniTaskCompletionSource();

            var trackEntry = skeleton.AnimationState.SetAnimation(0, animName, loop: false);
            trackEntry.Complete += _ => tcs.TrySetResult();
            trackEntry.Interrupt += _ => tcs.TrySetResult();
            trackEntry.End += _ => tcs.TrySetResult();

            try
            {
                var timeoutTask = UniTask.Delay(
                    System.TimeSpan.FromSeconds(Mathf.Max(0.1f, anim.Duration + 0.35f)),
                    cancellationToken: ct);
                await UniTask.WhenAny(tcs.Task.AttachExternalCancellation(ct), timeoutTask);
            }
            catch (System.OperationCanceledException)
            {
                throw;
            }
        }
    }
}
