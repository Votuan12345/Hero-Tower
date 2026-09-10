using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Map
{
    [CreateAssetMenu(fileName = "ThemePalette_", menuName = "HeroTower/Map/Theme Block Palette")]
    public class ThemeBlockPaletteSO : ScriptableObject
    {
        [Header("Theme")]
        public string themeId = "Theme_01";

        [Header("Blocks")]
        public List<MapBlockDataSO> floorBlocks = new();
        public List<MapBlockDataSO> wallBlocks = new();
        public List<MapBlockDataSO> stairBlocks = new();
        public List<MapBlockDataSO> decoBlocks = new();
        public List<MapBlockDataSO> gateBlocksSO = new();
        public List<MapBlockDataSO> bgBlocksSO = new();
        public List<MapBlockDataSO> fogBlocks = new();

        public IEnumerable<MapBlockDataSO> GetByType(MapBlockType type)
        {
            return type switch
            {
                MapBlockType.Floor => floorBlocks,
                MapBlockType.Wall => wallBlocks,
                MapBlockType.Stair => stairBlocks,
                MapBlockType.Deco => decoBlocks,
                MapBlockType.Gate => gateBlocksSO,
                MapBlockType.Bg => bgBlocksSO,
                MapBlockType.Fog => fogBlocks,
                _ => floorBlocks
            };
        }

        public IEnumerable<MapBlockDataSO> GetAll()
        {
            foreach (var item in floorBlocks) if (item != null) yield return item;
            foreach (var item in wallBlocks) if (item != null) yield return item;
            foreach (var item in stairBlocks) if (item != null) yield return item;
            foreach (var item in decoBlocks) if (item != null) yield return item;
            foreach (var item in gateBlocksSO) if (item != null) yield return item;
            foreach (var item in bgBlocksSO) if (item != null) yield return item;
            foreach (var item in fogBlocks) if (item != null) yield return item;
        }
    }
}
