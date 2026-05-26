using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Entities
{
    public class EnemySpineAnimator : MonoBehaviour
    {
        [SerializeField] private SkeletonAnimation mainSkeleton;
        
        [SerializeField] private GameObject dieRoot;         
        [SerializeField] private SkeletonAnimation dieSkeleton; 
        
        [SerializeField] private float postDieDelay = 0.5f;
        [SerializeField] private List<GameObject> disableObjectsWhenDead;
        
        private const string AnimIdle  = "idle";
        private const string AnimFight = "fight";
        private const string AnimHurt  = "hurt";
        private const string AnimDie   = "die";

        private const string AnimDieOverride = "animation";
        
        // ─── Lifecycle ───────────────────────────────────────────────────────────
        private void Awake()
        {
            if (dieRoot != null)
                dieRoot.SetActive(false);
        }

        // ─── Public API ──────────────────────────────────────────────────────────
        public void PlayIdle()
        {
            mainSkeleton.AnimationState.SetAnimation(0, AnimIdle, loop: true);
        }

        public UniTask PlayAttackAsync(CancellationToken ct)
            => PlayOneShotAsync(mainSkeleton, AnimFight, ct);

        public UniTask PlayHurtAsync(CancellationToken ct)
            => PlayOneShotAsync(mainSkeleton, AnimHurt, ct);

        public async UniTask PlayDieAsync(CancellationToken ct)
        {
            ShowDisableObjectsWhenDead(false);
            
            if (dieSkeleton != null && dieRoot != null)
            {
                mainSkeleton.gameObject.SetActive(false);
                dieRoot.SetActive(true);
                await PlayOneShotAsync(dieSkeleton, AnimDieOverride, ct);
            }
            else
            {
                await PlayOneShotAsync(mainSkeleton, AnimDie, ct);
            }
            
            await UniTask.Delay(
                System.TimeSpan.FromSeconds(postDieDelay),
                cancellationToken: ct);
        }

        // ─── Internal ────────────────────────────────────────────────────────────
        private static async UniTask PlayOneShotAsync(SkeletonAnimation skeleton,
            string animName, CancellationToken ct)
        {
            if (skeleton == null || skeleton.AnimationState == null || skeleton.Skeleton?.Data == null)
                return;
            
            var anim = skeleton.Skeleton.Data.FindAnimation(animName);
            if (anim == null)
            {
                GameLogger.LogWarning($"Animation not found: {animName}");
                return;
            }
            
            var tcs = new UniTaskCompletionSource();
            
            var trackEntry = skeleton.AnimationState.SetAnimation(0, animName, loop: false);
            trackEntry.Complete  += _ => tcs.TrySetResult();
            trackEntry.Interrupt += _ => tcs.TrySetResult();

            try
            {
                await tcs.Task.AttachExternalCancellation(ct);
            }
            catch (System.OperationCanceledException)
            {
                throw;
            }
            
            if (animName != AnimDie)
                skeleton.AnimationState.AddAnimation(0, AnimIdle, loop: true, delay: 0f);
        }

        public void ResetToIdle()
        {
            if (dieRoot != null) dieRoot.SetActive(false);
            mainSkeleton.gameObject.SetActive(true);
            PlayIdle();

            ShowDisableObjectsWhenDead(true);
        }
        
        private void ShowDisableObjectsWhenDead(bool show)
        {
            if (disableObjectsWhenDead != null && disableObjectsWhenDead.Count > 0)
            {
                foreach (var obj in disableObjectsWhenDead)
                {
                    if(obj == null) continue;
                    obj.SetActive(show);
                }
            }
        }
    }
}