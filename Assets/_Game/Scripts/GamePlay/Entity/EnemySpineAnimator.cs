using Cysharp.Threading.Tasks;
using Game.Core;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Shared;
using Spine.Unity;
using System.Threading;
using UnityEngine;

namespace HeroTower.Entities
{
    public class EnemySpineAnimator : MonoBehaviour
    {
        [SerializeField] protected SkeletonAnimation mainSkeleton;
        [SerializeField] protected SkeletonAnimation dieSkeleton;
        [Tooltip("Tên anim đánh trong Spine (vd. quai5_lv5: fight_khong_effect).")]
        [SerializeField] private string fightAnimation = "fight";
        [Tooltip("Event spine lúc đập/đáp đất trong anim đánh (vd. quai_nho của Boss Nấm) → rung camera. Để trống = không rung.")]
        [SerializeField] private string impactEventName;
        [SerializeField] private CameraShakeType impactShake = CameraShakeType.BossSmash;

        protected const float DieFadeDelay = 0.1f;
        protected const float FadeDieDuration = 0.15f;
        
        protected const string AnimIdle  = "idle";
        protected string AnimFight => string.IsNullOrEmpty(fightAnimation) ? "fight" : fightAnimation;
        protected const string AnimHurt  = "hurt";
        protected const string AnimDie   = "die";
        
        protected readonly SpineHitFlashState _hitFlashState = new();

        protected const float dieTimeScale = 1.5f;
        public float DieTimeScale => dieTimeScale;

#if UNITY_EDITOR
        public event System.Action DebugAttackStarted;
        public event System.Action DebugAttackEnded;
#endif

        protected virtual void OnEnable()
        {
            if (string.IsNullOrEmpty(impactEventName) || mainSkeleton == null) return;
            mainSkeleton.Initialize(false);
            if (mainSkeleton.AnimationState != null)
                mainSkeleton.AnimationState.Event += HandleImpactEvent;
        }

        protected virtual void OnDisable()
        {
            if (mainSkeleton != null && mainSkeleton.AnimationState != null)
                mainSkeleton.AnimationState.Event -= HandleImpactEvent;
        }

        private void HandleImpactEvent(Spine.TrackEntry trackEntry, Spine.Event e)
        {
            if (e.Data.Name != impactEventName) return;
            EventBus<CameraShakeRequestedEvent>.Raise(new CameraShakeRequestedEvent { Type = impactShake });
            OnImpactEvent();
        }

        protected virtual void OnImpactEvent() { }

        public virtual void Init()
        {
            ResetToIdle();
        }

        public virtual void PlayIdle()
        {
            SpineAnimationUtility.TryPlayLoop(mainSkeleton, AnimIdle);
        }

        public async UniTask PlayAttackAsync(CancellationToken ct)
        {
#if UNITY_EDITOR
            DebugAttackStarted?.Invoke();
#endif
            try
            {
                await SpineAnimationUtility.PlayOneShotAsync(mainSkeleton, AnimFight, ct, nextAnimation: AnimIdle);
            }
            finally
            {
#if UNITY_EDITOR
                DebugAttackEnded?.Invoke();
#endif
            }
        }

        // Anim fight + Spine event "arrow_appear" / "arrow_release" (lúc đạn thực sự bay ra).
        public async UniTask PlayShootAsync(
            CancellationToken ct,
            System.Action onArrowAppear,
            System.Action onArrowReleased)
        {
            var animationState = mainSkeleton != null ? mainSkeleton.AnimationState : null;

            void OnSpineEvent(Spine.TrackEntry entry, Spine.Event e)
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

        public UniTask PlayCastHoldAsync(CancellationToken ct) =>
            SpineAnimationUtility.PlayOneShotAsync(mainSkeleton, AnimFight, ct, nextAnimation: null);

        public UniTask PlayHurtAsync(
            CancellationToken ct,
            bool returnToIdle = true)
        {
            return SpineAnimationUtility.PlayOneShotAsync(
                mainSkeleton,
                AnimHurt,
                ct,
                nextAnimation: returnToIdle ? AnimIdle : null);
        }

        public UniTask PlayHitFlashAsync(
            Color flashColor,
            float duration,
            CancellationToken ct)
        {
            var target = GetHitFlashTarget();

            return SpineAnimationUtility.PlayHitFlashAsync(
                _hitFlashState,
                target,
                flashColor,
                duration,
                ct);
        }

        public virtual async UniTask PlayDieAsync(
            CancellationToken ct,
            System.Func<UniTask> onFallen = null)
        {
            SkeletonAnimation fadeTarget;

            SetTimeScale(dieTimeScale);

            if (dieSkeleton != null)
            {
                if (SpineAnimationUtility.HasAnimation(mainSkeleton, AnimDie))
                    await SpineAnimationUtility.PlayOneShotAsync(mainSkeleton, AnimDie, ct);

                mainSkeleton.gameObject.SetActive(false);

                SpineAnimationUtility.ResetForReuse(dieSkeleton);

                dieSkeleton.gameObject.SetActive(true);
                fadeTarget = dieSkeleton;

                await SpineAnimationUtility.PlayOneShotAsync(
                    dieSkeleton,
                    AnimDie,
                    ct);
            }
            else
            {
                fadeTarget = mainSkeleton;

                await SpineAnimationUtility.PlayOneShotAsync(
                    mainSkeleton,
                    AnimDie,
                    ct);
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
        

        protected virtual void SetupBeforeIdleAnimation()
        {
            if (!mainSkeleton.gameObject.activeSelf)
            {
                mainSkeleton.gameObject.SetActive(true);
            }
        }

        protected void ResetHitFlash()
        {
            SpineAnimationUtility.ResetHitFlash(_hitFlashState);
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
            SpineAnimationUtility.ResetForReuse(mainSkeleton);
            ResetTimeScale();

            if (dieSkeleton != null)
            {
                SpineAnimationUtility.ResetForReuse(dieSkeleton);
                dieSkeleton.gameObject.SetActive(false);
            }

            mainSkeleton.gameObject.SetActive(true);

            PlayIdle();
        }
    }
}
