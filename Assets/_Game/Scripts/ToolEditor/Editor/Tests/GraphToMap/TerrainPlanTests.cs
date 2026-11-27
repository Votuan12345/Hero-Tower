using System.Collections.Generic;
using System.Linq;
using HeroTower.Editor.GraphToMap;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.GraphToMap
{
    public class TerrainPlanTests
    {
        private static Vector2Int C(int u, int v) => new(u, v);

        private static void AddNode(TerrainPlan p, string label, Vector2Int cell, int floor)
        {
            p.Cells[cell] = new PlanCell { Floor = floor, Kind = PlanCellKind.Node, NodeLabel = label };
            p.NodeCells[label] = new List<Vector2Int> { cell };
        }

        private static void AddFloor(TerrainPlan p, Vector2Int cell, int floor) =>
            p.Cells[cell] = new PlanCell { Floor = floor, Kind = PlanCellKind.Floor };

        private static void AddStair(TerrainPlan p, Vector2Int cell, int floor, Vector2Int up) =>
            p.Cells[cell] = new PlanCell { Floor = floor, Kind = PlanCellKind.Stair, StairUp = up };

        private static TerrainPlan Straight()
        {
            var p = new TerrainPlan();
            AddNode(p, "A", C(0, 0), 0);
            AddFloor(p, C(1, 0), 0);
            AddNode(p, "B", C(2, 0), 0);
            p.Routes[("A", "B")] = new List<Vector2Int> { C(0, 0), C(1, 0), C(2, 0) };
            return p;
        }

        private static string Dump(List<string> v) => string.Join(" | ", v);

        [Test]
        public void Validate_StraightSameFloorRoute_Ok()
        {
            var v = Straight().Validate();
            Assert.IsEmpty(v, Dump(v));
        }

        [Test]
        public void Validate_DiagonalStep_Fails()
        {
            var p = new TerrainPlan();
            AddNode(p, "A", C(0, 0), 0);
            AddNode(p, "B", C(1, 1), 0);
            p.Routes[("A", "B")] = new List<Vector2Int> { C(0, 0), C(1, 1) };
            Assert.AreEqual(1, p.Validate().Count, Dump(p.Validate()));
        }

        [Test]
        public void Validate_FloorJumpWithoutStair_Fails()
        {
            var p = new TerrainPlan();
            AddNode(p, "A", C(0, 0), 0);
            AddNode(p, "B", C(1, 0), 1);
            p.Routes[("A", "B")] = new List<Vector2Int> { C(0, 0), C(1, 0) };
            Assert.IsNotEmpty(p.Validate());
        }

        [Test]
        public void Validate_StairUpBackward_Ok()
        {
            var p = new TerrainPlan();
            AddNode(p, "A", C(0, 0), 0);
            AddStair(p, C(1, 0), 0, C(1, 0));
            AddNode(p, "B", C(2, 0), 1);
            p.Routes[("A", "B")] = new List<Vector2Int> { C(0, 0), C(1, 0), C(2, 0) };
            var v = p.Validate();
            Assert.IsEmpty(v, Dump(v));
        }

        [Test]
        public void Validate_StairReversedRouteDirection_Ok()
        {
            var p = new TerrainPlan();
            AddNode(p, "A", C(0, 0), 0);
            AddStair(p, C(1, 0), 0, C(1, 0));
            AddNode(p, "B", C(2, 0), 1);
            p.Routes[("B", "A")] = new List<Vector2Int> { C(2, 0), C(1, 0), C(0, 0) };
            var v = p.Validate();
            Assert.IsEmpty(v, Dump(v));
        }

        [Test]
        public void Validate_StairFacingFront_Fails()
        {
            var p = new TerrainPlan();
            AddNode(p, "A", C(0, 0), 0);
            AddStair(p, C(-1, 0), 0, C(-1, 0));
            AddNode(p, "B", C(-2, 0), 1);
            p.Routes[("A", "B")] = new List<Vector2Int> { C(0, 0), C(-1, 0), C(-2, 0) };
            Assert.IsNotEmpty(p.Validate());
        }

        [Test]
        public void Validate_StairEnteredFromSide_Fails()
        {
            var p = new TerrainPlan();
            AddNode(p, "A", C(1, -1), 0);
            AddStair(p, C(1, 0), 0, C(1, 0));
            AddNode(p, "B", C(2, 0), 1);
            p.Routes[("A", "B")] = new List<Vector2Int> { C(1, -1), C(1, 0), C(2, 0) };
            Assert.IsNotEmpty(p.Validate());
        }

        [Test]
        public void Validate_HigherFloorInFront_Fails()
        {
            var p = new TerrainPlan();
            AddNode(p, "A", C(0, 0), 1);
            AddFloor(p, C(1, 0), 1);
            AddNode(p, "B", C(2, 0), 1);
            p.Routes[("A", "B")] = new List<Vector2Int> { C(0, 0), C(1, 0), C(2, 0) };
            AddFloor(p, C(0, 1), 0);
            p.Cells[C(0, 1)].Zone = -1;
            var v = p.Validate();
            Assert.IsEmpty(v, "Ô lạc khác khu chỉ là cảnh báo: " + Dump(v));
            Assert.IsNotEmpty(p.Warnings);

            p.Cells[C(1, 0)].Floor = 0;
            Assert.IsTrue(p.Validate().Any(x => x.Contains("phía sau")), Dump(p.Validate()));
        }

        [Test]
        public void Validate_ProjectedOverlap_Fails()
        {
            var p = new TerrainPlan();
            AddNode(p, "A", C(0, 0), 1);
            AddNode(p, "B", C(1, 1), 0);
            Assert.IsTrue(p.Validate().Any(x => x.Contains("trùng chỗ")), Dump(p.Validate()));
        }

        [Test]
        public void Validate_SameSideDifferentScreenRow_Ok()
        {
            var p = new TerrainPlan();
            AddNode(p, "A", C(0, 0), 1);
            AddNode(p, "B", C(2, 2), 0);
            Assert.IsFalse(p.Validate().Any(x => x.Contains("trùng chỗ")), Dump(p.Validate()));
        }

        [Test]
        public void Validate_TwoZonesShareCell_Fails()
        {
            var p = new TerrainPlan();
            AddNode(p, "A", C(0, 0), 0);
            AddFloor(p, C(1, 0), 0);
            AddNode(p, "B", C(2, 0), 0);
            AddNode(p, "C", C(1, -1), 0);
            AddNode(p, "D", C(1, 1), 0);
            p.Routes[("A", "B")] = new List<Vector2Int> { C(0, 0), C(1, 0), C(2, 0) };
            p.Routes[("C", "D")] = new List<Vector2Int> { C(1, -1), C(1, 0), C(1, 1) };
            Assert.IsTrue(p.Validate().Any(x => x.Contains("(1,0)")), Dump(p.Validate()));
        }

        [Test]
        public void Validate_RoutePassesThroughOtherNode_Fails()
        {
            var p = Straight();
            p.Cells[C(1, 0)] = new PlanCell { Floor = 0, Kind = PlanCellKind.Node, NodeLabel = "X" };
            p.NodeCells["X"] = new List<Vector2Int> { C(1, 0) };
            Assert.IsNotEmpty(p.Validate());
        }

        [Test]
        public void BuildZones_AdjacentUnlinkedNodes_HaveFence()
        {
            var p = new TerrainPlan();
            AddNode(p, "A", C(0, 0), 0);
            AddNode(p, "B", C(0, 1), 0);
            p.BuildZones();
            Assert.AreNotEqual(p.Cells[C(0, 0)].Zone, p.Cells[C(0, 1)].Zone);
            Assert.IsTrue(p.FenceEdges.Any(e => (e.a == C(0, 0) && e.b == C(0, 1)) || (e.a == C(0, 1) && e.b == C(0, 0))));
        }

        [Test]
        public void BuildZones_StairSplitsZones()
        {
            var p = new TerrainPlan();
            AddNode(p, "A", C(0, 0), 0);
            AddStair(p, C(1, 0), 0, C(1, 0));
            AddNode(p, "B", C(2, 0), 1);
            p.Routes[("A", "B")] = new List<Vector2Int> { C(0, 0), C(1, 0), C(2, 0) };
            p.BuildZones();
            Assert.AreNotEqual(p.Cells[C(0, 0)].Zone, p.Cells[C(2, 0)].Zone);
            Assert.AreEqual(-1, p.Cells[C(1, 0)].Zone);
        }

        [Test]
        public void FillFloors_FillsInsideZone()
        {
            var p = new TerrainPlan();
            AddNode(p, "A", C(0, 0), 0);
            AddFloor(p, C(1, 0), 0);
            AddNode(p, "B", C(1, 1), 0);
            p.Routes[("A", "B")] = new List<Vector2Int> { C(0, 0), C(1, 0), C(1, 1) };
            p.BuildZones();
            p.FillFloors();
            Assert.IsTrue(p.Cells.ContainsKey(C(0, 1)));
            Assert.AreEqual(p.Cells[C(0, 0)].Zone, p.Cells[C(0, 1)].Zone);
            Assert.IsEmpty(p.Validate(), Dump(p.Validate()));
        }

        [Test]
        public void FillFloors_DoesNotMergeZones()
        {
            var p = new TerrainPlan();
            AddNode(p, "A", C(0, 0), 0);
            AddFloor(p, C(1, 0), 0);
            AddNode(p, "B", C(2, 0), 0);
            AddNode(p, "C", C(0, 2), 0);
            AddFloor(p, C(1, 2), 0);
            AddNode(p, "D", C(2, 2), 0);
            p.Routes[("A", "B")] = new List<Vector2Int> { C(0, 0), C(1, 0), C(2, 0) };
            p.Routes[("C", "D")] = new List<Vector2Int> { C(0, 2), C(1, 2), C(2, 2) };
            p.BuildZones();
            p.FillFloors();
            Assert.IsFalse(p.Cells.ContainsKey(C(1, 1)));
        }
    }
}
