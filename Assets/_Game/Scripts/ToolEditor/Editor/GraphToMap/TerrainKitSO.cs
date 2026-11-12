using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Editor.GraphToMap
{
    public enum BlockRole { Floor, WallLeft, WallRight, Corner, Stair, FenceLeft, FenceRight, BackWallLeft, BackWallRight }

    // Vai trò → khối của một theme (spec §8.1).
    [CreateAssetMenu(fileName = "TerrainKit_", menuName = "HeroTower/Map/Terrain Kit")]
    public class TerrainKitSO : ScriptableObject
    {
        public const string Level20Path = "Assets/_Game/Data/Configs/LevelGenerator/TerrainKit_Level20.asset";

        private static readonly BlockRole[] Required = { BlockRole.Floor, BlockRole.WallLeft, BlockRole.WallRight, BlockRole.Stair };

        [Serializable]
        public class RoleEntry
        {
            public BlockRole role;
            public MapBlockDataSO block;
            public int slot;
            public Vector2 extraOffset;
            public bool flipX;
        }

        public List<RoleEntry> roles = new();

        public bool TryGet(BlockRole role, out RoleEntry entry)
        {
            entry = roles.Find(r => r.role == role && r.block != null);
            return entry != null;
        }

        public List<string> Validate()
        {
            var issues = new List<string>();
            foreach (var role in Required)
                if (!TryGet(role, out _)) issues.Add($"Bộ khối thiếu vai trò bắt buộc: {role}");
            return issues;
        }
    }
}
