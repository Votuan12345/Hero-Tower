using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HeroTower.Editor.GraphToMap
{
    public readonly struct BlockSpec
    {
        public readonly BlockRole Role;
        public readonly Vector2Int Cell;
        public readonly bool FlipX;

        public BlockSpec(BlockRole role, Vector2Int cell, bool flipX = false)
        {
            Role = role;
            Cell = cell;
            FlipX = flipX;
        }
    }

    public sealed class BlockPlanOptions
    {
        public bool ZoneFences = true;
        public bool BackWall = true;
    }

    public sealed class BlockPlan
    {
        public List<BlockSpec> Blocks = new();
        public List<string> Report = new();
    }

    // Luật đặt khối (spec §8.2) trên lưới mịn. Ô thô c tầng f neo tại A(c,f) = (K·u + L·f, K·v + L·f).
    // Mép trước −u = trái (dọc trục v), −v = phải (dọc trục u); mép sau +v = trái, +u = phải.
    public static class TerrainBlockPlanner
    {
        private static readonly Vector2Int MinusU = new(-1, 0), MinusV = new(0, -1), PlusU = new(1, 0), PlusV = new(0, 1);

        public static BlockPlan Plan(TerrainPlan plan, int fineCellsPerCoarse, int floorLiftCells, Func<BlockRole, int?> slotOf, BlockPlanOptions options)
        {
            int k = fineCellsPerCoarse, l = floorLiftCells;
            var result = new BlockPlan();
            var used = new HashSet<(Vector2Int, int)>();
            Vector2Int A(Vector2Int c, int f) => new(k * c.x + l * f, k * c.y + l * f);

            void Add(BlockRole role, Vector2Int cell, bool flip = false)
            {
                int slot = slotOf(role) ?? 2;
                if (used.Add((cell, slot))) result.Blocks.Add(new BlockSpec(role, cell, flip));
                else result.Report.Add($"Trùng ô {cell} slot {slot}: bỏ {role}");
            }

            void Edge(BlockRole role, Vector2Int anchor, Vector2Int along, Vector2Int origin, bool skipFirst)
            {
                for (int i = skipFirst ? 1 : 0; i < k; i++) Add(role, anchor + origin + along * i);
            }

            var cells = plan.Cells.OrderBy(kv => kv.Key.x).ThenBy(kv => kv.Key.y).ToList();
            int top = cells.Count > 0 ? cells.Max(kv => kv.Value.Floor) : 0;

            foreach (var (c, cell) in cells.Where(kv => kv.Value.Kind != PlanCellKind.Stair))
                Add(BlockRole.Floor, A(c, cell.Floor));
            foreach (var (c, cell) in cells.Where(kv => kv.Value.Kind == PlanCellKind.Stair))
                Add(BlockRole.Stair, A(c, cell.Floor), cell.StairUp == PlusV);

            foreach (var (c, cell) in cells.Where(kv => kv.Value.Kind != PlanCellKind.Stair))
            {
                int f = cell.Floor;
                var left = DropLayers(plan, c, MinusU, f);
                var right = DropLayers(plan, c, MinusV, f);
                for (int t = 0; t <= f; t++)
                {
                    bool l1 = left.Contains(t), r1 = right.Contains(t);
                    if (l1 && r1) Add(BlockRole.Corner, A(c, t));
                    if (l1) Edge(BlockRole.WallLeft, A(c, t), PlusV, Vector2Int.zero, r1);
                    if (r1) Edge(BlockRole.WallRight, A(c, t), PlusU, Vector2Int.zero, l1);
                }

                bool fenceLeft = f >= 1 && left.Contains(f), fenceRight = f >= 1 && right.Contains(f);
                if (fenceLeft) Edge(BlockRole.FenceLeft, A(c, f), PlusV, Vector2Int.zero, false);
                if (fenceRight) Edge(BlockRole.FenceRight, A(c, f), PlusU, Vector2Int.zero, fenceLeft);

                if (options.BackWall && f == top)
                {
                    bool backRight = !plan.Cells.ContainsKey(c + PlusU), backLeft = !plan.Cells.ContainsKey(c + PlusV);
                    if (backRight) Edge(BlockRole.BackWallRight, A(c, f), PlusV, new Vector2Int(k, 0), false);
                    if (backLeft) Edge(BlockRole.BackWallLeft, A(c, f), PlusU, new Vector2Int(0, k), false);
                }
            }

            if (options.ZoneFences)
                foreach (var (a, b) in plan.FenceEdges)
                {
                    var cb = plan.Cells[b];
                    bool alongV = b - a == PlusU;
                    Edge(alongV ? BlockRole.FenceLeft : BlockRole.FenceRight, A(b, cb.Floor), alongV ? PlusV : PlusU, Vector2Int.zero, false);
                }

            return result;
        }

        // Các lớp tường cần ở mép (c, c+dir): tầng t mà mặt đứng lộ ra. Rỗng nếu bên kia cao bằng / hơn hoặc là cầu thang nối vào c.
        private static HashSet<int> DropLayers(TerrainPlan plan, Vector2Int c, Vector2Int dir, int f)
        {
            var layers = new HashSet<int>();
            var n = c + dir;
            int g = -1;
            if (plan.Cells.TryGetValue(n, out var other))
            {
                if (other.Kind == PlanCellKind.Stair && StairConnects(n, other, c, f)) return layers;
                g = other.Floor;
            }

            if (g >= f) return layers;
            for (int t = Math.Max(g + 1, 0); t <= f; t++) layers.Add(t);
            return layers;
        }

        private static bool StairConnects(Vector2Int stairCell, PlanCell stair, Vector2Int c, int f) =>
            (stairCell + stair.StairUp == c && stair.Floor + 1 == f) || (stairCell - stair.StairUp == c && stair.Floor == f);
    }
}
