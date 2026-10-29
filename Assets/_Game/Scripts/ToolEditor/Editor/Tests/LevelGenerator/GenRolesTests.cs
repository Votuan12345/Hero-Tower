using System.Collections.Generic;
using HeroTower.Editor.LevelGenerator;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.LevelGenerator
{
    // Dựng GenMap tay cho test vai trò / xếp số.
    public static class GenTestMaps
    {
        public static GenMap Map(LevelType type, params (string id, GenEntityKind kind)[] nodes)
        {
            var map = new GenMap { LevelType = type, Theme = EnemyTheme.Goblin };
            for (int i = 0; i < nodes.Length; i++)
                map.Nodes[nodes[i].id] = new GenNode { Id = nodes[i].id, Kind = nodes[i].kind, Cell = new Vector2Int(2 * i, 0) };
            return map;
        }

        public static void Link(GenMap map, params string[] chain)
        {
            for (int i = 0; i + 1 < chain.Length; i++)
            {
                map.Nodes[chain[i]].Neighbors.Add(chain[i + 1]);
                map.Nodes[chain[i + 1]].Neighbors.Add(chain[i]);
            }
        }

        public static BalancePhase Phase(GenMap map, out GenAssets assets)
        {
            var request = new GenRequest { LevelNumber = 81, StartPower = 100 };
            assets = GenAssetFactory.Create(map, request, LevelGeneratorConfigSO.LoadDefault());
            var issues = new BalanceIssues();
            var level = GenAssetFactory.ToBalance(assets, issues);
            Assert.IsEmpty(issues.Errors, string.Join("\n", issues.Errors));
            return level.Phases[0];
        }
    }

    public class GenRolesTests
    {
        private readonly List<GenAssets> _assets = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var a in _assets) a.Destroy();
            _assets.Clear();
        }

        [Test]
        public void Assign_BossLevelWithHub()
        {
            // Node_1 → A → B(hub) → C → E → Boss, B → D (ngõ cụt).
            var map = GenTestMaps.Map(LevelType.Boss,
                ("Node_1", GenEntityKind.None), ("Node_2", GenEntityKind.Enemy), ("Node_3", GenEntityKind.Buff),
                ("Node_4", GenEntityKind.Enemy), ("Node_5", GenEntityKind.Enemy), ("Node_6", GenEntityKind.Boss), ("Node_7", GenEntityKind.Enemy));
            map.GoalId = "Node_6";
            GenTestMaps.Link(map, "Node_1", "Node_2", "Node_3", "Node_4", "Node_5", "Node_6");
            GenTestMaps.Link(map, "Node_3", "Node_7");
            var phase = GenTestMaps.Phase(map, out var assets);
            _assets.Add(assets);

            GenRoles.Assign(map, phase);

            Assert.AreEqual(GenRole.Bait, map.Nodes["Node_2"].Role);
            Assert.AreEqual(GenRole.Gate, map.Nodes["Node_4"].Role);
            Assert.AreEqual(GenRole.Gate, map.Nodes["Node_7"].Role);
            Assert.AreEqual(GenRole.Blocker, map.Nodes["Node_5"].Role);
            Assert.AreEqual(GenRole.Wall, map.Nodes["Node_6"].Role);
            Assert.AreEqual(GenRole.None, map.Nodes["Node_3"].Role);
        }

        [Test]
        public void Assign_EndRoomWallIsLastMandatory()
        {
            var map = GenTestMaps.Map(LevelType.Normal,
                ("Node_1", GenEntityKind.None), ("Node_2", GenEntityKind.Enemy), ("Node_3", GenEntityKind.Enemy), ("Node_4", GenEntityKind.EndRoom));
            map.GoalId = "Node_4";
            GenTestMaps.Link(map, "Node_1", "Node_2", "Node_3", "Node_4");
            var phase = GenTestMaps.Phase(map, out var assets);
            _assets.Add(assets);

            GenRoles.Assign(map, phase);

            Assert.AreEqual(GenRole.Wall, map.Nodes["Node_3"].Role);
            Assert.AreEqual(GenRole.Bait, map.Nodes["Node_2"].Role);
        }
    }
}
