using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using Spine.Unity;
using UnityEngine;
using UnityEngine.Serialization;

namespace HeroTower.Entities
{
    public class PrincessSpineAnimator : MonoBehaviour
    {
        [Header("Models")]
        [FormerlySerializedAs("winSkeleton")] 
        [SerializeField] private SkeletonAnimation mainSkeleton;
        [SerializeField] private SkeletonAnimation ropeSkeleton;

        private const string AnimIdle = "idle";
        private const string AnimDance = "dance";
        private const string AnimDie = "die";
        private const string AnimTied_Up = "tied_up";

        // Rope
        private const string AnimRopeTiedUp = "rope_tied_up";
        private const string AnimRopeUntie = "rope_untie";

        public void Init()
        {
            ResetSkeleton();
            PlayScaredLoop();
        }

        public void PlayScaredLoop()
        {
            SpineAnimationUtility.TryPlayLoop(mainSkeleton, AnimTied_Up); 
            ShowRopeTiedLoop();
        }

        public void PlayWinIdle()
        {
            SpineAnimationUtility.TryPlayLoop(mainSkeleton, AnimIdle);
        }

        private void ShowRopeTiedLoop()
        {
            if (ropeSkeleton == null) return;

            ropeSkeleton.gameObject.SetActive(true);
            SpineAnimationUtility.TryPlayLoop(ropeSkeleton, AnimRopeTiedUp);
        }

        public UniTask PlayRopeUntieAsync(CancellationToken ct)
        {
            if (ropeSkeleton == null) return UniTask.CompletedTask;

            return SpineAnimationUtility.PlayOneShotAsync(
                ropeSkeleton,
                AnimRopeUntie,
                ct);
        }

        public void PlayDanceLoop()
        {
            SpineAnimationUtility.TryPlayLoop(mainSkeleton, AnimDance);
        }

        public UniTask PlayDie(CancellationToken ct)
        {
            return SpineAnimationUtility.PlayOneShotAsync(
                mainSkeleton,
                AnimDie,
                ct);
        }

        public void ResetSkeleton()
        {
            SpineAnimationUtility.ResetForReuse(mainSkeleton);
            SpineAnimationUtility.ResetForReuse(ropeSkeleton);
        }

        public void ResetMainSkeleton() => SpineAnimationUtility.ResetForReuse(mainSkeleton);
    }
}
