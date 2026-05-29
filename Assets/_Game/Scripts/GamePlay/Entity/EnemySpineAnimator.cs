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
        
        // ─── Lifecycle ───────────────────────────────────────────────────────────
        private void Awake()
        {
            if (dieRoot != null)
                dieRoot.SetActive(false);
        }

        public void SetFaceRight(bool faceRight)
        {
            if (dieRoot == null) return;
            
            Vector3 s = dieRoot.transform.localScale;
            s.x = faceRight ? -Mathf.Abs(s.x) : Mathf.Abs(s.x);
            dieRoot.transform.localScale = s;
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
                await PlayOneShotAsync(dieSkeleton, AnimDie, ct);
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
            trackEntry.End       += _ => tcs.TrySetResult();

            try
            {
                // Fallback timeout: avoid hard-lock if Spine event callback is missed.
                var timeoutSec = Mathf.Max(0.1f, anim.Duration + 0.35f);
                var timeoutTask = UniTask.Delay(
                    System.TimeSpan.FromSeconds(timeoutSec),
                    cancellationToken: ct);
                var completed = await UniTask.WhenAny(
                    tcs.Task.AttachExternalCancellation(ct),
                    timeoutTask);
                if (completed != 0)
                    GameLogger.LogWarning($"[EnemySpineAnimator] Timeout waiting '{animName}' on {skeleton.name}");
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
