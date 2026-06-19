using System.Collections.Generic;
using UnityEngine;
using HeroTower.Shared;

namespace HeroTower.Level
{
    [System.Serializable]
    public class LevelThemeVisualEntry
    {
        public LevelTheme theme;
        public Color backgroundColor = Color.white;
    }
    
    [CreateAssetMenu(fileName = "LevelThemeVisualConfig", menuName = "HeroTower/Level/Theme Visual Config")]
    public class LevelThemeVisualConfigSO : ScriptableObject
    {
        public List<LevelThemeVisualEntry> entries = new();

        public Color GetBackgroundColor(LevelTheme theme)
        {
            foreach (var entry in entries)
            {
                if (entry.theme == theme)
                    return entry.backgroundColor;
            }

            return Color.white;
        }
    }
}