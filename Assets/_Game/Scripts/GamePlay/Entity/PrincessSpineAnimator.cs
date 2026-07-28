using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using Spine.Unity;
using UnityEngine;
using UnityEngine.Serialization;

namespace HeroTower.Entities
{
    public class PrincessSpineAnimator : MonoBehaviour
    {
        [Header("Models")]
        [SerializeField] private SkeletonAnimation scaredSkeleton;
        [FormerlySerializedAs("winSkeleton")] 
        [SerializeField] private SkeletonAnimation mainSkeleton;

        private const string AnimIdle = "idle";
        private const string AnimScared = "scared";
        private const string AnimDance = "dance";
        private const string AnimDie = "die";
        
        private readonly List<MeshRenderer> _renderers = new();

        public void Init()
        {
            ResetSkeletonForReuse(mainSkeleton);
            ShowScaredModel();
            PlayScaredLoop();
        }

        public void PlayScaredIdle()
        {
            ShowScaredModel();
            PlayLoop(scaredSkeleton, AnimIdle);
        }

        public void PlayScaredLoop()
        {
            ShowScaredModel();
            PlayLoop(scaredSkeleton, AnimScared);
        }

        public UniTask PlayScaredAsync(CancellationToken ct)
        {
            ShowScaredModel();
            return PlayOneShotAsync(scaredSkeleton, AnimScared, true, ct);
        }

        public void PlayWinIdle()
        {
            ShowMainModel();
            PlayLoop(mainSkeleton, AnimIdle);
        }

        public void PlayDanceLoop()
        {
            ShowMainModel();
            PlayLoop(mainSkeleton, AnimDance);
        }

        public UniTask PlayDie(CancellationToken ct)
        {
            ShowMainModel();
            return PlayOneShotAsync(mainSkeleton, AnimDie, false, ct);
        }

        public void SetOrderSorting(int orderInLayer)
        {
            CacheRenderers();

            foreach (var r in _renderers)
            {
                if (r == null) continue;
                r.sortingLayerName = GameConst.EntitySortingLayer;
                r.sortingOrder = orderInLayer;
            }
        }

        private void ShowScaredModel()
        {
            if (scaredSkeleton != null)
                scaredSkeleton.gameObject.SetActive(true);

            if (mainSkeleton != null)
                mainSkeleton.gameObject.SetActive(false);
        }

        private void ShowMainModel()
        {
            if (scaredSkeleton != null)
                scaredSkeleton.gameObject.SetActive(false);

            if (mainSkeleton != null)
                mainSkeleton.gameObject.SetActive(true);
        }

        private static void PlayLoop(SkeletonAnimation skeleton, string animName)
        {
            if (skeleton == null || skeleton.AnimationState == null || skeleton.Skeleton?.Data == null)
                return;

            if (skeleton.Skeleton.Data.FindAnimation(animName) == null)
            {
                GameLogger.LogWarning($"[PrincessSpineAnimator] Animation not found: {animName}");
                return;
            }

            skeleton.AnimationState.SetAnimation(0, animName, loop: true);
        }

        private static async UniTask PlayOneShotAsync(
            SkeletonAnimation skeleton,
            string animName,
            bool returnToIdle,
            CancellationToken ct)
        {
            if (skeleton == null || skeleton.AnimationState == null || skeleton.Skeleton?.Data == null)
                return;

            var anim = skeleton.Skeleton.Data.FindAnimation(animName);
            if (anim == null)
            {
                GameLogger.LogWarning($"[PrincessSpineAnimator] Animation not found: {animName}");
                return;
            }

            var tcs = new UniTaskCompletionSource();
            var trackEntry = skeleton.AnimationState.SetAnimation(0, animName, loop: false);
            trackEntry.Complete += _ => tcs.TrySetResult();
            trackEntry.Interrupt += _ => tcs.TrySetResult();
            trackEntry.End += _ => tcs.TrySetResult();

            var timeoutSec = Mathf.Max(0.1f, anim.Duration + 0.35f);
            var timeoutTask = UniTask.Delay(
                System.TimeSpan.FromSeconds(timeoutSec),
                cancellationToken: ct);

            var completed = await UniTask.WhenAny(
                tcs.Task.AttachExternalCancellation(ct),
                timeoutTask);

            if (completed != 0)
                GameLogger.LogWarning($"[PrincessSpineAnimator] Timeout waiting '{animName}' on {skeleton.name}");

            if(returnToIdle) skeleton.AnimationState.AddAnimation(0, AnimIdle, loop: true, delay: 0f);
        }

        private void CacheRenderers()
        {
            if (_renderers.Count > 0) return;

            var scaredRenderer = scaredSkeleton != null ? scaredSkeleton.GetComponent<MeshRenderer>() : null;
            var winRenderer = mainSkeleton != null ? mainSkeleton.GetComponent<MeshRenderer>() : null;

            if (scaredRenderer != null) _renderers.Add(scaredRenderer);
            if (winRenderer != null) _renderers.Add(winRenderer);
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
            
            skeletonAnimation.Update(0f);
        }

        public void ResetMainSkeleton()
        {
            ResetSkeletonForReuse(mainSkeleton);
        }
    }
}
