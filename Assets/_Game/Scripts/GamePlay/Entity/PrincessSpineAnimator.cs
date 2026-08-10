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
            ResetMainSkeleton();
            ShowScaredModel();
            PlayScaredLoop();
        }

        public void PlayScaredIdle()
        {
            ShowScaredModel();
            SpineAnimationUtility.TryPlayLoop(scaredSkeleton, AnimIdle);
        }

        public void PlayScaredLoop()
        {
            ShowScaredModel();
            SpineAnimationUtility.TryPlayLoop(scaredSkeleton, AnimScared);
        }

        public UniTask PlayScaredAsync(CancellationToken ct)
        {
            ShowScaredModel();
            return SpineAnimationUtility.PlayOneShotAsync(
                scaredSkeleton,
                AnimScared,
                ct,
                nextAnimation: AnimIdle);
        }

        public void PlayWinIdle()
        {
            ShowMainModel();
            SpineAnimationUtility.TryPlayLoop(mainSkeleton, AnimIdle);
        }

        public void PlayDanceLoop()
        {
            ShowMainModel();
            SpineAnimationUtility.TryPlayLoop(mainSkeleton, AnimDance);
        }

        public UniTask PlayDie(CancellationToken ct)
        {
            ShowMainModel();

            return SpineAnimationUtility.PlayOneShotAsync(
                mainSkeleton,
                AnimDie,
                ct);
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

        private void CacheRenderers()
        {
            if (_renderers.Count > 0) return;

            var scaredRenderer = scaredSkeleton != null ? scaredSkeleton.GetComponent<MeshRenderer>() : null;
            var winRenderer = mainSkeleton != null ? mainSkeleton.GetComponent<MeshRenderer>() : null;

            if (scaredRenderer != null) _renderers.Add(scaredRenderer);
            if (winRenderer != null) _renderers.Add(winRenderer);
        }

        public void ResetMainSkeleton()
        {
            SpineAnimationUtility.ResetForReuse(mainSkeleton);
        }
    }
}
