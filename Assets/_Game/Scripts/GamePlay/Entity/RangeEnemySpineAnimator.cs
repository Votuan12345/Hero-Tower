using Cysharp.Threading.Tasks;
using Game.Core;
using HeroTower.Core;
using Spine;
using System.Threading;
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

        public virtual UniTask PlayWakeupAsync(CancellationToken ct)
        {
            ShowSleepVfx(false);
            return SpineAnimationUtility.PlayOneShotAsync(mainSkeleton, AnimWakeup, ct, nextAnimation: AnimIdle);
        }

        public virtual UniTask PlayResleepAsync(CancellationToken ct)
        {
            ShowSleepVfx(true);
            return SpineAnimationUtility.PlayOneShotAsync(mainSkeleton, Resleep, ct, nextAnimation: AnimSleep);
        }

        /// <summary>
        /// Choi AnimFight 1 lan, lang nghe 2 Spine event "arrow_appear"/"arrow_release" trong luc choi
        /// (giong het PlayerSpineAnimator.PlayBowAttackAsync, nhung khong co multi-step/variant).
        /// onArrowReleased la thoi diem thuc su ban ten - hit chi tinh tu day.
        /// </summary>
        public async UniTask PlayBowAttackAsync(
            CancellationToken ct,
            System.Action onArrowAppear,
            System.Action onArrowReleased)
        {
            var animationState = mainSkeleton != null ? mainSkeleton.AnimationState : null;

            void OnSpineEvent(TrackEntry entry, Spine.Event e)
            {
                if (e.Data.Name == "arrow_appear")
                    onArrowAppear?.Invoke();
                else if (e.Data.Name == "arrow_release")
                    onArrowReleased?.Invoke();
            }

            if (animationState != null)
                animationState.Event += OnSpineEvent;

            try
            {
                await SpineAnimationUtility.PlayOneShotAsync(mainSkeleton, AnimFight, ct, nextAnimation: AnimIdle);
            }
            finally
            {
                if (animationState != null)
                    animationState.Event -= OnSpineEvent;
            }
        }

        public async UniTask PlayCastHoldAsync(CancellationToken ct)
        {
            await SpineAnimationUtility.PlayOneShotAsync(mainSkeleton, AnimFight, ct, nextAnimation: null);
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