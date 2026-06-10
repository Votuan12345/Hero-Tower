using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Entities
{
    public class SpineItemInteractVisual : MonoBehaviour, IItemInteractVisual
    {
        [SerializeField] private SkeletonAnimation skeletonAnimation;
        [SerializeField] private string triggerAnimation = "trigger";
        [SerializeField] private string idleAnimation = "idle";
        [SerializeField] private float fallbackDuration = 0.8f;
        [SerializeField] private bool returnToIdle = true;

        public void ResetInteractVisual()
        {
            if (skeletonAnimation != null && !string.IsNullOrEmpty(idleAnimation))
                skeletonAnimation.AnimationState.SetAnimation(0, idleAnimation, true);
        }

        public async UniTask PlayInteractVisualAsync(CancellationToken ct)
        {
            if (skeletonAnimation == null || string.IsNullOrEmpty(triggerAnimation))
            {
                await WaitFallbackAsync(ct);
                return;
            }

            var trackEntry = skeletonAnimation.AnimationState.SetAnimation(0, triggerAnimation, false);
            if (trackEntry == null)
            {
                await WaitFallbackAsync(ct);
                return;
            }

            var duration = trackEntry.AnimationEnd > 0f ? trackEntry.AnimationEnd : fallbackDuration;
            if (duration > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(duration), cancellationToken: ct);

            if (returnToIdle && !string.IsNullOrEmpty(idleAnimation))
                skeletonAnimation.AnimationState.SetAnimation(0, idleAnimation, true);
        }

        private async UniTask WaitFallbackAsync(CancellationToken ct)
        {
            if (fallbackDuration > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(fallbackDuration), cancellationToken: ct);
        }
    }
}
