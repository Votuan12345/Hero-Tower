using HeroTower.Map;

namespace HeroTower.Player
{
    public interface IPlayerTapOverride
    {
        bool OnHover(MapNode node);
        void OnTap(MapNode node);
        void OnHoverEnd();
    }
}
