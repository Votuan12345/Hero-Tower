using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using HeroTower.Editor.GraphToMap;
using HeroTower.Editor.LevelGenerator;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.GraphToMap
{
    public class GridLayouterTests
    {
        private static (GraphSpec spec, FloorResult floors) Prepare(string text)
        {
            var r = GraphSpecParser.Parse(text);
            Assert.IsTrue(r.Ok, string.Join("\n", r.Errors));
            var f = FloorAssigner.Assign(r.Spec);
            Assert.IsTrue(f.Ok, string.Join("\n", f.Errors));
            return (r.Spec, f);
        }

        private static LayoutResult Run(string text, int seed)
        {
            var (spec, f) = Prepare(text);
            return GridLayouter.Layout(spec, f, new LayoutOptions { Seed = seed });
        }

        private static string Dump(LayoutResult r) => string.Join(" | ", r.Errors);

        [Test]
        public void Layout_SampleLevel81_Succeeds()
        {
            var r = Run(GraphToMapSamples.Level81, 1);
            Assert.IsTrue(r.Ok, Dump(r));
            Assert.IsEmpty(r.Plan.Validate(), string.Join(" | ", r.Plan.Validate()));
            Assert.AreEqual(13, r.Plan.NodeCells.Count);
            Assert.AreEqual(19, r.Plan.Routes.Count);
        }

        [Test]
        public void Layout_HighDegreeNodeGetsRoom()
        {
            var r = Run(GraphToMapSamples.Level81, 1);
            Assert.IsTrue(r.Ok, Dump(r));
            Assert.AreEqual(4, r.Plan.NodeCells["S"].Count);
            Assert.AreEqual(1, r.Plan.NodeCells["E1"].Count);
            Assert.AreEqual(1, r.Plan.NodeCells["BOSS"].Count);
        }

        [Test]
        public void Layout_GoalIsDeepest()
        {
            var r = Run(GraphToMapSamples.Level81, 1);
            Assert.IsTrue(r.Ok, Dump(r));
            int goal = r.Plan.NodeCells["BOSS"].Max(TerrainPlan.Depth);
            foreach (var (label, cells) in r.Plan.NodeCells.Where(kv => kv.Key != "BOSS"))
                Assert.LessOrEqual(cells.Max(TerrainPlan.Depth), goal, label);
        }

        [Test]
        public void Layout_PinnedNodeKeepsCell()
        {
            var (spec, f) = Prepare(GraphToMapSamples.Level81);
            var expected = GridLayouter.InitialCells(spec, f)["BOSS"];
            foreach (int seed in new[] { 1, 2, 3 })
            {
                var r = GridLayouter.Layout(spec, f, new LayoutOptions { Seed = seed });
                Assert.IsTrue(r.Ok, Dump(r));
                Assert.AreEqual(expected, r.Plan.NodeCells["BOSS"][0], $"seed {seed}");
            }
        }

        [Test]
        public void Layout_KeepsSideOrderWithinFloor()
        {
            var r = Run("level 1\nS start @ 0,4\nA enemy 1 @ 1,1\nB enemy 1 @ 1,7\nBOSS boss 5 @ 2,4\nS-A S-B A-BOSS B-BOSS", 1);
            Assert.IsTrue(r.Ok, Dump(r));
            Assert.AreEqual(r.Plan.NodeFloor("A"), r.Plan.NodeFloor("B"));
            Assert.Less(TerrainPlan.Side(r.Plan.NodeCells["A"][0]), TerrainPlan.Side(r.Plan.NodeCells["B"][0]));
        }

        private static GraphSpec FromGenerator(int seed, int nodes)
        {
            var map = GenGraphBuilder.Build(new GenRequest { NodeCount = nodes, Shape = GenShape.Medium }, new System.Random(seed));
            var dist = GenGraphBuilder.Distances(map, false);
            string goal = dist.Where(kv => kv.Key != map.StartId).OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).First().Key;
            var spec = new GraphSpec { Level = 900 + seed };
            foreach (var n in map.Nodes.Values)
                spec.Nodes.Add(new SpecNode
                {
                    Label = n.Id, IsStart = n.Id == map.StartId,
                    Kind = n.Id == goal ? GenEntityKind.Boss : n.Id == map.StartId ? GenEntityKind.None : GenEntityKind.Enemy, Value = 1,
                });
            foreach (var n in map.Nodes.Values)
                foreach (var m in n.Neighbors.Where(m => string.CompareOrdinal(n.Id, m) < 0))
                    spec.Edges.Add((n.Id, m));
            spec.GoalLabel = goal;
            return spec;
        }

        [Test]
        public void Layout_RandomPlanarGraphs_Valid()
        {
            int ok = 0;
            var failed = new List<string>();
            for (int seed = 1; seed <= 10; seed++)
            {
                var spec = FromGenerator(seed, 8 + (seed * 7) % 18);
                var f = FloorAssigner.Assign(spec);
                Assert.IsTrue(f.Ok, string.Join("\n", f.Errors));
                var r = GridLayouter.Layout(spec, f, new LayoutOptions { Seed = 1 });
                if (r.Ok && r.Plan.Validate().Count == 0) ok++;
                else failed.Add($"seed {seed} ({spec.Nodes.Count} node): {Dump(r)}");
            }

            Assert.GreaterOrEqual(ok, 9, string.Join("\n", failed));
        }

        [Test]
        public void Layout_K33_ReportsError()
        {
            var text = "level 1\nA1 start\nA2 enemy 1\nA3 enemy 1\nB1 boss 9\nB2 enemy 1\nB3 enemy 1\n" +
                       "A1-B1 A1-B2 A1-B3 A2-B1 A2-B2 A2-B3 A3-B1 A3-B2 A3-B3";
            var sw = Stopwatch.StartNew();
            var r = Run(text, 1);
            sw.Stop();
            Assert.IsFalse(r.Ok);
            Assert.IsNotEmpty(r.Errors);
            Assert.Less(sw.ElapsedMilliseconds, 10000);
        }

        [Test]
        public void Score_PenalisesOcclusionWarnings()
        {
            var (spec, _) = Prepare("level 1\nS start\nBOSS boss 5\nS-BOSS");
            TerrainPlan Make(bool stray)
            {
                var p = new TerrainPlan();
                p.Cells[new Vector2Int(0, 0)] = new PlanCell { Floor = 1, Kind = PlanCellKind.Node, NodeLabel = "S" };
                p.NodeCells["S"] = new List<Vector2Int> { new(0, 0) };
                p.Cells[new Vector2Int(-1, 0)] = new PlanCell { Floor = 1, Kind = PlanCellKind.Node, NodeLabel = "BOSS" };
                p.NodeCells["BOSS"] = new List<Vector2Int> { new(-1, 0) };
                p.Routes[("S", "BOSS")] = new List<Vector2Int> { new(0, 0), new(-1, 0) };
                if (stray) p.Cells[new Vector2Int(0, 1)] = new PlanCell { Floor = 0, Kind = PlanCellKind.Floor };
                p.Validate();
                return p;
            }

            var clean = Make(false);
            var hidden = Make(true);
            Assert.IsNotEmpty(hidden.Warnings);
            Assert.GreaterOrEqual(GridLayouter.Score(spec, hidden) - GridLayouter.Score(spec, clean), 4f);
        }

        [Test]
        public void Layout_SameSeedSameResult()
        {
            var a = Run(GraphToMapSamples.Level81, 7);
            var b = Run(GraphToMapSamples.Level81, 7);
            Assert.IsTrue(a.Ok && b.Ok);
            foreach (var label in a.Plan.NodeCells.Keys)
                CollectionAssert.AreEqual(a.Plan.NodeCells[label], b.Plan.NodeCells[label], label);
            foreach (var key in a.Plan.Routes.Keys)
                CollectionAssert.AreEqual(a.Plan.Routes[key], b.Plan.Routes[key], key.ToString());
        }

        [Test]
        public void Layout_Sample_UnderTwoSeconds()
        {
            var (spec, f) = Prepare(GraphToMapSamples.Level81);
            var sw = Stopwatch.StartNew();
            GridLayouter.Layout(spec, f, new LayoutOptions { Seed = 1 });
            Assert.Less(sw.ElapsedMilliseconds, 2000);
        }
    }
}
