using System.Collections.Generic;
using System.Linq;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Entities;
using HeroTower.Level;
using HeroTower.Map;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor.LevelGenerator
{
    // SO dựng trong bộ nhớ (chưa lưu). Lưu thì GenSaver ghi chính các object này ra asset.
    public sealed class GenAssets
    {
        public LevelConfigSO Config;
        public MapGraphSO Graph;
        public BalanceMapSource MapSource;

        public void Destroy()
        {
            if (Config != null && !AssetDatabase.Contains(Config)) Object.DestroyImmediate(Config);
            if (Graph != null && !AssetDatabase.Contains(Graph)) Object.DestroyImmediate(Graph);
        }
    }

    public static class GenAssetFactory
    {
        private static readonly string[] Ranks = { "I", "II", "III" };
        private static readonly string[] Weapons = { "Sword", "Bow", "Armor" };

        public static GenAssets Create(GenMap map, GenRequest request, LevelGeneratorConfigSO cfg, System.Func<GenNode, Vector3> position = null)
        {
            var graph = ScriptableObject.CreateInstance<MapGraphSO>();
            graph.name = $"MapGraph_Layout_{request.LevelNumber}";
            var ordered = map.Nodes.Values.OrderBy(n => GenGraphBuilder.Number(n.Id)).ToList();
            foreach (var node in ordered)
                graph.AddOrUpdateNode(node.Id, position != null ? position(node) : GenGraphBuilder.Position(node.Cell, cfg));
            foreach (var node in ordered)
            {
                foreach (var other in node.Neighbors)
                    graph.AddConnection(node.Id, other);
            }

            var config = ScriptableObject.CreateInstance<LevelConfigSO>();
            config.name = $"Level_{request.LevelNumber}";
            config.levelId = request.LevelNumber - 1;
            config.levelType = map.LevelType;
            config.enemyTheme = map.Theme;
            config.mapGraphSO = graph;
            config.playerStartNodeId = map.StartId;
            config.playerStartPower = request.StartPower;
            config.spawnConfigs = new List<NodeSpawnConfig>();
            foreach (var node in ordered.Where(n => n.Kind != GenEntityKind.None))
            {
                var entry = new EntityEntry { data = PickData(node, map, cfg, request.LevelNumber) };
                if (node.Kind == GenEntityKind.BuffRv) entry.requireRewardedAd = true;
                if (node.Kind == GenEntityKind.Teleport) entry.teleportPairId = node.TeleportPairId;
                if (node.Kind == GenEntityKind.Lever) entry.leverTriggerId = node.LeverTriggerId;
                if (node.Kind == GenEntityKind.Door) entry.requiredTriggerIds = new List<int>(node.RequiredTriggerIds);
                config.spawnConfigs.Add(new NodeSpawnConfig { nodeId = node.Id, entities = new List<EntityEntry> { entry } });
            }

            var source = new BalanceMapSource { NodeIds = ordered.Select(n => n.Id).ToList() };
            foreach (var fog in map.Fogs)
                source.Fogs.Add((new List<string>(fog.NodeIds), new List<int> { fog.TriggerId }));

            return new GenAssets { Config = config, Graph = graph, MapSource = source };
        }

        // Ghi GenNode.Value vào override; chọn lại SO vì tier phụ thuộc số.
        public static void WriteValues(GenMap map, GenAssets assets, LevelGeneratorConfigSO cfg, int levelNumber)
        {
            foreach (var spawn in assets.Config.spawnConfigs)
            {
                var node = map.Nodes[spawn.nodeId];
                var entry = spawn.entities[0];
                entry.data = PickData(node, map, cfg, levelNumber);
                int value = Mathf.Max(1, node.Value);
                switch (node.Kind)
                {
                    case GenEntityKind.Enemy:
                    case GenEntityKind.Boss:
                    case GenEntityKind.Bomber:
                    case GenEntityKind.Buff:
                    case GenEntityKind.BuffRv:
                    case GenEntityKind.BombTrap:
                        entry.powerOverride = value;
                        break;
                    case GenEntityKind.Range:
                        entry.powerOverride = value;
                        entry.rangeAttackDamageOverride = node.Damage;
                        break;
                    case GenEntityKind.RewardRoom:
                        entry.overrideRewardRoomContent = true;
                        entry.rewardRoomContentModeOverride = RewardRoomContentMode.Rewards;
                        entry.rewardRoomRewardsOverride = new List<RewardRoomRewardEntry>
                        {
                            new() { rewardType = RewardRoomRewardType.Power, powerMode = RewardRoomPowerMode.Add, value = value }
                        };
                        break;
                    case GenEntityKind.Ambush:
                        entry.overrideRewardRoomContent = true;
                        entry.rewardRoomContentModeOverride = RewardRoomContentMode.EnemyAmbush;
                        entry.rewardRoomAmbushPowerOverride = value;
                        break;
                }
            }
        }

        public static BalanceLevel ToBalance(GenAssets assets, BalanceIssues issues)
        {
            var level = new BalanceLevel { Root = assets.Config, StartPower = assets.Config.playerStartPower };
            level.Phases.Add(BalanceLevelReader.BuildPhase(assets.Config, assets.Graph, assets.MapSource, 0, issues));
            return level;
        }

        public static EntityDataSO PickData(GenNode node, GenMap map, LevelGeneratorConfigSO cfg, int levelNumber)
        {
            var theme = cfg.Theme(map.Theme);
            switch (node.Kind)
            {
                case GenEntityKind.Enemy:
                    if (node.Role == GenRole.Blocker && theme.weakenedBoss != null) return theme.weakenedBoss;
                    float rank = Rank(map, node, n => n.Kind == GenEntityKind.Enemy);
                    return rank < 0.4f ? theme.tier1 : rank < 0.85f ? theme.tier2 : theme.tier3;
                case GenEntityKind.Boss: return theme.boss;
                case GenEntityKind.Range: return theme.range;
                case GenEntityKind.Bomber: return theme.bomber;
                case GenEntityKind.Ambush: return theme.ambush;
                case GenEntityKind.Door: return theme.door;
                case GenEntityKind.Buff:
                case GenEntityKind.BuffRv:
                    return PickBuff(node, map, cfg, levelNumber);
                case GenEntityKind.BombTrap: return cfg.bombTrap;
                case GenEntityKind.RewardRoom: return cfg.rewardRooms[GenGraphBuilder.Number(node.Id) % cfg.rewardRooms.Count];
                case GenEntityKind.Teleport:
                    var ends = map.Nodes.Values.Where(n => n.Kind == GenEntityKind.Teleport && n.TeleportPairId == node.TeleportPairId)
                        .OrderBy(n => GenGraphBuilder.Number(n.Id)).ToList();
                    int index = 2 * (node.TeleportPairId - 1) + ends.IndexOf(node);
                    return cfg.teleportPairs[Mathf.Clamp(index, 0, cfg.teleportPairs.Count - 1)];
                case GenEntityKind.Lever: return cfg.lever;
                case GenEntityKind.EndRoom: return cfg.endRoom;
                case GenEntityKind.Princess: return cfg.princess;
                default: return null;
            }
        }

        // Tier I / II / III theo tam phân vị giá trị; chỉ lấy item unlock trong 1..levelNumber.
        private static ItemDataSO PickBuff(GenNode node, GenMap map, LevelGeneratorConfigSO cfg, int levelNumber)
        {
            var unlocked = cfg.buffItems.Where(i =>
            {
                int at = cfg.unlockDb != null ? cfg.unlockDb.GetUnlockLevel(i.entityId) : 1;
                return at >= 1 && at <= levelNumber;
            }).ToList();
            if (unlocked.Count == 0) unlocked = cfg.buffItems;

            float rank = Rank(map, node, n => n.Kind is GenEntityKind.Buff or GenEntityKind.BuffRv);
            string tier = Ranks[Mathf.Min(2, (int)(rank * 3))];
            string weapon = Weapons[GenGraphBuilder.Number(node.Id) % Weapons.Length];
            return unlocked.FirstOrDefault(i => i.name == $"{weapon}_{tier}")
                   ?? unlocked.FirstOrDefault(i => i.name.EndsWith("_" + tier))
                   ?? unlocked[GenGraphBuilder.Number(node.Id) % unlocked.Count];
        }

        private static float Rank(GenMap map, GenNode node, System.Func<GenNode, bool> group)
        {
            var values = map.Nodes.Values.Where(group).Select(n => n.Value).OrderBy(v => v).ToList();
            if (values.Count <= 1) return 0f;
            return values.IndexOf(node.Value) / (float)(values.Count - 1);
        }
    }
}
