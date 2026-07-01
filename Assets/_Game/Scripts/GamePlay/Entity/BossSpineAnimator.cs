using System.Threading;
using Cysharp.Threading.Tasks;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Entities
{
    public class BossSpineAnimator : EnemySpineAnimator
    {
        [SerializeField] protected SkeletonAnimation roarSkeleton;
        
        private const string AnimRoar  = "roar";
        
        public async UniTask PlayRoarAsync(CancellationToken ct)
        {
            if (roarSkeleton != null)
            {
                mainSkeleton.gameObject.SetActive(false);
                roarSkeleton.gameObject.SetActive(true);

                try
                {
                    await PlayOneShotAsync(roarSkeleton, AnimRoar, ct);
                }
                finally
                {
                    roarSkeleton.gameObject.SetActive(false);
                    mainSkeleton.gameObject.SetActive(true);
                }
            }
            else
            {
                await PlayOneShotAsync(mainSkeleton, AnimRoar, ct);
            }
        }
        
        public override void ResetToIdle()
        {
            if (roarSkeleton != null)
                roarSkeleton.gameObject.SetActive(false);
    
            base.ResetToIdle();
        }
    }
}
