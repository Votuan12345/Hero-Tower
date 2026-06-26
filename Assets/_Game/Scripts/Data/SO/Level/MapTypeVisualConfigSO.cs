using System.Collections.Generic;
using UnityEngine;
using HeroTower.Shared;

namespace HeroTower.Level
{
    [System.Serializable]
    public class MapTypeVisualEntry
    {
        public MapType mapType;
        public Color backgroundColor = Color.white;
    }
    
    [CreateAssetMenu(fileName = "MapTypeVisualConfig", menuName = "HeroTower/Level/MapTypeVisualConfig")]
    public class MapTypeVisualConfigSO : ScriptableObject
    {
        public List<MapTypeVisualEntry> entries = new();

        public Color GetBackgroundColor(MapType mapType)
        {
            foreach (var entry in entries)
            {
                if (entry.mapType == mapType)
                    return entry.backgroundColor;
            }

            return Color.white;
        }
    }
}