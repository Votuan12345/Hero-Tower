using System.Collections.Generic;
using System.Linq;
using HeroTower.Map;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor.GraphToMap
{
    // Ghi khối theo đúng định dạng Level Authoring Tool (spec §8.3): MapLayoutSO + GD_Terrain_Root/Terrain_x_y_L{slot+1}_{block}.
    // Không gắn TerrainCellMarker: class đó nằm trong LevelAuthoringWindow.cs (không trùng tên file) nên không lưu được vào prefab;
    // nguồn sự thật là MapLayoutSO (Level Authoring dựng lại object từ layout).
    public static class TerrainWriter
    {
        public const string RootName = "GD_Terrain_Root";

        public static string LayoutPath(int level, string root = "Assets/_Game") => $"{root}/Data/Configs/Create Map/Map/MapLayout_{level}.asset";

        public static MapLayoutSO BuildLayout(BlockPlan blocks, TerrainKitSO kit, GraphToMapConfigSO cfg)
        {
            var layout = ScriptableObject.CreateInstance<MapLayoutSO>();
            layout.cellWidth = cfg.cellWidth;
            layout.cellHeight = cfg.cellHeight;
            foreach (var spec in blocks.Blocks)
            {
                if (!kit.TryGet(spec.Role, out var entry)) continue;
                layout.placements.Add(new MapBlockPlacement
                {
                    cell = spec.Cell,
                    layerSlot = entry.slot,
                    blockData = entry.block,
                    extraOffset = entry.extraOffset,
                    sortingLayerName = "Default",
                    sortingOrder = AuthoringGrid.SortingOrder(spec.Cell, entry.slot),
                    flipX = spec.FlipX ^ entry.flipX,
                });
            }

            if (layout.placements.Count > 0)
            {
                int minX = layout.placements.Min(p => p.cell.x), minY = layout.placements.Min(p => p.cell.y);
                int maxX = layout.placements.Max(p => p.cell.x), maxY = layout.placements.Max(p => p.cell.y);
                layout.paintBounds = new RectInt(minX - 4, minY - 4, maxX - minX + 9, maxY - minY + 9);
            }

            return layout;
        }

        public static Transform BuildObjects(GameObject prefabRoot, MapLayoutSO layout, GraphToMapConfigSO cfg)
        {
            var terrainRoot = new GameObject(RootName).transform;
            terrainRoot.SetParent(prefabRoot.transform, false);
            foreach (var p in layout.placements)
            {
                var go = new GameObject($"Terrain_{p.cell.x}_{p.cell.y}_L{p.layerSlot + 1}_{p.blockData.name}");
                go.transform.SetParent(terrainRoot, false);
                go.transform.localPosition = AuthoringGrid.PlacementWorld(p.blockData, p.cell, p.extraOffset, cfg.mapScale, cfg.cellWidth, cfg.cellHeight);
                go.transform.localScale = Vector3.one * cfg.mapScale;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = p.blockData.sprite;
                sr.sortingLayerName = p.sortingLayerName;
                sr.sortingOrder = p.sortingOrder;
                sr.flipX = p.flipX;
            }

            return terrainRoot;
        }

        public static void SaveLayout(MapLayoutSO layout, string path)
        {
            EnsureFolder(System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/'));
            AssetDatabase.CreateAsset(layout, path);
            AssetDatabase.SaveAssetIfDirty(layout);
        }

        public static List<string> MissingRoles(BlockPlan blocks, TerrainKitSO kit) =>
            blocks.Blocks.GroupBy(b => b.Role).Where(g => !kit.TryGet(g.Key, out _))
                .Select(g => $"Theme thiếu khối cho {g.Key}: bỏ {g.Count()} khối").ToList();

        private static void EnsureFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder)) return;
            string parent = System.IO.Path.GetDirectoryName(folder)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
        }
    }
}
