using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Booster
{
    public static class GodGuidesPathfinder
    {
        // ─── Public API ──────────────────────────────────────────────────────────
        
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
                LevelType.Normal      => FindNormalPath(startNode, startPower, mapController),
                LevelType.SaveTheGirl => FindTargetPath(startNode, startPower, EntityType.Princess, mapController),
                LevelType.Boss        => FindTargetPath(startNode, startPower, EntityType.Boss, mapController),
                _                     => new List<MapNode>()
            };
        }

        // ─── Normal Level — Greedy ────────────────────────────────────────────────

        private static List<MapNode> FindNormalPath(
            MapNode startNode,
            int startPower,
            MapController mapController)
        {
            var result      = new List<MapNode>();
            var visited     = new HashSet<string>();
            var currentNode = startNode;
            var currentPower = startPower;

            visited.Add(startNode.NodeId);
            
            int totalEnemies = CountEnemyNodes(mapController);
            int killedEnemies = 0;

            while (true)
            {
                var neighbors = GetUnvisitedNeighbors(currentNode, visited, mapController);
                if (neighbors.Count == 0) break;

                // Bước 1: collect item node kề trước (buff/debuff/key)
                var itemNode = FindBestItemNode(neighbors, currentPower);
                if (itemNode != null)
                {
                    visited.Add(itemNode.NodeId);
                    result.Add(itemNode);
                    currentPower = SimulatePowerChange(currentPower, itemNode);
                    currentNode  = itemNode;
                    continue;
                }

                // Bước 2: chọn enemy node có thể đánh + TotalPower cao nhất
                var enemyNode = FindBestEnemyNode(neighbors, currentPower);
                if (enemyNode != null)
                {
                    visited.Add(enemyNode.NodeId);
                    result.Add(enemyNode);
                    currentPower += enemyNode.TotalPower;
                    currentNode   = enemyNode;
                    killedEnemies++;
                    continue;
                }

                // Dead end — không còn node nào đi được
                GameLogger.Log($"[GodGuides] Partial path — killed {killedEnemies}/{totalEnemies} enemies. " +
                               $"Power={currentPower}, stuck at '{currentNode.NodeId}'.");
                break;
            }

            if (killedEnemies < totalEnemies)
                GameLogger.LogWarning($"[GodGuides] Could not find full solution. " +
                                      $"Showing partial path ({result.Count} nodes).");

            return result;
        }

        // ─── SaveTheGirl / Boss — BFS đến target ─────────────────────────────────

        private static List<MapNode> FindTargetPath(
            MapNode startNode,
            int startPower,
            EntityType targetType,
            MapController mapController)
        {
            // BFS simulate power theo đường đi
            var queue = new Queue<PathState>();
            var bestPowerAtNode = new Dictionary<string, int>();

            queue.Enqueue(new PathState(startNode, startPower, new List<MapNode>()));
            bestPowerAtNode[startNode.NodeId] = startPower;

            while (queue.Count > 0)
            {
                var state = queue.Dequeue();

                foreach (var neighbor in GetNeighbors(state.Node, mapController))
                {
                    if (neighbor.IsVisited) continue;
                    
                    if (HasCombatEntities(neighbor) && state.Power <= neighbor.TotalPower)
                        continue; 

                    var newPower = SimulatePowerChange(state.Power, neighbor);
                    if (bestPowerAtNode.TryGetValue(neighbor.NodeId, out var bestPower) &&
                        bestPower >= newPower)
                        continue;

                    bestPowerAtNode[neighbor.NodeId] = newPower;
                    var newPath  = new List<MapNode>(state.Path) { neighbor };
                    
                    if (HasEntityType(neighbor, targetType))
                        return newPath;

                    queue.Enqueue(new PathState(neighbor, newPower, newPath));
                }
            }

            GameLogger.LogWarning($"[GodGuides] Could not find path to {targetType}. " +
                                  "Showing empty hint.");
            return new List<MapNode>();
        }

        // ─── Helpers ─────────────────────────────────────────────────────────────

        private static List<MapNode> GetUnvisitedNeighbors(
            MapNode node,
            HashSet<string> visited,
            MapController mapController)
        {
            var result    = new List<MapNode>();
            var neighbors = mapController.GetNeighbors(node);

            foreach (var n in neighbors)
            {
                if (n == null || n.IsVisited || visited.Contains(n.NodeId)) continue;
                result.Add(n);
            }

            return result;
        }

        private static List<MapNode> GetNeighbors(MapNode node, MapController mapController)
        {
            var result    = new List<MapNode>();
            var neighbors = mapController.GetNeighbors(node);
            foreach (var n in neighbors)
                if (n != null) result.Add(n);
            return result;
        }

        /// <summary>Item node tốt nhất — ưu tiên Buff/Multiplier, tránh DeBuff nếu power đã thấp.</summary>
        private static MapNode FindBestItemNode(List<MapNode> neighbors, int currentPower)
        {
            MapNode best = null;
            int bestScore = int.MinValue;

            foreach (var node in neighbors)
            {
                if (HasCombatEntities(node)) continue;

                var rewardRoom = GetRewardRoomEntity(node);
                if (rewardRoom != null)
                {
                    int score1 = SimulatePowerChange(currentPower, node) - currentPower;
                    if (score1 <= 0) score1 = 1;

                    if (score1 > bestScore)
                    {
                        bestScore = score1;
                        best = node;
                    }

                    continue;
                }

                var item = GetItemEntity(node);
                if (item == null) continue;

                int score2 = item.ItemType switch
                {
                    ItemType.Buff        => item.Value,
                    ItemType.Multiplier  => currentPower * item.Value - currentPower,
                    ItemType.Key         => 1,  
                    ItemType.DeBuff      => currentPower - item.Value > 1 ? -item.Value : int.MinValue,
                    _                    => 0
                };

                if (score2 > bestScore)
                {
                    bestScore = score2;
                    best      = node;
                }
            }

            return best;
        }

        /// <summary>Enemy node đi được có TotalPower cao nhất.</summary>
        private static MapNode FindBestEnemyNode(List<MapNode> neighbors, int currentPower)
        {
            MapNode best     = null;
            int bestPower    = -1;

            foreach (var node in neighbors)
            {
                if (!HasCombatEntities(node)) continue;
                if (currentPower <= node.TotalPower) continue; 

                if (node.TotalPower > bestPower)
                {
                    bestPower = node.TotalPower;
                    best      = node;
                }
            }

            return best;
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
                        if (item.RequireRewardedAd)
                            break;

                        power = item.ItemType switch
                        {
                            ItemType.Buff       => power + item.Value,
                            ItemType.DeBuff     => Mathf.Max(1, power - item.Value),
                            ItemType.Multiplier => power * item.Value,
                            _                   => power
                        };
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

            foreach (var reward in rewardRoom.Rewards)
            {
                if (reward == null) continue;
                power = reward.ApplyPower(power);
            }

            return Mathf.Max(1, power);
        }

        private static bool HasCombatEntities(MapNode node)
        {
            foreach (var e in node.Entities)
                if (e.EntityType is EntityType.Enemy or EntityType.Boss) return true;
            return false;
        }

        private static bool HasEntityType(MapNode node, EntityType type)
        {
            foreach (var e in node.Entities)
                if (e.EntityType == type) return true;
            return false;
        }

        private static ItemEntity GetItemEntity(MapNode node)
        {
            foreach (var e in node.Entities)
                if (e is ItemEntity item && !item.RequireRewardedAd) return item;
            return null;
        }

        private static RewardRoomEntity GetRewardRoomEntity(MapNode node)
        {
            foreach (var e in node.Entities)
                if (e is RewardRoomEntity rewardRoom) return rewardRoom;
            return null;
        }

        private static int CountEnemyNodes(MapController mapController)
        {
            int count = 0;
            foreach (var node in mapController.GetAllNodes())
                if (!node.IsVisited && HasCombatEntities(node)) count++;
            return count;
        }

        // ─── PathState (BFS helper) ───────────────────────────────────────────────

        private readonly struct PathState
        {
            public readonly MapNode       Node;
            public readonly int           Power;
            public readonly List<MapNode> Path;

            public PathState(MapNode node, int power, List<MapNode> path)
            {
                Node  = node;
                Power = power;
                Path  = path;
            }
        }
    }
}
