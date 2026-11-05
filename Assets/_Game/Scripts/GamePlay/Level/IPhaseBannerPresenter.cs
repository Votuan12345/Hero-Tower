using System.Threading;
using Cysharp.Threading.Tasks;

namespace HeroTower.Level
{
    public interface IPhaseBannerPresenter
    {
        UniTask PlayAsync(int phaseIndex, int phaseCount, CancellationToken token);
    }
}
