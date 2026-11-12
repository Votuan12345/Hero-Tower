using System.Linq;
using HeroTower.Editor.GraphToMap;
using HeroTower.Editor.LevelGenerator;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.GraphToMap
{
    public class GraphToMapPipelineTests
    {
        private static GraphToMapResult Run(string text) =>
            GraphToMapPipeline.Run(text, new GraphToMapOptions { Seed = 1 }, GraphToMapConfigSO.LoadDefault());

        [Test]
        public void Run_Sample_Ok()
        {
            var r = Run(GraphToMapSamples.Level81);
            Assert.IsTrue(r.Ok, string.Join("\n", r.Report));
            Assert.AreEqual(13, r.Map.Nodes.Count);
            Assert.AreEqual("Node_1", r.Map.StartId);
            Assert.AreEqual("Node_1", r.NodeIdByLabel["S"]);
            Assert.AreEqual(r.NodeIdByLabel["BOSS"], r.Map.GoalId);
            Assert.AreEqual(81, r.Request.LevelNumber);
            Assert.AreEqual(100, r.Request.StartPower);
            Assert.AreEqual(HeroTower.Shared.EnemyTheme.Goblin, r.Map.Theme);
        }

        [Test]
        public void Run_MapCarriesValuesAndKinds()
        {
            var r = Run(GraphToMapSamples.Level81);
            var boss = r.Map.Nodes[r.NodeIdByLabel["BOSS"]];
            Assert.AreEqual(GenEntityKind.Boss, boss.Kind);
            Assert.AreEqual(28, boss.Value);
            var trap = r.Map.Nodes[r.NodeIdByLabel["X1_2"]];
            Assert.AreEqual(GenEntityKind.BombTrap, trap.Kind);
            Assert.AreEqual(4, trap.Value);
            Assert.AreEqual(GenEntityKind.None, r.Map.Nodes["Node_1"].Kind);
        }

        [Test]
        public void Run_NeighborsMirrorEdges()
        {
            var r = Run(GraphToMapSamples.Level81);
            Assert.AreEqual(38, r.Map.Nodes.Values.Sum(n => n.Neighbors.Count));
            foreach (var n in r.Map.Nodes.Values)
                foreach (var m in n.Neighbors)
                    Assert.Contains(n.Id, r.Map.Nodes[m].Neighbors);
        }

        [Test]
        public void Run_WaypointsFollowRoute()
        {
            var cfg = GraphToMapConfigSO.LoadDefault();
            var r = Run(GraphToMapSamples.Level81);
            float step = new Vector2(cfg.PlateStepX, cfg.PlateStepY).magnitude;
            float maxJump = Mathf.Sqrt(step * step + cfg.FloorHeight * cfg.FloorHeight) * 1.01f;
            Assert.AreEqual(19, r.Waypoints.Count);
            foreach (var ((la, lb), route) in r.Layout.Plan.Routes)
            {
                var wps = r.Waypoints[(r.NodeIdByLabel[la], r.NodeIdByLabel[lb])];
                Assert.AreEqual(route.Count - 2, wps.Count, $"{la}-{lb}");
                for (int i = 1; i < wps.Count; i++)
                    Assert.LessOrEqual(Vector3.Distance(wps[i - 1], wps[i]), maxJump, $"{la}-{lb} #{i}");
            }
        }

        [Test]
        public void Run_HigherFloorIsHigherOnScreen()
        {
            var r = Run(GraphToMapSamples.Level81);
            Assert.Greater(r.NodePositions[r.NodeIdByLabel["BOSS"]].y, r.NodePositions["Node_1"].y);
        }

        [Test]
        public void Run_ParseError_NoMapNoException()
        {
            var r = Run("level 1\nS start\nE1 foo 3\n");
            Assert.IsFalse(r.Ok);
            Assert.IsNull(r.Map);
            Assert.IsNotEmpty(r.Report);
        }

        [Test]
        public void Run_ReportsWeakerEnemyWarning()
        {
            var r = Run("level 1\nfloors 4\nS start\nE1 enemy 20 floor=1\nE2 enemy 10 floor=2\nBOSS boss 30\nS-E1 E1-E2 E2-BOSS");
            Assert.IsTrue(r.Ok, string.Join("\n", r.Report));
            Assert.IsTrue(r.Report.Any(x => x.Contains("yếu hơn")), string.Join(" | ", r.Report));
        }

        [Test]
        public void Run_EnemyThemeOverride()
        {
            var r = Run("enemy skeleton\n" + GraphToMapSamples.Level81);
            Assert.AreEqual(HeroTower.Shared.EnemyTheme.Skeleton, r.Map.Theme);
        }
    }
}
