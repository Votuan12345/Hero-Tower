using System.Threading;
using Spine.Unity;
using UnityEngine;
using Cysharp.Threading.Tasks;
using Game.Core;

namespace HeroTower.Entities
{
    public class ChestSpineAnimator : MonoBehaviour
    {
        [SerializeField] protected SkeletonAnimation skeletonAnimation;
        [SerializeField] protected GameObject vfxOpenChest;
        
        protected const string AnimIdle = "idle";
        protected const string AnimOpen = "open";

        public virtual void Init()
        {
            ResetToIdle();
        }

        protected virtual void ResetToIdle()
        {
            PlayIdle();
            if(vfxOpenChest != null) vfxOpenChest.SetActive(false);
        }

        public virtual void PlayIdle()
        {
            SpineAnimationUtility.TryPlayLoop(skeletonAnimation, AnimIdle);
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
