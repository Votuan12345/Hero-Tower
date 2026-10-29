using System.Linq;
using HeroTower.Editor.LevelGenerator;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Entities;
using NUnit.Framework;

namespace HeroTower.Tests.LevelGenerator
{
    public class GenAssetFactoryTests
    {
        private LevelGeneratorConfigSO _cfg;
        private GenRequest _request;
        private GenMap _map;
        private GenAssets _assets;

        [SetUp]
        public void SetUp()
        {
            _cfg = LevelGeneratorConfigSO.LoadDefault();
            Assert.IsNotNull(_cfg, "Thiếu LevelGeneratorConfig.asset");
            _request = new GenRequest
            {
                LevelNumber = 81, NodeCount = 22, StartPower = 100,
                Teleports = 1, Fogs = 1, Doors = 1, Ranges = 1, Bombers = 1, BombTraps = 1, RewardRooms = 2, BuffRvs = 1
            };
            var rng = new System.Random(3);
            _map = GenGraphBuilder.Build(_request, rng);
            GenMechanics.Place(_map, _request, _cfg, rng);
            Assert.IsFalse(_map.Failed, string.Join(";", _map.Failures));
            foreach (var node in _map.Nodes.Values)
                node.Value = 10 + GenGraphBuilder.Number(node.Id);
            _assets = GenAssetFactory.Create(_map, _request, _cfg);
            GenAssetFactory.WriteValues(_map, _assets, _cfg, _request.LevelNumber);
        }

        [TearDown]
        public void TearDown() => _assets?.Destroy();

        [Test]
        public void Create_OneSpawnPerNonEmptyNode()
        {
            int expected = _map.Nodes.Values.Count(n => n.Kind != GenEntityKind.None);
            Assert.AreEqual(expected, _assets.Config.spawnConfigs.Count);
            Assert.IsTrue(_assets.Config.spawnConfigs.All(s => s.entities.Count == 1 && s.entities[0].data != null));
            Assert.IsFalse(_assets.Config.spawnConfigs.Any(s => s.nodeId == "Node_1"));
            Assert.AreEqual(80, _assets.Config.levelId);
            Assert.AreEqual("Node_1", _assets.Config.playerStartNodeId);
            Assert.AreEqual(100, _assets.Config.playerStartPower);
        }

        [Test]
        public void Create_GraphMatchesMap()
        {
            Assert.AreEqual(_map.Nodes.Count, _assets.Graph.Nodes.Count);
            foreach (var node in _map.Nodes.Values)
            {
                Assert.AreEqual(GenGraphBuilder.Position(node.Cell, _cfg), _assets.Graph.GetNodeData(node.Id).localPosition);
                foreach (var other in node.Neighbors)
                    Assert.IsTrue(_assets.Graph.HasConnection(node.Id, other), $"{node.Id}-{other}");
            }
        }

        [Test]
        public void ToBalance_NoErrors()
        {
            var issues = new BalanceIssues();
            var level = GenAssetFactory.ToBalance(_assets, issues);
            Assert.IsEmpty(issues.Errors, string.Join("\n", issues.Errors));
            var phase = level.Phases.Single();
            Assert.AreEqual(_map.Nodes.Count, phase.Nodes.Count);
            Assert.IsTrue(phase.Nodes[_map.GoalId].IsGoal(phase.LevelType));
            Assert.AreEqual(100, level.StartPower);
        }

        [Test]
        public void ToBalance_FogApplied()
        {
            var level = GenAssetFactory.ToBalance(_assets, new BalanceIssues());
            var fog = _map.Fogs.Single();
            foreach (var id in fog.NodeIds)
                Assert.Contains(fog.TriggerId, level.Phases[0].Nodes[id].FogTriggerIds);
        }

        [Test]
        public void ToBalance_ValuesRoundTrip()
        {
            var level = GenAssetFactory.ToBalance(_assets, new BalanceIssues());
            foreach (var node in _map.Nodes.Values.Where(n => n.IsCombat || n.Kind is GenEntityKind.Buff or GenEntityKind.BuffRv))
                Assert.AreEqual(node.Value, level.Phases[0].Nodes[node.Id].Entities[0].Value, node.Id);
        }

        [Test]
        public void PickData_RespectsUnlock()
        {
            var buff = _map.Nodes.Values.First(n => n.Kind == GenEntityKind.Buff);
            // ItemUnlockDatabase: item sớm nhất mở ở level 2, tiếp theo level 4.
            var item = (ItemDataSO)GenAssetFactory.PickData(buff, _map, _cfg, 5);
            int unlock = _cfg.unlockDb.GetUnlockLevel(item.entityId);
            Assert.That(unlock, Is.InRange(1, 5));
        }

        [Test]
        public void WriteValues_RewardRoomUsesAdd()
        {
            foreach (var node in _map.Nodes.Values.Where(n => n.Kind == GenEntityKind.RewardRoom))
            {
                var entry = _assets.Config.spawnConfigs.Single(s => s.nodeId == node.Id).entities[0];
                Assert.IsTrue(entry.overrideRewardRoomContent);
                Assert.AreEqual(RewardRoomPowerMode.Add, entry.rewardRoomRewardsOverride[0].powerMode);
                Assert.AreEqual(node.Value, entry.rewardRoomRewardsOverride[0].value);
            }
        }

        [Test]
        public void Destroy_RemovesInstances()
        {
            _assets.Destroy();
            Assert.IsTrue(_assets.Config == null);
            Assert.IsTrue(_assets.Graph == null);
            _assets = null;
        }
    }
}
