using System.Linq;
using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Gameplay
{
    public enum InteractionResultType
    {
        Empty,
        CombatWin,
        CombatLose,
        BuffCollected,
        DeBuffCollected,
        MultiplierCollected,
        KeyCollected,
        PrincessRescued,
        EndRoomReached,
        RewardRoomCollected,
        TeleportGateReached,
        LeverActivated,
    }

    public struct InteractionResult
    {
        public InteractionResultType ResultType;
        public int PowerDelta;       
        public float PowerMultiplier;
        public bool ShouldDefeatNode;
        public bool KeyCollected;
        public bool IsLethal;      
        public int CoinDelta;
        public int RevivePower;
        
        public static InteractionResult Empty => new()
        {
            ResultType = InteractionResultType.Empty,
            PowerMultiplier = 0f,
            CoinDelta       = 0
        };
    }

    public static class InteractionResolver
    {
        public static InteractionResult Resolve(MapNode node, int playerPower)
        {
            if (node == null || !node.IsInteractable)
                return InteractionResult.Empty;
            
            int coinDelta = CollectCoinsOnNode(node);

            if (!node.IsBlocked)
            {
                var empty = InteractionResult.Empty;
                empty.CoinDelta = coinDelta;
                return empty;
            }

            InteractionResult result;

            if (HasCombatTarget(node))
                result = ResolveCombat(node, playerPower);
            else if (node.Entities.OfType<TeleportGateEntity>().Any())         
                result = new InteractionResult { ResultType = InteractionResultType.TeleportGateReached };
            else if (node.Entities.OfType<LeverEntity>().FirstOrDefault(l => l != null && l.IsActive && !l.IsActivated) is { } lever)
                result = new InteractionResult { ResultType = InteractionResultType.LeverActivated };
            else if (node.Entities.OfType<ItemEntity>().FirstOrDefault() is { } item)
                result = ResolveItem(item, playerPower);
            else if (node.Entities.OfType<RewardRoomEntity>().Any())
                result = new InteractionResult { ResultType = InteractionResultType.RewardRoomCollected };
            else if (node.Entities.OfType<PrincessEntity>().Any())
                result = new InteractionResult { ResultType = InteractionResultType.PrincessRescued };
            else if (node.Entities.OfType<EndRoomEntity>().Any())
                result = new InteractionResult { ResultType = InteractionResultType.EndRoomReached };
            else
                result = InteractionResult.Empty;

            result.CoinDelta = coinDelta;
            return result;
        }

        private static bool HasCombatTarget(MapNode node)
        {
            return node.Entities.Any(e => e.EntityType is EntityType.Enemy or EntityType.Boss or EntityType.RangeEnemy);
        }

        private static InteractionResult ResolveCombat(MapNode node, int playerPower)
        {
            var enemyPower = node.TotalPower;
            if (playerPower > enemyPower)
            {
                return new InteractionResult
                {
                    ResultType = InteractionResultType.CombatWin,
                    PowerDelta = enemyPower,
                    ShouldDefeatNode = true,
                    RevivePower      = enemyPower + 1
                };
            }

            return new InteractionResult
            {
                ResultType = InteractionResultType.CombatLose,
                RevivePower = enemyPower + 1
            };
        }

        public static InteractionResult ResolveItem(ItemEntity item, int playerPower)
        {
            return item.ItemType switch
            {
                ItemType.Buff => new InteractionResult
                {
                    ResultType = InteractionResultType.BuffCollected,
                    PowerDelta = Mathf.Abs(item.Value)
                },

                ItemType.DeBuff => new InteractionResult
                {
                    ResultType = InteractionResultType.DeBuffCollected,
                    PowerDelta = -Mathf.Abs(item.Value),                       
                    IsLethal = playerPower - Mathf.Abs(item.Value) <= 0,
                    RevivePower = item.Value + 1
                },

                ItemType.Multiplier => new InteractionResult
                {
                    ResultType = InteractionResultType.MultiplierCollected,
                    PowerMultiplier = Mathf.Abs(item.Value)                    
                },

                ItemType.Key => new InteractionResult
                {
                    ResultType = InteractionResultType.KeyCollected,
                    KeyCollected = true
                },

                _ => InteractionResult.Empty
            };
        }

        private static int GetClampedDebuffValue(int playerPower, int itemValue)
        {
            return playerPower - itemValue < 1 ? UnityEngine.Mathf.Max(0, playerPower - 1) : itemValue;
        }
        
        private static int CollectCoinsOnNode(MapNode node)
        {
            int total = 0;
            foreach (var entity in node.Entities)
            {
                if (entity is CoinEntity coin)
                    total += coin.Value;
            }
            return total;
        }
    }
}
