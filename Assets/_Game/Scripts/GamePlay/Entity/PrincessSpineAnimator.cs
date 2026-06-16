using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Entities
{
    public class PrincessSpineAnimator : MonoBehaviour
    {
        [Header("Models")]
        [SerializeField] private SkeletonAnimation scaredSkeleton;
        [SerializeField] private SkeletonAnimation winSkeleton;

        private const string AnimIdle = "idle";
        private const string AnimScared = "scared";
        private const string AnimDance = "dance";

        private readonly List<MeshRenderer> _renderers = new();

        public void Init()
        {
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
            return PlayOneShotAsync(scaredSkeleton, AnimScared, ct);
        }

        public void PlayWinIdle()
        {
            ShowWinModel();
            PlayLoop(winSkeleton, AnimIdle);
        }

        public void PlayDanceLoop()
        {
            ShowWinModel();
            PlayLoop(winSkeleton, AnimDance);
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

            if (winSkeleton != null)
                winSkeleton.gameObject.SetActive(false);
        }

        private void ShowWinModel()
        {
            if (scaredSkeleton != null)
                scaredSkeleton.gameObject.SetActive(false);

            if (winSkeleton != null)
                winSkeleton.gameObject.SetActive(true);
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

            skeleton.AnimationState.AddAnimation(0, AnimIdle, loop: true, delay: 0f);
        }

        private void CacheRenderers()
        {
            if (_renderers.Count > 0) return;

            var scaredRenderer = scaredSkeleton != null ? scaredSkeleton.GetComponent<MeshRenderer>() : null;
            var winRenderer = winSkeleton != null ? winSkeleton.GetComponent<MeshRenderer>() : null;

            if (scaredRenderer != null) _renderers.Add(scaredRenderer);
            if (winRenderer != null) _renderers.Add(winRenderer);
        }
    }
}
