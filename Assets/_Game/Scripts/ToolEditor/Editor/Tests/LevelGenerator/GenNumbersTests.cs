using System.Linq;
using HeroTower.Editor.LevelGenerator;
using HeroTower.Shared;
using NUnit.Framework;

namespace HeroTower.Tests.LevelGenerator
{
    public class GenNumbersTests
    {
        private static GenKnobs Normal() => LevelGeneratorConfigSO.LoadDefault().Knobs(GenDifficulty.Normal);

        private static GenScore Arrivals(GenMap map, int value)
        {
            var s = new GenScore();
            foreach (var id in map.Nodes.Keys)
            {
                s.ArrivalMin["0:" + id] = value;
                s.ArrivalMedian["0:" + id] = value;
            }

            return s;
        }

        [Test]
        public void Refine_WallFromArrival()
        {
            var map = GenTestMaps.Map(LevelType.Boss, ("Node_1", GenEntityKind.None), ("Node_2", GenEntityKind.Enemy), ("Node_3", GenEntityKind.Boss));
            map.GoalId = "Node_3";
            GenTestMaps.Link(map, "Node_1", "Node_2", "Node_3");
            map.Nodes["Node_2"].Role = GenRole.Bait;
            map.Nodes["Node_3"].Role = GenRole.Wall;
            GenNumbers.Initial(map, 1000, Normal(), new System.Random(1));

            GenNumbers.Refine(map, Arrivals(map, 1080), 1000, Normal());

            Assert.AreEqual(1000, map.Nodes["Node_3"].Value);
            Assert.Less(map.Nodes["Node_2"].Value, 1000);
        }

        [Test]
        public void Refine_BuffRvAboveBuff()
        {
            var map = GenTestMaps.Map(LevelType.Boss, ("Node_1", GenEntityKind.None), ("Node_2", GenEntityKind.Buff), ("Node_3", GenEntityKind.Buff),
                ("Node_4", GenEntityKind.Buff), ("Node_5", GenEntityKind.BuffRv), ("Node_6", GenEntityKind.Boss));
            map.GoalId = "Node_6";
            GenTestMaps.Link(map, "Node_1", "Node_2", "Node_3", "Node_4", "Node_5", "Node_6");
            GenNumbers.Initial(map, 1000, Normal(), new System.Random(1));
            var s = Arrivals(map, 1000);
            s.ArrivalMedian["0:Node_4"] = 3000;

            GenNumbers.Refine(map, s, 1000, Normal());

            int maxBuff = map.Nodes.Values.Where(n => n.Kind == GenEntityKind.Buff).Max(n => n.Value);
            int rv = map.Nodes["Node_5"].Value;
            Assert.Greater(rv, maxBuff);
            Assert.LessOrEqual(rv, 1.6f * maxBuff);
        }

        // Review #1: đích EndRoom có 2 node kề → tường là enemy cắt ở giữa map; node phía sau tường vẫn phải được xếp số.
        [Test]
        public void Initial_NumbersNodesPastMidMapWall()
        {
            var map = GenTestMaps.Map(LevelType.Normal,
                ("Node_1", GenEntityKind.None), ("Node_2", GenEntityKind.Enemy), ("Node_3", GenEntityKind.Enemy),
                ("Node_4", GenEntityKind.Buff), ("Node_5", GenEntityKind.Enemy), ("Node_6", GenEntityKind.Enemy), ("Node_7", GenEntityKind.EndRoom));
            map.GoalId = "Node_7";
            GenTestMaps.Link(map, "Node_1", "Node_2", "Node_3", "Node_4", "Node_5", "Node_7");
            GenTestMaps.Link(map, "Node_4", "Node_6", "Node_7");
            var phase = GenTestMaps.Phase(map, out var assets);
            try
            {
                GenRoles.Assign(map, phase);
                Assert.AreEqual(GenRole.Wall, map.Nodes["Node_3"].Role);

                var unvisited = GenNumbers.Initial(map, 100, Normal(), new System.Random(1));

                // Node sau tường được đánh trong lượt mẫu (không còn Buff +1 / enemy = Power vào). Enemy sau tường có thể là mồi tạo đà nhỏ.
                Assert.IsEmpty(unvisited);
                Assert.Greater(map.Nodes["Node_4"].Value, 1);
                Assert.Greater(map.Nodes["Node_4"].Value, map.Nodes["Node_3"].Value * 0.05f);
            }
            finally
            {
                assets.Destroy();
            }
        }

        [Test]
        public void Refine_TinyStartPower()
        {
            var cfg = LevelGeneratorConfigSO.LoadDefault();
            foreach (int seed in new[] { 1, 2, 3 })
            {
                var variants = global::HeroTower.Editor.LevelGenerator.LevelGenerator.Generate(
                    new GenRequest { LevelNumber = 81, NodeCount = 12, StartPower = 2, Seed = seed, Variants = 1 }, cfg);
                try
                {
                    var map = variants[0].Map;
                    foreach (var node in map.Nodes.Values.Where(n => n.IsCombat))
                        Assert.GreaterOrEqual(node.Value, 1, $"seed {seed} {node.Id}");
                    foreach (var node in map.Nodes.Values.Where(n => n.Role == GenRole.Bait))
                        Assert.Less(node.Value, 2, $"seed {seed} {node.Id}");
                }
                finally
                {
                    global::HeroTower.Editor.LevelGenerator.LevelGenerator.Discard(variants);
                }
            }
        }
    }
}
