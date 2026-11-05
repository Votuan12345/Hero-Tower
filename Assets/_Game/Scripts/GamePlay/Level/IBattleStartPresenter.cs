using System.Threading;
using Cysharp.Threading.Tasks;

namespace HeroTower.Level
{
    public interface IBattleStartPresenter
    {
        // Hoàn thành khi gameplay được phép bắt đầu; phần hiệu ứng còn lại presenter tự chạy nốt.
        UniTask PlayAsync(int levelNumber, CancellationToken token);
    }
}
