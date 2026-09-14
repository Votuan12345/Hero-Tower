using Game.Core;

namespace HeroTower.Entities
{
    public class RangeEnemySpineAnimator : EnemySpineAnimator
    {
        protected const string AnimSleep = "sleep";

        public virtual void PlaySleep()
        {
            SpineAnimationUtility.TryPlayLoop(mainSkeleton, AnimSleep);
        }
    }
}