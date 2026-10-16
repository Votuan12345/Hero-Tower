using System.Collections.Generic;
using System.Linq;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Entities;
using HeroTower.Level;
using HeroTower.Map;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Tests.PowerBalancer
{
    public class BalanceLevelReaderTests
    {
        private readonly List<Object> _assets = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in _assets)
            {
                if (asset != null)
                    Object.DestroyImmediate(asset);
            }

            _assets.Clear();
        }

        private T So<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _assets.Add(asset);
            return asset;
        }

        // Graph dạng chuỗi: mỗi cặp (a,b) là cạnh 2 chiều.
        private MapGraphSO Graph(string[] ids, params (string a, string b)[] edges)
        {
            var graph = So<MapGraphSO>();
            var serialized = new SerializedObject(graph);
            var nodes = serialized.FindProperty("nodes");
            nodes.arraySize = ids.Length;
            for (int i = 0; i < ids.Length; i++)
            {
                var element = nodes.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("id").stringValue = ids[i];
                var neighborIds = edges.Where(e => e.a == ids[i]).Select(e => e.b)
                    .Concat(edges.Where(e => e.b == ids[i]).Select(e => e.a)).ToList();
                var neighbors = element.FindPropertyRelative("neighborIds");
                neighbors.arraySize = neighborIds.Count;
                for (int n = 0; n < neighborIds.Count; n++)
                    neighbors.GetArrayElementAtIndex(n).stringValue = neighborIds[n];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return graph;
        }

        private static BalanceMapSource Map(params string[] ids) => new() { NodeIds = ids.ToList() };

        private LevelConfigSO Config(LevelType type, string start = "s")
        {
            var config = So<LevelConfigSO>();
            config.levelType = type;
            config.playerStartNodeId = start;
            config.playerStartPower = 10;
            config.timerSeconds = 0;
            return config;
        }

        private static void Spawn(LevelConfigSO config, string nodeId, params EntityEntry[] entries)
        {
            var spawn = new NodeSpawnConfig { nodeId = nodeId };
            spawn.entities.AddRange(entries);
            config.spawnConfigs.Add(spawn);
        }

        private EntityEntry Enemy(int power)
        {
            var data = So<EnemyDataSO>();
            data.power = power;
            return new EntityEntry { data = data };
        }

        private EntityEntry Data<T>() where T : EntityDataSO => new() { data = So<T>() };

        private EntityEntry Lever(int triggerId)
        {
            var entry = Data<LeverDataSO>();
            entry.leverTriggerId = triggerId;
            return entry;
        }

        private EntityEntry Door(params int[] required)
        {
            var entry = Data<DoorDataSO>();
            entry.requiredTriggerIds = required.ToList();
            return entry;
        }

        [Test]
        public void BuildPhase_MultiEntityNode_KeepsAllEntities()
        {
            var config = Config(LevelType.Normal);
            Spawn(config, "a", Enemy(300), Enemy(300), Enemy(100));
            Spawn(config, "end", Data<EndRoomDataSO>());
            var issues = new BalanceIssues();

            var phase = BalanceLevelReader.BuildPhase(config, Graph(new[] { "s", "a", "end" }, ("s", "a"), ("a", "end")), Map("s", "a", "end"), 0, issues);

            CollectionAssert.IsEmpty(issues.Errors);
            Assert.AreEqual(3, phase.Nodes["a"].Entities.Count);
            Assert.AreEqual(700, phase.Nodes["a"].TotalEnemyPower);
            Assert.AreEqual(2, phase.Nodes["a"].Entities[2].SpawnIndex);
            Assert.AreEqual(0, phase.Nodes["a"].SpawnConfigIndex);
            Assert.IsTrue(phase.Nodes["s"].IsStart);
        }

        [Test]
        public void BuildPhase_BossAndPrincess_SaveTheGirl_IsGoal()
        {
            var config = Config(LevelType.SaveTheGirl);
            var boss = Data<BossEntityDataSO>();
            ((BossEntityDataSO)boss.data).power = 222;
            Spawn(config, "g", boss, Data<PrincessDataSO>());
            var issues = new BalanceIssues();

            var phase = BalanceLevelReader.BuildPhase(config, Graph(new[] { "s", "g" }, ("s", "g")), Map("s", "g"), 0, issues);

            CollectionAssert.IsEmpty(issues.Errors);
            Assert.AreEqual(BalanceEntityKind.Boss, phase.Nodes["g"].Entities[0].Kind);
            Assert.AreEqual(222, phase.Nodes["g"].TotalEnemyPower);
            Assert.IsTrue(phase.Nodes["g"].IsGoal(phase.LevelType));
        }

        [Test]
        public void BuildPhase_PrincessInNormalLevel_IsGoal_NoError()
        {
            var config = Config(LevelType.Normal);
            Spawn(config, "g", Data<PrincessDataSO>());
            var issues = new BalanceIssues();

            BalanceLevelReader.BuildPhase(config, Graph(new[] { "s", "g" }, ("s", "g")), Map("s", "g"), 0, issues);

            CollectionAssert.IsEmpty(issues.Errors);
        }

        [Test]
        public void BuildPhase_AmbushRoom_ClassifiedAsAmbush_WithPower()
        {
            var config = Config(LevelType.Normal);
            var room = Data<RewardRoomDataSO>();
            var roomData = (RewardRoomDataSO)room.data;
            roomData.contentMode = RewardRoomContentMode.EnemyAmbush;
            roomData.ambushEnemyData = So<EnemyDataSO>();
            roomData.ambushEnemyData.power = 40;
            Spawn(config, "r", room);
            Spawn(config, "end", Data<EndRoomDataSO>());
            var issues = new BalanceIssues();

            var phase = BalanceLevelReader.BuildPhase(config, Graph(new[] { "s", "r", "end" }, ("s", "r"), ("r", "end")), Map("s", "r", "end"), 0, issues);

            var entity = phase.Nodes["r"].Entities.Single();
            Assert.AreEqual(BalanceEntityKind.Ambush, entity.Kind);
            Assert.AreEqual(40, entity.AmbushPower);
            CollectionAssert.IsEmpty(issues.Errors);
        }

        [Test]
        public void BuildPhase_LeverDoorFog_ReadTriggers()
        {
            var config = Config(LevelType.Normal);
            Spawn(config, "l", Lever(1));
            Spawn(config, "d", Door(1));
            Spawn(config, "end", Data<EndRoomDataSO>());
            var map = Map("s", "l", "d", "x", "end");
            map.Fogs.Add((new List<string> { "x" }, new List<int> { 1 }));
            var issues = new BalanceIssues();

            var phase = BalanceLevelReader.BuildPhase(config,
                Graph(new[] { "s", "l", "d", "x", "end" }, ("s", "l"), ("s", "d"), ("d", "end"), ("s", "x")), map, 0, issues);

            CollectionAssert.IsEmpty(issues.Errors);
            Assert.AreEqual(1, phase.Nodes["l"].Entities[0].LeverTriggerId);
            CollectionAssert.AreEqual(new[] { 1 }, phase.Nodes["d"].Entities[0].RequiredTriggerIds);
            Assert.AreEqual(BalanceEntityKind.Door, phase.Nodes["d"].Entities[0].Kind);
            CollectionAssert.AreEqual(new[] { 1 }, phase.Nodes["x"].FogTriggerIds);
        }

        private EntityEntry Gate(int pairId)
        {
            var entry = Data<TeleportGateDataSO>();
            entry.teleportPairId = pairId;
            return entry;
        }

        [Test]
        public void BuildPhase_Teleport_ReadsPairId_WarnsUnpaired()
        {
            var config = Config(LevelType.Normal);
            Spawn(config, "a", Gate(1));
            Spawn(config, "b", Gate(1));
            Spawn(config, "c", Gate(2));
            Spawn(config, "end", Data<EndRoomDataSO>());
            var issues = new BalanceIssues();

            var phase = BalanceLevelReader.BuildPhase(config,
                Graph(new[] { "s", "a", "b", "c", "end" }, ("s", "a"), ("b", "end"), ("s", "c")), Map("s", "a", "b", "c", "end"), 0, issues);

            CollectionAssert.IsEmpty(issues.Errors);
            Assert.AreEqual(1, phase.Nodes["a"].Entities[0].TeleportPairId);
            Assert.AreEqual(BalanceEntityKind.Teleport, phase.Nodes["b"].Entities[0].Kind);
            Assert.IsTrue(issues.Warnings.Any(w => w.Contains("Pair Id 2")), string.Join("\n", issues.Warnings));
            Assert.IsFalse(issues.Warnings.Any(w => w.Contains("Pair Id 1")), string.Join("\n", issues.Warnings));
        }

        // FogArea runtime: requiredTriggerIds rỗng → LeverTriggerGroup không bao giờ thoả → luôn che.
        [Test]
        public void BuildPhase_FogWithoutTriggerIds_AlwaysFogged_Warns()
        {
            var config = Config(LevelType.Normal);
            Spawn(config, "end", Data<EndRoomDataSO>());
            var map = Map("s", "x", "end");
            map.Fogs.Add((new List<string> { "x" }, new List<int>()));
            var issues = new BalanceIssues();

            var phase = BalanceLevelReader.BuildPhase(config,
                Graph(new[] { "s", "x", "end" }, ("s", "x"), ("s", "end")), map, 0, issues);
            var state = new BalancePhaseState(phase);

            Assert.IsTrue(state.IsFogged(phase.Nodes["x"]));
            Assert.IsTrue(issues.Warnings.Exists(w => w.Contains("x") && w.Contains("Fog không có Required Trigger Id")), string.Join("; ", issues.Warnings));
            var copy = phase.Clone();
            Assert.IsTrue(new BalancePhaseState(copy).IsFogged(copy.Nodes["x"]), "Clone giữ trạng thái Fog");
            CollectionAssert.DoesNotContain(state.Choices(true).Select(n => n.Id), "x");
        }

        [Test]
        public void BuildPhase_DoorWithoutLever_IsError()
        {
            var config = Config(LevelType.Normal);
            Spawn(config, "d", Door(5));
            Spawn(config, "end", Data<EndRoomDataSO>());
            var issues = new BalanceIssues();

            BalanceLevelReader.BuildPhase(config, Graph(new[] { "s", "d", "end" }, ("s", "d"), ("d", "end")), Map("s", "d", "end"), 0, issues);

            Assert.IsTrue(issues.Errors.Any(e => e.Contains("5")), string.Join("\n", issues.Errors));
        }

        [Test]
        public void BuildPhase_ExtraGraphNodes_IgnoredWithWarning()
        {
            var config = Config(LevelType.Normal);
            Spawn(config, "end", Data<EndRoomDataSO>());
            Spawn(config, "ghost", Enemy(5));
            var issues = new BalanceIssues();

            var phase = BalanceLevelReader.BuildPhase(config, Graph(new[] { "s", "end", "ghost" }, ("s", "end"), ("end", "ghost")), Map("s", "end"), 0, issues);

            CollectionAssert.IsEmpty(issues.Errors);
            Assert.IsFalse(phase.Nodes.ContainsKey("ghost"));
            CollectionAssert.DoesNotContain(phase.Nodes["end"].Neighbors, "ghost");
            Assert.IsTrue(issues.Warnings.Any(w => w.Contains("ghost")), string.Join("\n", issues.Warnings));
        }

        // Node ảo (như Level_30 Node_24+): spawn trong LevelConfig nhưng graph và Map Controller đều không có → không tính.
        [Test]
        public void BuildPhase_SpawnOnMissingNode_IgnoredAndNamed()
        {
            var config = Config(LevelType.Normal);
            Spawn(config, "end", Data<EndRoomDataSO>());
            Spawn(config, "Node_15", Enemy(500));
            var issues = new BalanceIssues();

            var phase = BalanceLevelReader.BuildPhase(config, Graph(new[] { "s", "end" }, ("s", "end")), Map("s", "end"), 0, issues);

            CollectionAssert.IsEmpty(issues.Errors);
            Assert.IsFalse(phase.Nodes.ContainsKey("Node_15"));
            Assert.AreEqual(0, phase.Nodes.Values.Sum(n => n.TotalEnemyPower));
            Assert.IsTrue(issues.Warnings.Any(w => w.Contains("Node_15")), string.Join("\n", issues.Warnings));
        }

        [Test]
        public void BuildPhase_MapNodeMissingFromGraph_IsError()
        {
            var config = Config(LevelType.Normal);
            Spawn(config, "end", Data<EndRoomDataSO>());
            var issues = new BalanceIssues();

            BalanceLevelReader.BuildPhase(config, Graph(new[] { "s", "end" }, ("s", "end")), Map("s", "end", "lost"), 0, issues);

            Assert.IsTrue(issues.Errors.Any(e => e.Contains("lost")));
        }

        [Test]
        public void BuildPhase_RvOnEnemy_WarnsAndClearsFlag()
        {
            var config = Config(LevelType.Normal);
            var enemy = Enemy(5);
            enemy.requireRewardedAd = true;
            Spawn(config, "e", enemy);
            Spawn(config, "end", Data<EndRoomDataSO>());
            var issues = new BalanceIssues();

            var phase = BalanceLevelReader.BuildPhase(config, Graph(new[] { "s", "e", "end" }, ("s", "e"), ("e", "end")), Map("s", "e", "end"), 0, issues);

            Assert.IsFalse(phase.Nodes["e"].Entities[0].IsRv);
            Assert.IsTrue(issues.Warnings.Any(w => w.Contains("e")));
            CollectionAssert.IsEmpty(issues.Errors);
        }

        [Test]
        public void BuildPhase_OneWayEdge_StaysDirected_Warns()
        {
            var config = Config(LevelType.Normal);
            Spawn(config, "end", Data<EndRoomDataSO>());
            var graph = Graph(new[] { "s", "a", "end" }, ("s", "a"), ("a", "end"));
            var serialized = new SerializedObject(graph);
            var aNeighbors = serialized.FindProperty("nodes").GetArrayElementAtIndex(1).FindPropertyRelative("neighborIds");
            aNeighbors.arraySize = 1;
            aNeighbors.GetArrayElementAtIndex(0).stringValue = "end";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var issues = new BalanceIssues();

            var phase = BalanceLevelReader.BuildPhase(config, graph, Map("s", "a", "end"), 0, issues);

            CollectionAssert.DoesNotContain(phase.Nodes["a"].Neighbors, "s");
            CollectionAssert.Contains(phase.Nodes["s"].Neighbors, "a");
            Assert.IsTrue(issues.Warnings.Any(w => w.Contains("một chiều")), string.Join("\n", issues.Warnings));
        }

        [Test]
        public void BuildPhase_MultiCategoryNode_Warns_EnemyPrincessDoesNot()
        {
            var config = Config(LevelType.SaveTheGirl);
            var item = Data<ItemDataSO>();
            Spawn(config, "mix", Enemy(5), item);
            Spawn(config, "g", Enemy(5), Data<PrincessDataSO>());
            var issues = new BalanceIssues();

            BalanceLevelReader.BuildPhase(config, Graph(new[] { "s", "mix", "g" }, ("s", "mix"), ("mix", "g")), Map("s", "mix", "g"), 0, issues);

            Assert.IsTrue(issues.Warnings.Any(w => w.Contains("mix")));
            Assert.IsFalse(issues.Warnings.Any(w => w.Contains("/g")));
        }

        [Test]
        public void Read_MultiPhaseWithoutRelicDatabase_IsError()
        {
            var root = Config(LevelType.Normal);
            root.nextPhases.Add(Config(LevelType.Normal));
            var issues = new BalanceIssues();

            BalanceLevelReader.Read(root, null, issues, includeRelics: true);
            Assert.IsTrue(issues.Errors.Any(e => e.Contains("Relic Database")), string.Join("\n", issues.Errors));

            var noRelic = new BalanceIssues();
            BalanceLevelReader.Read(root, null, noRelic, includeRelics: false);
            Assert.IsFalse(noRelic.Errors.Any(e => e.Contains("Relic Database")));
        }

        [Test]
        public void BuildPhase_NoGoal_IsError()
        {
            var config = Config(LevelType.Normal);
            Spawn(config, "e", Enemy(5));
            var issues = new BalanceIssues();

            BalanceLevelReader.BuildPhase(config, Graph(new[] { "s", "e" }, ("s", "e")), Map("s", "e"), 0, issues);

            Assert.IsTrue(issues.HasErrors);
        }

        [Test]
        public void BuildPhase_ItemValues_UseEffectiveTypeAndMagnitude()
        {
            var config = Config(LevelType.Normal);
            var item = Data<ItemDataSO>();
            var itemData = (ItemDataSO)item.data;
            itemData.itemType = ItemType.Buff;
            itemData.value = 20;
            item.useItemTypeOverride = true;
            item.itemTypeOverride = ItemType.DeBuff;
            Spawn(config, "i", item);
            Spawn(config, "end", Data<EndRoomDataSO>());
            var issues = new BalanceIssues();

            var phase = BalanceLevelReader.BuildPhase(config, Graph(new[] { "s", "i", "end" }, ("s", "i"), ("i", "end")), Map("s", "i", "end"), 0, issues);

            var entity = phase.Nodes["i"].Entities[0];
            Assert.AreEqual(BalanceEntityKind.Item, entity.Kind);
            Assert.AreEqual(ItemType.DeBuff, entity.ItemType);
            Assert.AreEqual(20, entity.Current);
            Assert.AreEqual(20, entity.Value);
        }
    }
}
