using System;
using System.Collections.Generic;
using UnityEngine;
namespace HeroTower.Map
{
    [Serializable]
    public class MapBlockPlacement
    {
        public Vector2Int cell;
        public int layerSlot;
        public MapBlockDataSO blockData;
        public Vector2 extraOffset;
        public string sortingLayerName = "Default";
        public int sortingOrder;
        public bool flipX;
        public bool flipY;
        public float rotationZ;
    }
    [CreateAssetMenu(fileName = "MapLayout_", menuName = "HeroTower/Map/Map Layout")]
    public class MapLayoutSO : ScriptableObject
    {
        [Header("Theme")]
        public string themeId;
        [Header("Grid")]
        [Min(0.1f)] public float cellWidth = 1f;
        [Min(0.05f)] public float cellHeight = 0.5f;
        public RectInt paintBounds = new RectInt(-20, -20, 40, 40);
        [Header("Placements")]
        public List<MapBlockPlacement> placements = new();
        public bool TryGetPlacement(Vector2Int cell, out MapBlockPlacement placement)
        {
            placement = placements.Find(p => p.cell == cell);
            return placement != null;
        }
        public void SetPlacement(MapBlockPlacement placement)
        {
            for (var i = 0; i < placements.Count; i++)
            {
                if (placements[i].cell != placement.cell) continue;
                if (placements[i].layerSlot != placement.layerSlot) continue;
                placements[i] = placement;
                return;
            }
            placements.Add(placement);
        }
        public bool RemovePlacement(Vector2Int cell, int layerSlot)
        {
            var index = placements.FindIndex(p => p.cell == cell && p.layerSlot == layerSlot);
            if (index < 0) return false;
            placements.RemoveAt(index);
            return true;
        }
        public bool RemovePlacement(Vector2Int cell)
        {
            var index = placements.FindIndex(p => p.cell == cell);
            if (index < 0) return false;
            placements.RemoveAt(index);
            return true;
        }
    }
}