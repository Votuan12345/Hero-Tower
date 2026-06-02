using System.Threading;
using Cysharp.Threading.Tasks;

namespace HeroTower.Entities
{
    public class BossSpineAnimator : EnemySpineAnimator
    {
        private const string AnimRoar  = "roar";

        public UniTask PlayRoarAsync(CancellationToken ct)
            => PlayOneShotAsync(AnimRoar, ct);
    }
}