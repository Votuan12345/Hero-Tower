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
            LevelType levelType,
            MapController mapController)
        {
            if (startNode == null || mapController == null)
                return new List<MapNode>();

            return levelType switch
            {
                LevelType.Normal => FindTargetPath(startNode, startPower, EntityType.EndRoom, mapController),
                LevelType.SaveTheGirl => FindTargetPath(startNode, startPower, EntityType.Princess, mapController),
                LevelType.Boss => FindTargetPath(startNode, startPower, EntityType.Boss, mapController),
                _ => new List<MapNode>()
            };
        }

        private static List<MapNode> FindTargetPath(
            MapNode startNode,
            int startPower,
            EntityType targetType,
            MapController mapController)
        {
            var teleportPartners = BuildTeleportPartnerLookup(mapController);
            
            var queue = new Queue<PathState>();
            var bestScoreAtNode = new Dictionary<string, NodeScore>();
            var startVisited = new HashSet<string> { startNode.NodeId };
            List<MapNode> bestTargetPath = null;
            var bestTargetScore = new NodeScore(int.MinValue, int.MaxValue);

            queue.Enqueue(new PathState(startNode, startPower, new List<MapNode>(), startVisited));
            bestScoreAtNode[startNode.NodeId] = new NodeScore(startPower, 0);

            while (queue.Count > 0)
            {
                var state = queue.Dequeue();

                foreach (var neighbor in GetNeighbors(state.Node, mapController, teleportPartners))
                {
                    if (!neighbor.CanVisit && neighbor.IsBlocked) continue;
                    if (state.Visited.Contains(neighbor.NodeId)) continue;
                    if (!CanEnterNode(neighbor, state.Power)) continue;

                    var newPower = SimulatePowerChange(state.Power, neighbor);
                    var newPath = new List<MapNode>(state.Path) { neighbor };
                    var newScore = new NodeScore(newPower, newPath.Count);

                    if (HasEntityType(neighbor, targetType))
                    {
                        if (IsBetterTargetPath(newScore, bestTargetScore))
                        {
                            bestTargetScore = newScore;
                            bestTargetPath = newPath;
                        }

                        continue;
                    }

                    if (bestScoreAtNode.TryGetValue(neighbor.NodeId, out var bestScore) &&
                        bestScore.Power >= newScore.Power &&
                        bestScore.Length <= newScore.Length)
                    {
                        continue;
                    }

                    bestScoreAtNode[neighbor.NodeId] = newScore;
                    var newVisited = new HashSet<string>(state.Visited) { neighbor.NodeId };

                    queue.Enqueue(new PathState(neighbor, newPower, newPath, newVisited));
                }
            }

            if (bestTargetPath != null)
                return bestTargetPath;

            GameLogger.LogWarning($"[GodGuides] Could not find path to {targetType}. Showing empty hint.");
            return new List<MapNode>();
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

        private static int SimulatePowerChange(int power, MapNode node)
        {
            foreach (var entity in node.Entities)
            {
                switch (entity)
                {
                    case EnemyEntity enemy:
                        power += enemy.Power;
                        break;

                    case ItemEntity item:
                        ApplyItemPowerChange(power, item, out power);
                        break;

                    case RewardRoomEntity rewardRoom:
                        power = SimulateRewardRoomPower(power, rewardRoom);
                        break;
                }
            }

            return power;
        }

        private static int SimulateRewardRoomPower(int power, RewardRoomEntity rewardRoom)
        {
            if (rewardRoom == null)
                return power;

            if (rewardRoom.IsEnemyAmbush)
                return power - rewardRoom.AmbushEnemyPower;

            foreach (var reward in rewardRoom.Rewards)
            {
                if (reward != null)
                    power = reward.ApplyPower(power);
            }

            return Mathf.Max(1, power);
        }

        private static bool CanEnterNode(MapNode node, int currentPower)
        {
            if (HasCombatEntities(node))
            {
                if (currentPower <= node.TotalPower)
                    return false;

                currentPower += node.TotalPower;
            }

            foreach (var entity in node.Entities)
            {
                if (entity is ItemEntity item && !ApplyItemPowerChange(currentPower, item, out currentPower))
                    return false;

                if (entity is RewardRoomEntity rewardRoom &&
                    !ApplyRewardRoomPowerChange(currentPower, rewardRoom, out currentPower))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool ApplyRewardRoomPowerChange(
            int currentPower,
            RewardRoomEntity rewardRoom,
            out int nextPower)
        {
            nextPower = currentPower;
            if (rewardRoom == null)
                return true;

            if (rewardRoom.IsEnemyAmbush)
            {
                var enemyPower = rewardRoom.AmbushEnemyPower;
                if (currentPower - enemyPower <= 0)
                    return false;

                nextPower = currentPower - enemyPower;
                return true;
            }

            nextPower = SimulateRewardRoomPower(currentPower, rewardRoom);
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
            if (candidate.Power != currentBest.Power)
                return candidate.Power > currentBest.Power;

            return candidate.Length < currentBest.Length;
        }

        private readonly struct PathState
        {
            public readonly MapNode Node;
            public readonly int Power;
            public readonly List<MapNode> Path;
            public readonly HashSet<string> Visited;

            public PathState(MapNode node, int power, List<MapNode> path, HashSet<string> visited)
            {
                Node = node;
                Power = power;
                Path = path;
                Visited = visited;
            }
        }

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
