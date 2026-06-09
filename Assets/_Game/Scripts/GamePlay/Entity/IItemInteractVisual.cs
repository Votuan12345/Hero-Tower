using System.Threading;
using Cysharp.Threading.Tasks;

namespace HeroTower.Entities
{
    public interface IItemInteractVisual
    {
        void ResetInteractVisual();
        UniTask PlayInteractVisualAsync(CancellationToken ct);
    }
}
