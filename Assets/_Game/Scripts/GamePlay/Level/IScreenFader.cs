using Cysharp.Threading.Tasks;

namespace HeroTower.Level
{
    public interface IScreenFader
    {
        UniTask FadeInAsync(float duration, float delay);
        UniTask FadeOutAsync(float duration, float delay);
    }
}
