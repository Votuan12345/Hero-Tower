using System.Collections.Generic;
using System.Linq;
using HeroTower.Entities;
using HeroTower.Level;
using HeroTower.Map;
using HeroTower.Relic;
using HeroTower.Shared;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor.PowerBalancer
{
    // Node thật của prefab (MapController) + Fog — tách riêng để test không cần prefab.
    public sealed class BalanceMapSource
    {
        public List<string> NodeIds = new();
        public List<(List<string> nodeIds, List<int> triggerIds)> Fogs = new();
    }

    public static class BalanceLevelReader
    {
        public const string TeleportLimit = "Teleport: tới cổng thì sang cổng cùng Pair Id như runtime (không tốn tương tác). Range Enemy không bắn khi player vừa dịch chuyển tới.";
        public const string BomberLimit = "Bomber dùng giả định trúng / né theo thiết lập, không mô phỏng thời gian và vị trí nổ.";
        public const string TimerLimit = "Timer không được mô phỏng — báo cáo chỉ xét con số.";
        public const string AutoCollectLimit = "Item autoCollect được tính như item thường (runtime hiện không dùng cờ này).";
        public const string RuntimeLimit = "Không mô phỏng Revive, Booster, Ads booster. Không tìm thấy lượt thắng trong mẫu không chứng minh level không thể thắng.";

        public static BalanceLevel Read(LevelConfigSO root, RelicDatabaseSO database, BalanceIssues issues, bool includeRelics = true)
        {
            if (root == null)
            {
                issues.Errors.Add("Chọn Root Level (LevelConfig phase 1).");
                return null;
            }

            var level = new BalanceLevel { Root = root, Database = database, StartPower = root.playerStartPower };

            foreach (var issue in LevelPhaseValidator.Validate(root))
                (issue.Severity == PhaseIssueSeverity.Error ? issues.Errors : issues.Warnings).Add(issue.Message);

            if (root.playerStartPower < 1)
                issues.Errors.Add("Start Power phải ≥ 1.");

            var pool = root.relicPoolOverride != null ? root.relicPoolOverride.Relics : database != null ? database.Relics : null;
            if (pool != null)
                level.Pool.AddRange(pool.Where(r => r != null));

            var phases = new PhaseRunState(root).Phases;
            for (int i = 0; i < phases.Count; i++)
            {
                var config = phases[i];
                if (config == null) continue;

                if (config.mapGraphSO == null)
                {
                    issues.Errors.Add($"Phase {i + 1}: thiếu MapGraphSO.");
                    continue;
                }

                var map = ReadMapSource(config.mapGraphSO, issues, i);
                if (map == null) continue;

                level.Phases.Add(BuildPhase(config, config.mapGraphSO, map, i, issues));
            }

            if (phases.Count >= 2 && includeRelics && database == null)
                issues.Errors.Add("Level ≥2 phase cần Relic Database để tính relic (hoặc tắt \"Tính relic\").");

            issues.Limit(RuntimeLimit);
            return level;
        }

        public static BalanceMapSource ReadMapSource(MapGraphSO graph, BalanceIssues issues, int phaseIndex)
        {
            var map = graph.MapPrefabEditor;
            if (map == null)
            {
                issues.Errors.Add($"Phase {phaseIndex + 1}: MapGraph '{graph.name}' chưa gán Map Prefab Editor — không đối chiếu được node thật.");
                return null;
            }

            // Giống MapController.Initialize: registry rỗng thì tự tìm node con.
            var nodes = map.GetAllNodes()?.ToList() ?? new List<MapNode>();
            if (nodes.Count == 0)
                nodes = map.GetComponentsInChildren<MapNode>(true).ToList();

            if (nodes.Any(n => n == null || string.IsNullOrEmpty(n.NodeId)))
            {
                issues.Errors.Add($"Phase {phaseIndex + 1}: Map Controller có node null hoặc thiếu NodeId.");
                return null;
            }

            var duplicated = nodes.GroupBy(n => n.NodeId).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            if (duplicated.Count > 0)
            {
                issues.Errors.Add($"Phase {phaseIndex + 1}: Map Controller có NodeId trùng: {string.Join(", ", duplicated)}.");
                return null;
            }

            var source = new BalanceMapSource { NodeIds = nodes.Select(n => n.NodeId).ToList() };

            foreach (var fog in map.GetComponentsInChildren<FogArea>(true))
            {
                var serialized = new SerializedObject(fog);
                var covered = serialized.FindProperty("coveredNodes");
                var nodeIds = new List<string>();
                for (int i = 0; i < covered.arraySize; i++)
                {
                    if (covered.GetArrayElementAtIndex(i).objectReferenceValue is MapNode node && !string.IsNullOrEmpty(node.NodeId))
                        nodeIds.Add(node.NodeId);
                }

                source.Fogs.Add((nodeIds, fog.RequiredTriggerIds.ToList()));
            }

            return source;
        }

        public static BalancePhase BuildPhase(LevelConfigSO config, MapGraphSO graph, BalanceMapSource map, int phaseIndex, BalanceIssues issues)
        {
            string prefix = $"Phase {phaseIndex + 1}";
            var phase = new BalancePhase
            {
                Index = phaseIndex,
                Config = config,
                LevelType = config.levelType,
                StartNodeId = config.playerStartNodeId
            };

            var mapIds = new HashSet<string>(map.NodeIds);
            var graphNodes = graph.Nodes.Where(n => n != null && !string.IsNullOrEmpty(n.id)).ToList();
            var graphIds = new HashSet<string>(graphNodes.Select(n => n.id));

            foreach (var missing in map.NodeIds.Where(id => !graphIds.Contains(id)))
                issues.Errors.Add($"{prefix}: node '{missing}' của Map Controller không có trong graph đã lưu. Lưu lại graph trước.");

            foreach (var data in graphNodes)
            {
                if (!mapIds.Contains(data.id) || phase.Nodes.ContainsKey(data.id)) continue;

                var node = new BalanceNode
                {
                    Id = data.id,
                    Phase = phaseIndex,
                    IsStart = data.id == config.playerStartNodeId
                };

                foreach (var neighbor in data.neighborIds)
                {
                    if (mapIds.Contains(neighbor) && !node.Neighbors.Contains(neighbor))
                        node.Neighbors.Add(neighbor);
                }

                phase.Nodes[data.id] = node;
            }

            // MapController.SetupNeighbors chỉ dùng neighborIds của chính node → cạnh có hướng như runtime.
            foreach (var node in phase.Nodes.Values)
            {
                foreach (var neighbor in node.Neighbors)
                {
                    if (!phase.Nodes[neighbor].Neighbors.Contains(node.Id))
                        issues.Warnings.Add($"{prefix}: cạnh {node.Id} → {neighbor} chỉ có một chiều (không đi ngược {neighbor} → {node.Id} được) — kiểm tra lại graph.");
                }
            }

            // Node ảo: có trong graph / spawn của LevelConfig nhưng không có trên Map Controller → runtime bỏ qua (LevelLoader), tool cũng vậy.
            var ignoredGraph = graphNodes.Where(n => !mapIds.Contains(n.id)).Select(n => n.id).ToList();
            var ignoredSpawns = config.spawnConfigs?.Where(s => s != null && !mapIds.Contains(s.nodeId ?? "")).Select(s => s.nodeId).ToList() ?? new List<string>();
            if (ignoredGraph.Count > 0 || ignoredSpawns.Count > 0)
                issues.Warnings.Add($"{prefix}: bỏ qua {ignoredGraph.Count} node graph ({Ids(ignoredGraph)}) và {ignoredSpawns.Count} spawn ({Ids(ignoredSpawns)}) "
                    + "không có trên Map Controller — không mô phỏng, không đề xuất (dữ liệu không bị xoá).");

            if (!phase.Nodes.ContainsKey(config.playerStartNodeId ?? ""))
                issues.Errors.Add($"{prefix}: start node '{config.playerStartNodeId}' không có trên Map Controller.");

            ReadSpawns(config, phase, prefix, issues);

            foreach (var fog in map.Fogs)
            {
                foreach (var nodeId in fog.nodeIds)
                {
                    if (!phase.Nodes.TryGetValue(nodeId, out var node)) continue;
                    if (fog.triggerIds.Count == 0)
                    {
                        node.FogPermanent = true;
                        issues.Warnings.Add($"{prefix}/{nodeId}: Fog không có Required Trigger Id — runtime không bao giờ mở, node luôn bị che.");
                    }

                    foreach (var trigger in fog.triggerIds)
                    {
                        if (!node.FogTriggerIds.Contains(trigger))
                            node.FogTriggerIds.Add(trigger);
                    }
                }
            }

            ValidatePhase(config, phase, prefix, issues);
            return phase;
        }

        private static string Ids(List<string> ids) =>
            ids.Count == 0 ? "-" : string.Join(", ", ids.OrderBy(id => id.Length).ThenBy(id => id, System.StringComparer.Ordinal));

        private static void ReadSpawns(LevelConfigSO config, BalancePhase phase, string prefix, BalanceIssues issues)
        {
            if (config.spawnConfigs == null) return;

            var seen = new HashSet<string>();
            for (int s = 0; s < config.spawnConfigs.Count; s++)
            {
                var spawn = config.spawnConfigs[s];
                if (spawn == null || !phase.Nodes.TryGetValue(spawn.nodeId ?? "", out var node)) continue;

                if (!seen.Add(spawn.nodeId))
                {
                    issues.Errors.Add($"{prefix}: node '{spawn.nodeId}' có nhiều spawn config.");
                    continue;
                }

                if (node.IsStart && spawn.entities is { Count: > 0 })
                {
                    issues.Warnings.Add($"{prefix}: start node '{node.Id}' có entity — bỏ qua khi mô phỏng.");
                    continue;
                }

                node.SpawnConfigIndex = s;
                if (spawn.entities == null) continue;

                for (int e = 0; e < spawn.entities.Count; e++)
                {
                    var entry = spawn.entities[e];
                    if (entry?.data == null) continue;

                    var entity = BuildEntity(entry, config.levelType, $"{prefix}/{node.Id}", issues);
                    entity.SpawnIndex = e;
                    node.Entities.Add(entity);
                }
            }
        }

        private static BalanceEntity BuildEntity(EntityEntry entry, LevelType levelType, string where, BalanceIssues issues)
        {
            var kind = Classify(entry, levelType, out var itemType);
            var entity = new BalanceEntity { Kind = kind, Data = entry.data, ItemType = itemType };

            switch (entry.data)
            {
                case EnemyDataSO enemy:
                    entity.Current = entry.GetEffectivePower();
                    entity.Tier = enemy.energyTier;
                    if (enemy is RangeEnemyDataSO range)
                    {
                        entity.RangedDamage = entry.GetEffectiveRangeAttackDamage();
                        entity.RangedRadius = Mathf.Max(1, range.awakeAttackRadius);
                    }

                    if (enemy is BomberDataSO)
                    {
                        entity.BombRadius = entry.GetEffectiveExplosionRadius();
                        issues.Limit(BomberLimit);
                    }

                    break;

                case ItemDataSO item:
                    entity.Current = Mathf.Abs(entry.GetEffectiveValue());
                    entity.IsWeapon = item.IsWeapon;
                    entity.IsSword = item.IsWeapon && item.weaponData.weaponType is WeaponType.Sword or WeaponType.Sword_God;
                    entity.IsBombTrap = item.isBombTrap;
                    entity.IsBow = item.IsWeapon && item.weaponData.weaponType == WeaponType.Bow;
                    entity.IsTrap = item.itemType == ItemType.DeBuff;
                    if (item.autoCollect)
                        issues.Limit(AutoCollectLimit);
                    break;

                case RewardRoomDataSO room:
                    ReadRewardRoom(entry, room, entity);
                    break;

                case LeverDataSO:
                    entity.LeverTriggerId = entry.GetEffectiveLeverTriggerId();
                    break;

                case DoorDataSO:
                    entity.RequiredTriggerIds.AddRange(entry.GetEffectiveRequiredTriggerIds());
                    break;

                case TeleportGateDataSO:
                    entity.TeleportPairId = entry.GetEffectiveTeleportPairId();
                    issues.Limit(TeleportLimit);
                    break;
            }

            entity.Value = entity.Current;

            if (entry.requireRewardedAd)
            {
                if (kind == BalanceEntityKind.Item)
                    entity.IsRv = true;
                else
                    issues.Warnings.Add($"{where}: requireRewardedAd trên {entry.data.GetType().Name} không được hỗ trợ — bỏ qua cờ RV.");
            }

            return entity;
        }

        private static void ReadRewardRoom(EntityEntry entry, RewardRoomDataSO room, BalanceEntity entity)
        {
            var ambushEnemy = entry.overrideRewardRoomContent && entry.rewardRoomAmbushEnemyDataOverride != null
                ? entry.rewardRoomAmbushEnemyDataOverride
                : room.ambushEnemyData;
            if (entity.Kind == BalanceEntityKind.Ambush && ambushEnemy != null)
                entity.Tier = ambushEnemy.energyTier;

            if (entry.overrideRewardRoomContent)
            {
                if (entity.Kind == BalanceEntityKind.Ambush)
                    entity.AmbushPower = entry.rewardRoomAmbushPowerOverride > 0 ? entry.rewardRoomAmbushPowerOverride : ambushEnemy != null ? ambushEnemy.power : 0;
                else if (entry.rewardRoomRewardsOverride != null)
                {
                    entity.Rewards.AddRange(entry.rewardRoomRewardsOverride);
                }

                return;
            }

            if (entity.Kind == BalanceEntityKind.Ambush)
                entity.AmbushPower = room.GetAmbushEnemyPower();
            else if (room.rewards != null)
                entity.Rewards.AddRange(room.rewards);
        }

        public static BalanceEntityKind Classify(EntityEntry entry, LevelType levelType, out ItemType effectiveType)
        {
            effectiveType = default;
            switch (entry.data)
            {
                case BossEntityDataSO:
                    return BalanceEntityKind.Boss;
                case EnemyDataSO:
                    return BalanceEntityKind.Enemy;
                case ItemDataSO item:
                    effectiveType = entry.GetEffectiveItemType() ?? item.itemType;
                    return effectiveType == ItemType.Key ? BalanceEntityKind.Key : BalanceEntityKind.Item;
                case RewardRoomDataSO room:
                    var mode = entry.overrideRewardRoomContent ? entry.rewardRoomContentModeOverride : room.contentMode;
                    return mode == RewardRoomContentMode.EnemyAmbush ? BalanceEntityKind.Ambush : BalanceEntityKind.RewardRoom;
                case PrincessDataSO:
                    return BalanceEntityKind.Princess;
                case EndRoomDataSO:
                    return BalanceEntityKind.EndRoom;
                case LeverDataSO:
                    return BalanceEntityKind.Lever;
                case DoorDataSO door:
                    return door.isPhaseExit ? BalanceEntityKind.PhaseDoor : BalanceEntityKind.Door;
                case TeleportGateDataSO:
                    return BalanceEntityKind.Teleport;
                default:
                    return BalanceEntityKind.Ignored;
            }
        }

        private static void ValidatePhase(LevelConfigSO config, BalancePhase phase, string prefix, BalanceIssues issues)
        {
            if (!phase.Nodes.Values.Any(n => n.IsGoal(phase.LevelType)))
                issues.Errors.Add($"{prefix}: không có goal (Princess / EndRoom, hoặc Boss ở level Boss).");

            foreach (var node in phase.Nodes.Values)
            {
                var resolved = node.Resolved();
                var lost = node.Entities.Where(e => !resolved.Contains(e)
                    && e.Kind is not (BalanceEntityKind.Ignored or BalanceEntityKind.Teleport or BalanceEntityKind.Door)).ToList();
                if (lost.Count > 0)
                    issues.Warnings.Add($"{prefix}/{node.Id}: node có nhiều loại tương tác — game chỉ xử lý {resolved.FirstOrDefault()?.Kind}, không nhận được: {string.Join(", ", lost.Select(e => e.Kind))}.");
            }

            var levers = new HashSet<int>(phase.Nodes.Values.SelectMany(n => n.Entities)
                .Where(e => e.Kind == BalanceEntityKind.Lever).Select(e => e.LeverTriggerId));

            foreach (var node in phase.Nodes.Values)
            {
                foreach (var door in node.Entities.Where(e => e.Kind == BalanceEntityKind.Door))
                {
                    if (door.RequiredTriggerIds.Count == 0)
                        issues.Errors.Add($"{prefix}/{node.Id}: Door không có Required Trigger Id — không bao giờ mở.");

                    foreach (var id in door.RequiredTriggerIds.Where(id => !levers.Contains(id)))
                        issues.Errors.Add($"{prefix}/{node.Id}: Door cần Trigger Id {id} nhưng không Lever nào trong phase có id này.");
                }

                foreach (var id in node.FogTriggerIds.Where(id => !levers.Contains(id)))
                    issues.Warnings.Add($"{prefix}/{node.Id}: Fog cần Trigger Id {id} nhưng không Lever nào có — node luôn bị che.");
            }

            // Runtime ghép cổng theo Pair Id; lẻ cặp thì cổng không dịch chuyển (thừa cổng: lấy cổng gặp đầu tiên).
            var gates = phase.Nodes.Values.SelectMany(n => n.Entities.Where(e => e.Kind == BalanceEntityKind.Teleport).Select(e => (node: n.Id, pair: e.TeleportPairId)));
            foreach (var group in gates.GroupBy(g => g.pair))
            {
                string nodes = string.Join(", ", group.Select(g => g.node));
                if (group.Key < 0)
                    issues.Warnings.Add($"{prefix}: Teleport ở {nodes} không có Pair Id hợp lệ — không dịch chuyển.");
                else if (group.Count() != 2)
                    issues.Warnings.Add($"{prefix}: Teleport Pair Id {group.Key} có {group.Count()} cổng ({nodes}), cần đúng 1 cặp.");
            }

            if (config.timerSeconds > 0)
                issues.Limit(TimerLimit);
        }
    }
}
