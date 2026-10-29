using System;
using System.Collections.Generic;
using System.Linq;
using HeroTower.Editor.LevelGenerator;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.LevelGenerator
{
    public class GenGraphBuilderTests
    {
        private static IEnumerable<(GenMap map, GenShape shape, int n, int seed)> Maps()
        {
            foreach (GenShape shape in Enum.GetValues(typeof(GenShape)))
            foreach (int n in new[] { 7, 18, 33 })
            for (int seed = 1; seed <= 20; seed++)
            {
                var request = new GenRequest { NodeCount = n, Shape = shape };
                yield return (GenGraphBuilder.Build(request, new System.Random(seed)), shape, n, seed);
            }
        }

        private static List<(string a, string b)> Edges(GenMap m) =>
            m.Nodes.Values.SelectMany(x => x.Neighbors.Where(y => string.CompareOrdinal(x.Id, y) < 0).Select(y => (x.Id, y))).ToList();

        [Test]
        public void Build_HasExactNodeCount()
        {
            foreach (var (m, _, n, seed) in Maps())
                Assert.AreEqual(n, m.Nodes.Count, $"seed {seed}");
        }

        [Test]
        public void Build_IsConnected()
        {
            foreach (var (m, _, n, seed) in Maps())
                Assert.AreEqual(n, GenGraphBuilder.Distances(m, false).Count, $"seed {seed}");
        }

        [Test]
        public void Build_NoSharedCells()
        {
            foreach (var (m, _, n, seed) in Maps())
                Assert.AreEqual(n, m.Nodes.Values.Select(x => x.Cell).Distinct().Count(), $"seed {seed}");
        }

        [Test]
        public void Build_EdgesAreGridSteps()
        {
            foreach (var (m, _, _, seed) in Maps())
            foreach (var (a, b) in Edges(m))
            {
                var d = m.Nodes[b].Cell - m.Nodes[a].Cell;
                bool diagonal = Mathf.Abs(d.x) == 1 && Mathf.Abs(d.y) == 1;
                bool horizontal = Mathf.Abs(d.x) == 2 && d.y == 0;
                Assert.IsTrue(diagonal || horizontal, $"seed {seed}: {a}-{b} = {d}");
            }
        }

        [Test]
        public void Build_NoCrossingEdges()
        {
            foreach (var (m, _, _, seed) in Maps())
            {
                var edges = Edges(m);
                for (int i = 0; i < edges.Count; i++)
                for (int j = i + 1; j < edges.Count; j++)
                {
                    var (a, b) = edges[i];
                    var (c, d) = edges[j];
                    if (a == c || a == d || b == c || b == d) continue;
                    Assert.IsFalse(GenGraphBuilder.SegmentsCross(m.Nodes[a].Cell, m.Nodes[b].Cell, m.Nodes[c].Cell, m.Nodes[d].Cell),
                        $"seed {seed}: {a}-{b} x {c}-{d}");
                }
            }
        }

        [Test]
        public void Build_GoalIsFarthest()
        {
            foreach (var (m, _, _, seed) in Maps())
            {
                var dist = GenGraphBuilder.Distances(m, false);
                Assert.AreEqual(dist.Values.Max(), dist[m.GoalId], $"seed {seed}");
            }
        }

        [Test]
        public void Build_StartIsNode1()
        {
            foreach (var (m, _, n, seed) in Maps())
            {
                Assert.AreEqual("Node_1", m.StartId);
                CollectionAssert.AreEquivalent(Enumerable.Range(1, n).Select(i => "Node_" + i), m.Nodes.Keys, $"seed {seed}");
            }
        }

        [Test]
        public void Build_CyclesMatchShape()
        {
            foreach (var (m, shape, n, seed) in Maps())
            {
                int cycles = GenGraphBuilder.Cycles(m);
                if (shape == GenShape.Straight) Assert.LessOrEqual(cycles, 1, $"seed {seed} n {n}");
                if (shape == GenShape.Branchy && n >= 18) Assert.GreaterOrEqual(cycles, 3, $"seed {seed} n {n}");
            }
        }

        [Test]
        public void Build_SameSeedSameMap()
        {
            var request = new GenRequest { NodeCount = 20, Shape = GenShape.Branchy };
            var a = GenGraphBuilder.Build(request, new System.Random(7));
            var b = GenGraphBuilder.Build(request, new System.Random(7));
            foreach (var node in a.Nodes.Values)
            {
                Assert.AreEqual(node.Cell, b.Nodes[node.Id].Cell);
                CollectionAssert.AreEqual(node.Neighbors, b.Nodes[node.Id].Neighbors);
            }
        }

        [Test]
        public void Neighbors_AreSymmetric()
        {
            foreach (var (m, _, _, seed) in Maps())
            foreach (var node in m.Nodes.Values)
            foreach (var other in node.Neighbors)
                Assert.Contains(node.Id, m.Nodes[other].Neighbors, $"seed {seed}");
        }
    }
}
