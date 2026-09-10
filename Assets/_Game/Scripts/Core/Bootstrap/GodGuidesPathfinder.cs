using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Booster
{
    public static class GodGuidesPathfinder
    {
        public static List<MapNode> FindHintPath(
            MapNode startNode,
            int startPower,
            WeaponType startWeapon,
            bool isWeaponLocked,
            LevelType levelType,
            MapController mapController)
        {
            if (startNode == null || mapController == null)
                return new List<MapNode>();

            return levelType switch
            {
                LevelType.Normal => FindTargetPath(startNode, startPower, startWeapon, isWeaponLocked, EntityType.EndRoom, mapController),
                LevelType.SaveTheGirl => FindTargetPath(startNode, startPower, startWeapon, isWeaponLocked, EntityType.Princess, mapController),
                LevelType.Boss => FindTargetPath(startNode, startPower, startWeapon, isWeaponLocked, EntityType.Boss, mapController),
                _ => new List<MapNode>()
            };
        }

        //private static List<MapNode> FindTargetPath(
        //    MapNode startNode,
        //    int startPower,
        //    WeaponType startWeapon,
        //    bool isWeaponLocked,
        //    EntityType targetType,
        //    MapController mapController)
        //{
        //    var teleportPartners = BuildTeleportPartnerLookup(mapController);

        //    var queue = new Queue<PathState>();
        //    var bestScoreAtNode = new Dictionary<(string NodeId, WeaponType Weapon), NodeScore>();
        //    var startVisited = new HashSet<string> { startNode.NodeId };
        //    List<MapNode> bestTargetPath = null;
        //    var bestTargetScore = new NodeScore(int.MinValue, int.MaxValue);

        //    queue.Enqueue(new PathState(startNode, startPower, startWeapon, new List<MapNode>(), startVisited));
        //    bestScoreAtNode[(startNode.NodeId, startWeapon)] = new NodeScore(startPower, 0);

        //    while (queue.Count > 0)
        //    {
        //        var state = queue.Dequeue();

        //        foreach (var neighbor in GetNeighbors(state.Node, mapController, teleportPartners))
        //        {
        //            if (!neighbor.CanVisit && neighbor.IsBlocked) continue;
        //            if (state.Visited.Contains(neighbor.NodeId)) continue;
        //            if (!CanEnterNode(neighbor, state.Power, state.Weapon)) continue;

        //            var newPower = SimulatePowerChange(state.Power, neighbor, state.Weapon);
        //            var newWeapon = SimulateWeaponChange(state.Weapon, neighbor, isWeaponLocked);
        //            var newPath = new List<MapNode>(state.Path) { neighbor };
        //            var newScore = new NodeScore(newPower, newPath.Count);

        //            if (HasEntityType(neighbor, targetType))
        //            {
        //                if (IsBetterTargetPath(newScore, bestTargetScore))
        //                {
        //                    bestTargetScore = newScore;
        //                    bestTargetPath = newPath;
        //                }

        //                continue;
        //            }

        //            var key = (neighbor.NodeId, newWeapon);
        //            if (bestScoreAtNode.TryGetValue(key, out var bestScore) &&
        //                bestScore.Power >= newScore.Power &&
        //                bestScore.Length <= newScore.Length)
        //            {
        //                continue;
        //            }

        //            bestScoreAtNode[key] = newScore;
        //            var newVisited = new HashSet<string>(state.Visited) { neighbor.NodeId };

        //            queue.Enqueue(new PathState(neighbor, newPower, newWeapon, newPath, newVisited));
        //        }
        //    }

        //    if (bestTargetPath != null)
        //        return bestTargetPath;

        //    GameLogger.LogWarning($"[GodGuides] Could not find path to {targetType}. Showing empty hint.");
        //    return new List<MapNode>();
        //}

        private static List<MapNode> FindTargetPath(
            MapNode startNode,
            int startPower,
            WeaponType startWeapon,
            bool isWeaponLocked,
            EntityType targetType,
            MapController mapController)
        {
            var teleportPartners = BuildTeleportPartnerLookup(mapController);
            var visited = new HashSet<string> { startNode.NodeId };
            var path = new List<MapNode>();
            List<MapNode> bestPath = null;
            var bestScore = new NodeScore(int.MinValue, int.MaxValue);

            SearchPath(
                startNode, startPower, startWeapon, isWeaponLocked, targetType,
                mapController, teleportPartners, visited, path,
                ref bestPath, ref bestScore);

            if (bestPath != null)
                return bestPath;

            GameLogger.LogWarning($"[GodGuides] Could not find path to {targetType}. Showing empty hint.");
            return new List<MapNode>();
        }

        // Exhaustive DFS backtracking — only Visited-set prevents revisiting a node
        // within the same simulated path (no power/length domination pruning, since
        // two paths with the same (node, power, length) can still lead to different
        // future outcomes depending on which nodes remain unvisited along each).
        // Safe for ~30-node maps; revisit if map size grows significantly.
        private static void SearchPath(
            MapNode node,
            int power,
            WeaponType weapon,
            bool isWeaponLocked,
            EntityType targetType,
            MapController mapController,
            Dictionary<string, MapNode> teleportPartners,
            HashSet<string> visited,
            List<MapNode> path,
            ref List<MapNode> bestPath,
            ref NodeScore bestScore)
        {
            foreach (var neighbor in GetNeighbors(node, mapController, teleportPartners))
            {
                if (neighbor.IsHardBlocked) continue;
                if (!neighbor.CanVisit && neighbor.IsBlocked) continue;
                if (visited.Contains(neighbor.NodeId)) continue;
                if (!CanEnterNode(neighbor, power, weapon)) continue;

                var newPower = SimulatePowerChange(power, neighbor, weapon);
                var newWeapon = SimulateWeaponChange(weapon, neighbor, isWeaponLocked);

                path.Add(neighbor);
                visited.Add(neighbor.NodeId);

                if (HasEntityType(neighbor, targetType))
                {
                    var candidateScore = new NodeScore(newPower, path.Count);
                    if (IsBetterTargetPath(candidateScore, bestScore))
                    {
                        bestScore = candidateScore;
                        bestPath = new List<MapNode>(path);
                    }
                }
                else
                {
                    SearchPath(
                        neighbor, newPower, newWeapon, isWeaponLocked, targetType,
                        mapController, teleportPartners, visited, path,
                        ref bestPath, ref bestScore);
                }

                path.RemoveAt(path.Count - 1);
                visited.Remove(neighbor.NodeId);
            }
        }

        private static List<MapNode> GetNeighbors(
            MapNode node,
            MapController mapController,
            Dictionary<string, MapNode> teleportPartners)
        {
            var result = new List<MapNode>();
            var neighbors = mapController.GetNeighbors(node);

            foreach (var neighbor in neighbors)
            {
                if (neighbor != null)
                    result.Add(neighbor);
            }

            if (teleportPartners.TryGetValue(node.NodeId, out var partner) && partner != null)
                result.Add(partner);

            return result;
        }

        private static Dictionary<string, MapNode> BuildTeleportPartnerLookup(MapController mapController)
        {
            var gatesByPair = new Dictionary<int, List<MapNode>>();

            foreach (var node in mapController.GetAllNodes())
            {
                foreach (var entity in node.Entities)
                {
                    if (entity is TeleportGateEntity gate)
                    {
                        if (!gatesByPair.TryGetValue(gate.PairId, out var list))
                        {
                            list = new List<MapNode>();
                            gatesByPair[gate.PairId] = list;
                        }

                        list.Add(node);
                    }
                }
            }

            var partners = new Dictionary<string, MapNode>();

            foreach (var kvp in gatesByPair)
            {
                var nodes = kvp.Value;

                if (nodes.Count != 2)
                {
                    GameLogger.LogWarning(
                        $"[GodGuides] Teleport PairId {kvp.Key} co {nodes.Count} gate (expected 2). Bo qua.");
                    continue;
                }

                partners[nodes[0].NodeId] = nodes[1];
                partners[nodes[1].NodeId] = nodes[0];
            }

            return partners;
        }

        // ─── Power Simulation ────────────────────────────────────────────────

        private static int SimulatePowerChange(int power, MapNode node, WeaponType weapon)
        {
            foreach (var entity in node.Entities)
            {
                switch (entity)
                {
                    case EnemyEntity enemy:
                        power += enemy.Power;
                        break;
                    
                    case TrapEntity trap:
                        if (weapon != WeaponType.Bow)
                            ApplyItemPowerChange(power, trap, out power);
                        break;

                    case ItemEntity item:
                        ApplyItemPowerChange(power, item, out power);
                        break;

                    case RewardRoomEntity rewardRoom:
                        power = SimulateRewardRoomPower(power, rewardRoom, weapon);
                        break;
                }
            }

            return power;
        }

        private static int SimulateRewardRoomPower(int power, RewardRoomEntity rewardRoom, WeaponType weapon)
        {
            if (rewardRoom == null)
                return power;

            if (rewardRoom.IsEnemyAmbush)
            {
                bool hasSword = weapon is WeaponType.Sword or WeaponType.Sword_God;
                return hasSword ? power : power - rewardRoom.AmbushEnemyPower;
            }

            foreach (var reward in rewardRoom.Rewards)
            {
                if (reward != null)
                    power = reward.ApplyPower(power);
            }

            return Mathf.Max(1, power);
        }

        // ─── Weapon Simulation ─────────────────────────────────────────

        private static WeaponType SimulateWeaponChange(WeaponType currentWeapon, MapNode node, bool weaponLocked)
        {
            if (weaponLocked)
                return currentWeapon; // God Blessing: vũ khí không đổi bất kể nhặt gì

            foreach (var entity in node.Entities)
            {
                if (entity is not ItemEntity item) continue;

                var itemData = item.GetData<ItemDataSO>();
                
                if (item.RequireRewardedAd) continue;  // ignore ads
                if (itemData != null && itemData.IsWeapon)
                    currentWeapon = itemData.weaponData.weaponType;
            }

            return currentWeapon;
        }

        // ─── Entry Gate Checks ───────────────────────────────────────────────

        private static bool CanEnterNode(MapNode node, int currentPower, WeaponType weapon)
        {
            if (HasCombatEntities(node))
            {
                if (currentPower <= node.TotalPower)
                    return false;

                currentPower += node.TotalPower;
            }

            foreach (var entity in node.Entities)
            {
                switch (entity)
                {
                    case TrapEntity trap:
                        if (weapon != WeaponType.Bow &&
                            !ApplyItemPowerChange(currentPower, trap, out currentPower))
                        {
                            return false;
                        }
                        break;

                    case ItemEntity item:
                        if (!ApplyItemPowerChange(currentPower, item, out currentPower))
                            return false;
                        break;

                    case RewardRoomEntity rewardRoom:
                        if (!ApplyRewardRoomPowerChange(currentPower, rewardRoom, weapon, out currentPower))
                            return false;
                        break;
                }
            }

            return true;
        }

        private static bool ApplyRewardRoomPowerChange(
            int currentPower,
            RewardRoomEntity rewardRoom,
            WeaponType weapon,
            out int nextPower)
        {
            nextPower = currentPower;
            if (rewardRoom == null)
                return true;

            if (rewardRoom.IsEnemyAmbush)
            {
                bool hasSword = weapon is WeaponType.Sword or WeaponType.Sword_God;
                if (hasSword)
                    return true; 

                var enemyPower = rewardRoom.AmbushEnemyPower;
                if (currentPower - enemyPower <= 0)
                    return false;

                nextPower = currentPower - enemyPower;
                return true;
            }

            nextPower = SimulateRewardRoomPower(currentPower, rewardRoom, weapon);
            return true;
        }

        private static bool ApplyItemPowerChange(int currentPower, ItemEntity item, out int nextPower)
        {
            nextPower = currentPower;
            if (item == null || item.RequireRewardedAd)
                return true;

            var value = Mathf.Abs(item.Value);
            switch (item.ItemType)
            {
                case ItemType.Buff:
                    nextPower = currentPower + value;
                    return true;
                case ItemType.DeBuff:
                    if (currentPower - value <= 0)
                        return false;

                    nextPower = currentPower - value;
                    return true;
                case ItemType.Multiplier:
                    if (value > 0)
                        nextPower = currentPower * value;
                    return true;
                default:
                    return true;
            }
        }

        private static bool HasCombatEntities(MapNode node)
        {
            foreach (var entity in node.Entities)
            {
                if (entity.EntityType is EntityType.Enemy or EntityType.Boss)
                    return true;
            }

            return false;
        }

        private static bool HasEntityType(MapNode node, EntityType type)
        {
            foreach (var entity in node.Entities)
            {
                if (entity.EntityType == type)
                    return true;
            }

            return false;
        }

        private static bool IsBetterTargetPath(NodeScore candidate, NodeScore currentBest)
        {
            if (candidate.Length != currentBest.Length)
                return candidate.Length < currentBest.Length;   

            return candidate.Power > currentBest.Power;           
        }

        //private readonly struct PathState
        //{
        //    public readonly MapNode Node;
        //    public readonly int Power;
        //    public readonly WeaponType Weapon;
        //    public readonly List<MapNode> Path;
        //    public readonly HashSet<string> Visited;

        //    public PathState(MapNode node, int power, WeaponType weapon, List<MapNode> path, HashSet<string> visited)
        //    {
        //        Node = node;
        //        Power = power;
        //        Weapon = weapon;
        //        Path = path;
        //        Visited = visited;
        //    }
        //}

        private readonly struct NodeScore
        {
            public readonly int Power;
            public readonly int Length;

            public NodeScore(int power, int length)
            {
                Power = power;
                Length = length;
            }
        }
    }
}