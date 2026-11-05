using System.Threading;
using Cysharp.Threading.Tasks;

namespace HeroTower.Level
{
    public interface IGameplayHudPresenter
    {
        void ShowHiddenLayout();
        void ShowIntroLayout();

        // Hoàn thành khi enter tween xong; trong lúc tween UI tự chặn input rồi áp lại GameplayHudState.
        UniTask ShowGameplayLayoutAsync(bool animate, CancellationToken token);
    }
}
