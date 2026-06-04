using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Entities
{
    public class EnemySpineAnimator : MonoBehaviour
    {
        [SerializeField] protected SkeletonAnimation mainSkeleton;
        
        [SerializeField] protected GameObject dieRoot;         
        [SerializeField] protected SkeletonAnimation dieSkeleton; 
        
        [SerializeField] protected float postDieDelay = 0.5f;
        [SerializeField] protected List<GameObject> disableObjectsWhenDead;
        
        protected const string AnimIdle  = "idle";
        protected const string AnimFight = "fight";
        protected const string AnimHurt  = "hurt";
        protected const string AnimDie   = "die";
        
        protected readonly List<MeshRenderer> _renderers = new();
        
        // ─── Lifecycle ───────────────────────────────────────────────────────────
        protected virtual void Awake()
        {
            if (dieRoot != null)
                dieRoot.SetActive(false);
        }
        
        public virtual void SetOrderSorting(int orderInLayer)
        {
            if (_renderers.Count == 0)
            {
                _renderers.Add(mainSkeleton?.GetComponent<MeshRenderer>());
                _renderers.Add(dieSkeleton?.GetComponent<MeshRenderer>());
            }
            
            foreach (var r in _renderers)
            {
                if (r == null) continue;
                r.sortingOrder = orderInLayer;
            }
        }
        
        public virtual void SetFaceRight(bool faceRight)
        {
            if (dieRoot == null) return;
            
            Vector3 s = dieRoot.transform.localScale;
            s.x = faceRight ? -Mathf.Abs(s.x) : Mathf.Abs(s.x);
            dieRoot.transform.localScale = s;
        }

        // ─── Public API ──────────────────────────────────────────────────────────
        public virtual void PlayIdle()
        {
            mainSkeleton.AnimationState.SetAnimation(0, AnimIdle, loop: true);
        }

        public UniTask PlayAttackAsync(CancellationToken ct)
            => PlayOneShotAsync(mainSkeleton, AnimFight, ct);

        public UniTask PlayHurtAsync(CancellationToken ct)
            => PlayOneShotAsync(mainSkeleton, AnimHurt, ct);

        public virtual async UniTask PlayDieAsync(CancellationToken ct)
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

        
        protected UniTask PlayOneShotAsync(string animName, CancellationToken ct)
            => PlayOneShotAsync(mainSkeleton, animName, ct);
        
        // ─── Internal ────────────────────────────────────────────────────────────
        protected static async UniTask PlayOneShotAsync(SkeletonAnimation skeleton,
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

        public virtual void ResetToIdle()
        {
            if (dieRoot != null) dieRoot.SetActive(false);
            mainSkeleton.gameObject.SetActive(true);
            PlayIdle();

            ShowDisableObjectsWhenDead(true);
        }
        
        protected virtual void ShowDisableObjectsWhenDead(bool show)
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
