using System.Collections.Generic;
using System.Linq;
using HeroTower.Editor.GraphToMap;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.GraphToMap
{
    public class TerrainBlockPlannerTests
    {
        private const int K = 2, L = 2;

        private static Vector2Int C(int u, int v) => new(u, v);

        private static int? Slot(BlockRole r) => r == BlockRole.Floor ? 0 : r is BlockRole.FenceLeft or BlockRole.FenceRight ? 3 : 2;

        private static BlockPlan Run(TerrainPlan p, bool zoneFences = true, bool backWall = false)
        {
            p.BuildZones();
            return TerrainBlockPlanner.Plan(p, K, L, Slot, new BlockPlanOptions { ZoneFences = zoneFences, BackWall = backWall });
        }

        private static void Node(TerrainPlan p, string label, Vector2Int c, int floor)
        {
            p.Cells[c] = new PlanCell { Floor = floor, Kind = PlanCellKind.Node, NodeLabel = label };
            p.NodeCells[label] = new List<Vector2Int> { c };
        }

        private static IEnumerable<BlockSpec> Of(BlockPlan b, BlockRole r) => b.Blocks.Where(x => x.Role == r);

        private static void AssertUnique(BlockPlan b) =>
            Assert.AreEqual(b.Blocks.Count, b.Blocks.Select(x => (x.Cell, Slot(x.Role))).Distinct().Count(), "trùng (ô, slot)");

        [Test]
        public void Plan_FlatTwoCells_TwoFloorsOnlyAndFrontWalls()
        {
            var p = new TerrainPlan();
            Node(p, "A", C(0, 0), 0);
            p.Cells[C(1, 0)] = new PlanCell { Floor = 0, Kind = PlanCellKind.Floor };
            var b = Run(p);
            CollectionAssert.AreEquivalent(new[] { C(0, 0), C(2, 0) }, Of(b, BlockRole.Floor).Select(x => x.Cell));
            CollectionAssert.AreEquivalent(new[] { C(0, 1) }, Of(b, BlockRole.WallLeft).Select(x => x.Cell));
            CollectionAssert.AreEquivalent(new[] { C(1, 0), C(2, 0), C(3, 0) }, Of(b, BlockRole.WallRight).Select(x => x.Cell));
            CollectionAssert.AreEquivalent(new[] { C(0, 0) }, Of(b, BlockRole.Corner).Select(x => x.Cell));
            Assert.IsEmpty(Of(b, BlockRole.FenceLeft).Concat(Of(b, BlockRole.FenceRight)));
            AssertUnique(b);
        }

        private static TerrainPlan StairPlan(Vector2Int up)
        {
            var p = new TerrainPlan();
            Node(p, "A", C(0, 0), 0);
            p.Cells[up] = new PlanCell { Floor = 0, Kind = PlanCellKind.Stair, StairUp = up };
            Node(p, "B", up * 2, 1);
            p.Routes[("A", "B")] = new List<Vector2Int> { C(0, 0), up, up * 2 };
            return p;
        }

        [Test]
        public void Plan_StairBetweenFloors_HasStairNoFenceOnStairEdge()
        {
            var b = Run(StairPlan(C(1, 0)));
            var stair = Of(b, BlockRole.Stair).Single();
            Assert.AreEqual(C(2, 0), stair.Cell);
            Assert.IsFalse(stair.FlipX);
            var bAnchor = C(2 * K + L, L);
            var stairEdge = Enumerable.Range(0, K).Select(i => bAnchor + new Vector2Int(0, i)).ToList();
            Assert.IsFalse(b.Blocks.Any(x => x.Role is BlockRole.FenceLeft or BlockRole.WallLeft && stairEdge.Contains(x.Cell)), "mép có cầu thang không có tường / lan can");
            Assert.IsTrue(Of(b, BlockRole.FenceRight).Any(), "mép còn lại (rơi xuống) có lan can");
            AssertUnique(b);
        }

        [Test]
        public void Plan_StairUpV_FlipX()
        {
            var b = Run(StairPlan(C(0, 1)));
            Assert.IsTrue(Of(b, BlockRole.Stair).Single().FlipX);
        }

        [Test]
        public void Plan_TwoFloorDrop_StacksWallsOnDistinctCells()
        {
            var p = new TerrainPlan();
            Node(p, "A", C(0, 0), 2);
            var b = Run(p);
            Assert.AreEqual(3, Of(b, BlockRole.Corner).Count());
            Assert.AreEqual(3 * (K - 1), Of(b, BlockRole.WallLeft).Count());
            Assert.AreEqual(3 * (K - 1), Of(b, BlockRole.WallRight).Count());
            CollectionAssert.AreEquivalent(new[] { C(0, 0), C(2, 2), C(4, 4) }, Of(b, BlockRole.Corner).Select(x => x.Cell));
            AssertUnique(b);
        }

        [Test]
        public void Plan_CornerWhenBothFrontEdgesWalled()
        {
            var p = new TerrainPlan();
            Node(p, "A", C(0, 0), 0);
            Node(p, "B", C(-1, 0), 0);
            p.Routes[("A", "B")] = new List<Vector2Int> { C(0, 0), C(-1, 0) };
            var b = Run(p);
            CollectionAssert.AreEquivalent(new[] { C(-2, 0) }, Of(b, BlockRole.Corner).Select(x => x.Cell), "A chỉ có mép −v trống ⇒ không góc");
        }

        [Test]
        public void Plan_FenceSkipsStairEdge()
        {
            var b = Run(StairPlan(C(0, 1)));
            var bAnchor = C(L, 2 * K + L);
            var stairEdge = Enumerable.Range(0, K).Select(i => bAnchor + new Vector2Int(i, 0)).ToList();
            Assert.IsFalse(b.Blocks.Any(x => x.Role is BlockRole.FenceRight or BlockRole.WallRight or BlockRole.Corner && stairEdge.Contains(x.Cell)));
        }

        [Test]
        public void Plan_ZoneFenceToggle()
        {
            TerrainPlan Make()
            {
                var p = new TerrainPlan();
                Node(p, "A", C(0, 0), 0);
                Node(p, "B", C(1, 0), 0);
                return p;
            }

            var on = Run(Make(), zoneFences: true);
            var off = Run(Make(), zoneFences: false);
            Assert.AreEqual(K, Of(on, BlockRole.FenceLeft).Count());
            Assert.IsEmpty(Of(off, BlockRole.FenceLeft));
            CollectionAssert.AreEquivalent(new[] { C(2, 0), C(2, 1) }, Of(on, BlockRole.FenceLeft).Select(x => x.Cell));
        }

        [Test]
        public void Plan_BackWallOnlyOnTopFloor()
        {
            var p = new TerrainPlan();
            Node(p, "A", C(0, 0), 0);
            Node(p, "B", C(5, 5), 1);
            var b = Run(p, backWall: true);
            var back = b.Blocks.Where(x => x.Role is BlockRole.BackWallLeft or BlockRole.BackWallRight).ToList();
            Assert.AreEqual(2 * K, back.Count);
            var top = C(5 * K + L, 5 * K + L);
            Assert.IsTrue(back.All(x => x.Cell.x >= top.x && x.Cell.y >= top.y));
            AssertUnique(b);
        }

        [Test]
        public void Plan_Duplicate_ReportedNotDuplicated()
        {
            var p = new TerrainPlan();
            Node(p, "A", C(0, 0), 1);
            Node(p, "B", C(1, 1), 0);
            var b = Run(p);
            Assert.IsTrue(b.Report.Any(x => x.Contains("Trùng ô")), string.Join(" | ", b.Report));
            AssertUnique(b);
        }

        [Test]
        public void Plan_Sample81_NoDuplicateCellSlot()
        {
            var cfg = GraphToMapConfigSO.LoadDefault();
            var r = GraphToMapPipeline.Run(GraphToMapSamples.Level81, new GraphToMapOptions { Seed = 1 }, cfg);
            Assert.IsTrue(r.Ok, string.Join("\n", r.Report));
            var b = TerrainBlockPlanner.Plan(r.Layout.Plan, cfg.fineCellsPerCoarse, cfg.floorLiftCells, Slot, new BlockPlanOptions());
            AssertUnique(b);
            Assert.AreEqual(r.Layout.Plan.Cells.Values.Count(c => c.Kind != PlanCellKind.Stair), Of(b, BlockRole.Floor).Count());
            Assert.IsFalse(b.Report.Any(x => x.Contains("Trùng ô") && x.Contains("Floor")), string.Join(" | ", b.Report));
        }

        [Test]
        public void Plan_LowerWallLayerUnderNearerPlate_Skipped()
        {
            var p = new TerrainPlan();
            Node(p, "A", C(1, 1), 2);
            Node(p, "B", C(0, 0), 1);
            var b = Run(p);
            Assert.IsFalse(b.Report.Any(x => x.Contains("Trùng ô")), string.Join(" | ", b.Report));
            AssertUnique(b);
        }

        [Test]
        public void Plan_MissingCorner_WallsCoverCornerCell()
        {
            var p = new TerrainPlan();
            Node(p, "A", C(0, 0), 0);
            p.BuildZones();
            var b = TerrainBlockPlanner.Plan(p, K, L, r => r == BlockRole.Corner ? null : Slot(r), new BlockPlanOptions());
            Assert.IsEmpty(Of(b, BlockRole.Corner));
            Assert.IsTrue(b.Blocks.Any(x => x.Role is BlockRole.WallLeft or BlockRole.WallRight && x.Cell == C(0, 0)), "góc phải được tường lấp");
        }

        [Test]
        public void Plan_MissingRole_ReportedAndNotReserved()
        {
            var p = new TerrainPlan();
            Node(p, "A", C(0, 0), 2);
            p.BuildZones();
            var b = TerrainBlockPlanner.Plan(p, K, L, r => r == BlockRole.FenceLeft ? null : Slot(r), new BlockPlanOptions());
            Assert.IsEmpty(Of(b, BlockRole.FenceLeft));
            Assert.IsTrue(b.Report.Any(x => x.Contains("thiếu khối cho FenceLeft")), string.Join(" | ", b.Report));
            CollectionAssert.Contains(Of(b, BlockRole.FenceRight).Select(x => x.Cell).ToList(), C(4, 4));
        }
    }
}
