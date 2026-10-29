using System.Collections.Generic;
using System.Linq;
using HeroTower.Editor.LevelGenerator;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.LevelGenerator
{
    public class GenMechanicsTests
    {
        private LevelGeneratorConfigSO _cfg;

        [SetUp]
        public void SetUp() => _cfg = ScriptableObject.CreateInstance<LevelGeneratorConfigSO>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_cfg);

        private GenMap Make(GenRequest request, int seed)
        {
            var rng = new System.Random(seed);
            var map = GenGraphBuilder.Build(request, rng);
            GenMechanics.Place(map, request, _cfg, rng);
            return map;
        }

        private static IEnumerable<int> Seeds() => Enumerable.Range(1, 20);

        [Test]
        public void Place_StartEmpty_OthersHaveOneKind()
        {
            foreach (int seed in Seeds())
            {
                var map = Make(new GenRequest { NodeCount = 18 }, seed);
                Assert.IsFalse(map.Failed, string.Join(";", map.Failures));
                Assert.AreEqual(GenEntityKind.None, map.Nodes[map.StartId].Kind);
                foreach (var node in map.Nodes.Values.Where(n => n.Id != map.StartId))
                    Assert.AreNotEqual(GenEntityKind.None, node.Kind, $"seed {seed} {node.Id}");
            }
        }

        [Test]
        public void Place_GoalKindMatchesGoal()
        {
            var cases = new[]
            {
                (GenGoal.Boss, GenEntityKind.Boss, LevelType.Boss),
                (GenGoal.EndRoom, GenEntityKind.EndRoom, LevelType.Normal),
                (GenGoal.Princess, GenEntityKind.Princess, LevelType.SaveTheGirl)
            };
            foreach (var (goal, kind, type) in cases)
            foreach (int seed in Seeds())
            {
                var map = Make(new GenRequest { NodeCount = 15, Goal = goal }, seed);
                Assert.AreEqual(kind, map.Nodes[map.GoalId].Kind, $"seed {seed}");
                Assert.AreEqual(type, map.LevelType);
            }
        }

        [Test]
        public void Place_TeleportPairs()
        {
            foreach (int seed in Seeds())
            {
                var map = Make(new GenRequest { NodeCount = 20, Teleports = 2 }, seed);
                Assert.IsFalse(map.Failed, string.Join(";", map.Failures));
                var gates = map.Nodes.Values.Where(n => n.Kind == GenEntityKind.Teleport).ToList();
                Assert.AreEqual(4, gates.Count, $"seed {seed}");
                foreach (var pair in gates.GroupBy(g => g.TeleportPairId))
                {
                    Assert.AreEqual(2, pair.Count(), $"seed {seed}");
                    Assert.IsTrue(pair.Any(g => g.Neighbors.Count == 1), $"seed {seed}: cặp {pair.Key} không có đầu ở ngõ cụt");
                }
            }
        }

        [Test]
        public void Place_LeverReachableBeforeDoor()
        {
            foreach (int seed in Seeds())
            {
                var map = Make(new GenRequest { NodeCount = 18, Doors = 1 }, seed);
                Assert.IsFalse(map.Failed, string.Join(";", map.Failures));
                var door = map.Nodes.Values.Single(n => n.Kind == GenEntityKind.Door);
                var reach = GenGraphBuilder.DistancesFrom(map, map.StartId, true, new[] { door.Id });
                Assert.IsFalse(reach.ContainsKey(map.GoalId), $"seed {seed}: cửa không chặn đích");
                var lever = map.Nodes.Values.Single(n => n.Kind == GenEntityKind.Lever && n.LeverTriggerId == door.RequiredTriggerIds[0]);
                Assert.IsTrue(reach.ContainsKey(lever.Id), $"seed {seed}: lever nằm sau cửa");
            }
        }

        [Test]
        public void Place_FogLeverOutsideFog()
        {
            foreach (int seed in Seeds())
            {
                var map = Make(new GenRequest { NodeCount = 18, Fogs = 1 }, seed);
                Assert.IsFalse(map.Failed, string.Join(";", map.Failures));
                var fog = map.Fogs.Single();
                Assert.IsFalse(fog.NodeIds.Contains(map.StartId) || fog.NodeIds.Contains(map.GoalId));
                var lever = map.Nodes.Values.Single(n => n.Kind == GenEntityKind.Lever && n.LeverTriggerId == fog.TriggerId);
                CollectionAssert.DoesNotContain(fog.NodeIds, lever.Id);
                var reach = GenGraphBuilder.DistancesFrom(map, map.StartId, true, fog.NodeIds);
                Assert.IsTrue(reach.ContainsKey(lever.Id), $"seed {seed}");
            }
        }

        // Review #2: hai vùng sương không được khoá chéo lever của nhau.
        [Test]
        public void Place_TwoFogs_LeversReachableWithAllFogsClosed()
        {
            foreach (int seed in Enumerable.Range(1, 30))
            {
                var map = Make(new GenRequest { NodeCount = 22, Fogs = 2, Teleports = 0, Doors = 0 }, seed);
                if (map.Failed) continue;
                var closed = map.Fogs.SelectMany(f => f.NodeIds).ToList();
                var reach = GenGraphBuilder.DistancesFrom(map, map.StartId, true, closed);
                foreach (var fog in map.Fogs)
                {
                    var lever = map.Nodes.Values.Single(n => n.Kind == GenEntityKind.Lever && n.LeverTriggerId == fog.TriggerId);
                    Assert.IsTrue(reach.ContainsKey(lever.Id), $"seed {seed}: lever {lever.Id} của fog {fog.TriggerId} bị sương khác chặn");
                }
            }
        }

        [Test]
        public void Place_NoRangeBomberTrapOnLeaf()
        {
            foreach (int seed in Seeds())
            {
                var map = Make(new GenRequest { NodeCount = 18, Ranges = 1, Bombers = 2, BombTraps = 1 }, seed);
                foreach (var node in map.Nodes.Values.Where(n => n.Kind is GenEntityKind.Range or GenEntityKind.Bomber or GenEntityKind.BombTrap))
                    Assert.Greater(node.Neighbors.Count, 1, $"seed {seed} {node.Id}");
            }
        }

        [Test]
        public void Place_TooManyMechanics_Fails()
        {
            var map = Make(new GenRequest { NodeCount = 7, Teleports = 3, Fogs = 2, Doors = 2 }, 1);
            Assert.IsTrue(map.Failed);
            Assert.IsNotEmpty(map.Failures[0]);
        }

        [Test]
        public void Place_SameSeedSameKinds()
        {
            var request = new GenRequest { NodeCount = 20 };
            var a = Make(request, 5);
            var b = Make(request, 5);
            foreach (var node in a.Nodes.Values)
                Assert.AreEqual(node.Kind, b.Nodes[node.Id].Kind);
        }
    }
}
