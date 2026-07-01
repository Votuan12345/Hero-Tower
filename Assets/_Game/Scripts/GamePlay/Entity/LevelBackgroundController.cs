using UnityEngine;
using HeroTower.Shared;

namespace HeroTower.Level
{
    public class LevelBackgroundController : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer backgroundRenderer;

        public void ApplyColorTheme(Color colorMap)
        {
            if (backgroundRenderer == null) return;

            backgroundRenderer.color = colorMap;
        }
    }
}