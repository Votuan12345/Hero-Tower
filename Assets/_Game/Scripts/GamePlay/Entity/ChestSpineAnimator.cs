using System.Threading;
using Spine.Unity;
using UnityEngine;
using Cysharp.Threading.Tasks;
using HeroTower.Core;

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
            SpineAnimationUtility.TryPlayLoop(skeletonAnimation, AnimIdle);
        }

        public virtual void PlayIdleClick()
        {
            PlayIdleClickOneShotAsync(CancellationToken.None).Forget();
        }

        public UniTask PlayIdleClickOneShotAsync(CancellationToken ct)
        {
            return SpineAnimationUtility.PlayOneShotAsync(
                skeletonAnimation,
                AnimIdleClick,
                ct);
        }

        public UniTask PlayClickOpenAsync(CancellationToken ct)
        {
            return SpineAnimationUtility.PlayOneShotAsync(
                skeletonAnimation,
                AnimClickOpen,
                ct);
        }

        public UniTask PlayOpenAsync(CancellationToken ct)
        {
            return SpineAnimationUtility.PlayOneShotAsync(
                skeletonAnimation,
                AnimOpen,
                ct);
        }

        public virtual void ShowVfxOpenChest(bool show)
        {
            if(vfxOpenChest != null) vfxOpenChest.SetActive(show);
        }
    }
}
