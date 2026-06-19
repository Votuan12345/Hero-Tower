using UnityEngine;
using HeroTower.Shared;

namespace HeroTower.Level
{
    public class LevelBackgroundController : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer backgroundRenderer;
        [SerializeField] private LevelThemeVisualConfigSO themeVisualConfig;

        public void ApplyTheme(LevelTheme theme)
        {
            if (backgroundRenderer == null || themeVisualConfig == null) return;

            backgroundRenderer.color = themeVisualConfig.GetBackgroundColor(theme);
        }
    }
}