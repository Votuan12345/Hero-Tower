using UnityEngine;

namespace HeroTower.Editor.GraphToMap
{
    // Chép đúng công thức của LevelAuthoringWindow (CellToWorld, GetTerrainPlacementWorld, ComputeTerrainSortingOrder mode TopLeft)
    // để khối sinh ra trùng khít với khối user tô tay bằng tool đó. Đổi công thức bên kia thì phải đổi ở đây.
    public static class AuthoringGrid
    {
        private const int LayerBaseStart = 1000;
        private const int LayerBaseStep = 6000;

        public static Vector3 CellToWorld(Vector2 cell, float mapScale, float cellWidth = 1f, float cellHeight = 0.5f)
        {
            float halfW = cellWidth * mapScale * 0.5f;
            float halfH = cellHeight * mapScale * 0.5f;
            return new Vector3((cell.x - cell.y) * halfW, (cell.x + cell.y) * halfH, 0f);
        }

        public static Vector3 PlacementWorld(MapBlockDataSO block, Vector2Int cell, Vector2 extraOffset, float mapScale, float cellWidth = 1f, float cellHeight = 0.5f)
        {
            var basePos = CellToWorld(cell, mapScale, cellWidth, cellHeight);
            if (block == null || block.sprite == null) return basePos;

            var sprite = block.sprite;
            var size = sprite.bounds.size;
            var anchor = new Vector2(Mathf.Clamp01(block.anchorOffset.x), Mathf.Clamp01(block.anchorOffset.y));
            var pivot = new Vector2(
                sprite.rect.width > 0f ? sprite.pivot.x / sprite.rect.width : 0.5f,
                sprite.rect.height > 0f ? sprite.pivot.y / sprite.rect.height : 0.5f);
            var pivotToAnchor = new Vector3((pivot.x - anchor.x) * size.x, (pivot.y - anchor.y) * size.y, 0f) * mapScale;
            var visual = (block.visualOffset + extraOffset) * mapScale;
            return basePos + pivotToAnchor + new Vector3(visual.x, visual.y, 0f);
        }

        public static int SortingOrder(Vector2Int cell, int slot, int baseOrder = 0) =>
            LayerBaseStart + slot * LayerBaseStep + baseOrder - ((cell.x + cell.y) * 10 + (cell.x - cell.y) * 2);
    }
}
