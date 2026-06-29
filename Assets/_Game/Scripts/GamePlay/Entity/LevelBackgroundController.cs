using UnityEngine;
using HeroTower.Shared;

namespace HeroTower.Level
{
    public class LevelBackgroundController : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer backgroundRenderer;
        [SerializeField] private MapTypeVisualConfigSO themeVisualConfig;

        public void ApplyTheme(MapType mapType)
        {
            if (backgroundRenderer == null || themeVisualConfig == null) return;

            backgroundRenderer.color = themeVisualConfig.GetBackgroundColor(mapType);
        }
    }
}