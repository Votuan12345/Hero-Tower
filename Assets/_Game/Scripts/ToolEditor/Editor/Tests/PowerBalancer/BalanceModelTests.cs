using System.Linq;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Entities;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.PowerBalancer
{
    public class BalanceModelTests
    {
        private static BalanceEntity Entity(BalanceEntityKind kind, int value = 0) =>
            new BalanceEntity { Kind = kind, Current = value, Value = value };

        private static BalanceNode Node(params BalanceEntity[] entities)
        {
            var node = new BalanceNode { Id = "n", Phase = 0 };
            node.Entities.AddRange(entities);
            return node;
        }

        [Test]
        public void Node_IsGoal_FollowsRuntimeRule()
        {
            var princess = Node(Entity(BalanceEntityKind.Princess));
            var endRoom = Node(Entity(BalanceEntityKind.EndRoom));
            var boss = Node(Entity(BalanceEntityKind.Boss, 100));
            var enemy = Node(Entity(BalanceEntityKind.Enemy, 10));

            foreach (LevelType type in System.Enum.GetValues(typeof(LevelType)))
            {
                Assert.IsTrue(princess.IsGoal(type), $"princess {type}");
                Assert.IsTrue(endRoom.IsGoal(type), $"endroom {type}");
                Assert.IsFalse(enemy.IsGoal(type), $"enemy {type}");
                Assert.AreEqual(type == LevelType.Boss, boss.IsGoal(type), $"boss {type}");
            }
        }

        [Test]
        public void Node_TotalEnemyPower_SumsEnemyAndBoss()
        {
            var node = Node(Entity(BalanceEntityKind.Enemy, 30), Entity(BalanceEntityKind.Boss, 20), Entity(BalanceEntityKind.Princess));

            Assert.AreEqual(50, node.TotalEnemyPower);
            Assert.IsTrue(node.HasCombat);
            Assert.IsFalse(Node(Entity(BalanceEntityKind.Item, 5)).HasCombat);
        }

        [Test]
        public void Entity_IsNumeric_EnemyBossItemExceptKey()
        {
            Assert.IsTrue(Entity(BalanceEntityKind.Enemy).IsNumeric);
            Assert.IsTrue(Entity(BalanceEntityKind.Boss).IsNumeric);
            Assert.IsTrue(Entity(BalanceEntityKind.Item).IsNumeric);
            Assert.IsFalse(Entity(BalanceEntityKind.Key).IsNumeric);
            Assert.IsFalse(Entity(BalanceEntityKind.RewardRoom).IsNumeric);
        }

        [Test]
        public void Level_Clone_IsDeep()
        {
            var root = ScriptableObject.CreateInstance<HeroTower.Level.LevelConfigSO>();
            try
            {
                var phase = new BalancePhase { Index = 0, StartNodeId = "s" };
                var node = Node(Entity(BalanceEntityKind.Enemy, 10));
                node.Neighbors.Add("s");
                phase.Nodes[node.Id] = node;
                var level = new BalanceLevel { Root = root, StartPower = 5 };
                level.Phases.Add(phase);

                var clone = level.Clone();
                clone.Phases[0].Nodes["n"].Entities[0].Value = 99;
                clone.Phases[0].Nodes["n"].Neighbors.Add("x");

                Assert.AreEqual(10, level.Phases[0].Nodes["n"].Entities[0].Value);
                Assert.AreEqual(1, level.Phases[0].Nodes["n"].Neighbors.Count);
                Assert.AreSame(root, clone.Root);
                Assert.AreSame(node, level.FindNode("0:n"));
                Assert.AreEqual(1, clone.AllNodes.Count());
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Config_Default_MatchesSpec()
        {
            var config = BalanceConfigSO.CreateDefault();
            try
            {
                Assert.AreEqual(0.85f, config.Get(BalanceDifficulty.Easy).minWinRate);
                Assert.AreEqual(3, config.Get(BalanceDifficulty.Easy).singlePhaseRoutesMin);
                Assert.AreEqual(3, config.Get(BalanceDifficulty.Normal).singlePhaseRoutesMin);
                Assert.AreEqual(5, config.Get(BalanceDifficulty.Normal).singlePhaseRoutesMax);
                Assert.AreEqual(1, config.Get(BalanceDifficulty.Hard).singlePhaseRoutesMin);
                Assert.AreEqual(2, config.Get(BalanceDifficulty.Hard).singlePhaseRoutesMax);
                Assert.AreEqual(2, config.Get(BalanceDifficulty.Normal).relicRoutesMin);
                Assert.AreEqual(3, config.Get(BalanceDifficulty.Hard).multiPhaseRoutesMax);
                Assert.AreEqual(0.02f, config.minRouteShare);
                Assert.AreEqual(0.5f, config.exitChance);
                CollectionAssert.AreEqual(new[] { 3, 4 }, config.relicScenarioCaps);
                Assert.AreEqual(3, config.rvMaxNewRoutes);
                Assert.AreEqual(2, config.rvOpBudget);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}
