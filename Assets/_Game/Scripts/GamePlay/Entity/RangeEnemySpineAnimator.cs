using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using UnityEngine;

namespace HeroTower.Entities
{
    public class RangeEnemySpineAnimator : EnemySpineAnimator
    {
        [SerializeField] protected GameObject sleepVfxLeftObj;
        [SerializeField] protected GameObject sleepVfxRightObj;

        protected const string AnimSleep = "sleep";
        protected const string AnimWakeup = "wakeup";
        protected const string Resleep = "resleep";

        public virtual void PlaySleep()
        {
            ShowSleepVfx(true);

            SpineAnimationUtility.TryPlayLoop(mainSkeleton, AnimSleep);
        }

        /// <summary>Choi 1 lan khi chuyen tu Sleep sang Awake, xong tro ve Idle (loop) de attack anim (Fight/Cast) tiep quan.</summary>
        public virtual UniTask PlayWakeupAsync(CancellationToken ct)
        {
            ShowSleepVfx(false);

            return SpineAnimationUtility.PlayOneShotAsync(
                mainSkeleton,
                AnimWakeup,
                ct,
                nextAnimation: AnimIdle);
        }

        /// <summary>Choi 1 lan khi chuyen tu Awake ve lai Sleep, xong loop Sleep. Dung mac dinh cho MOI tinh huong ve sleep.</summary>
        public virtual UniTask PlayResleepAsync(CancellationToken ct)
        {
            ShowSleepVfx(true);

            return SpineAnimationUtility.PlayOneShotAsync(
                mainSkeleton,
                Resleep,
                ct,
                nextAnimation: AnimSleep);
        }

        public UniTask PlayCastHoldAsync(CancellationToken ct)
        {
            return SpineAnimationUtility.PlayOneShotAsync(mainSkeleton, AnimFight, ct, nextAnimation: null);
        }

        public async UniTask PlayCastReverseAsync(CancellationToken ct, string idleAnim = AnimIdle)
        {
            var animationState = mainSkeleton != null ? mainSkeleton.AnimationState : null;
            var animation = mainSkeleton != null && mainSkeleton.Skeleton != null
                ? mainSkeleton.Skeleton.Data.FindAnimation(AnimFight)
                : null;

            if (animationState == null || animation == null)
            {
                GameLogger.LogWarning($"[RangeEnemySpineAnimator] Cannot reverse '{AnimFight}': animation not found.");
                SpineAnimationUtility.TryPlayLoop(mainSkeleton, idleAnim);
                return;
            }

            var trackEntry = animationState.GetCurrent(0);
            if (trackEntry == null || trackEntry.Animation != animation)
                trackEntry = animationState.SetAnimation(0, AnimFight, loop: false);

            trackEntry.TrackTime = animation.Duration;
            trackEntry.TimeScale = -1f;

            try
            {
                await UniTask.Delay(System.TimeSpan.FromSeconds(animation.Duration), cancellationToken: ct);
            }
            finally
            {
                trackEntry.TimeScale = 1f;
            }

            SpineAnimationUtility.TryPlayLoop(mainSkeleton, idleAnim);
        }

        protected virtual void ShowSleepVfx(bool show)
        {
            bool showLeft = show && transform.localScale.x > 0;
            bool showRight = show && transform.localScale.x < 0;

            if (sleepVfxLeftObj != null)
                sleepVfxLeftObj.SetActive(showLeft);

            if (sleepVfxRightObj != null)
                sleepVfxRightObj.SetActive(showRight);
        }
    }
}