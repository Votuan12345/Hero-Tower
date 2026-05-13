using System.Linq;
using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Shared;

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
        PrincessRescued
    }

    public struct InteractionResult
    {
        public InteractionResultType ResultType;
        public int PowerDelta;       
        public float PowerMultiplier;
        public bool ShouldDefeatNode;
        public bool KeyCollected;
        public bool IsLethal;      

        public static InteractionResult Empty => new()
        {
            ResultType = InteractionResultType.Empty,
            PowerMultiplier = 0f
        };
    }

    public static class InteractionResolver
    {
        public static InteractionResult Resolve(MapNode node, int playerPower)
        {
            if (node == null || !node.IsBlocked)
                return InteractionResult.Empty;

            if (HasCombatTarget(node))
                return ResolveCombat(node, playerPower);

            var item = node.Entities.OfType<ItemEntity>().FirstOrDefault();
            if (item != null)
                return ResolveItem(item, playerPower);

            var princess = node.Entities.OfType<PrincessEntity>().FirstOrDefault();
            if (princess != null)
            {
                return new InteractionResult
                {
                    ResultType = InteractionResultType.PrincessRescued
                };
            }

            return InteractionResult.Empty;
        }

        private static bool HasCombatTarget(MapNode node)
        {
            return node.Entities.Any(e => e.EntityType is EntityType.Enemy or EntityType.Boss);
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
                    ShouldDefeatNode = true
                };
            }

            return new InteractionResult
            {
                ResultType = InteractionResultType.CombatLose
            };
        }

        private static InteractionResult ResolveItem(ItemEntity item, int playerPower)
        {
            return item.ItemType switch
            {
                ItemType.Buff => new InteractionResult
                {
                    ResultType = InteractionResultType.BuffCollected,
                    PowerDelta = item.Value
                },

                ItemType.DeBuff => new InteractionResult
                {
                    ResultType = InteractionResultType.DeBuffCollected,
                    PowerDelta = -item.Value,                       
                    IsLethal = playerPower - item.Value <= 0         
                },

                ItemType.Multiplier => new InteractionResult
                {
                    ResultType = InteractionResultType.MultiplierCollected,
                    PowerMultiplier = item.Value                    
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
    }
}
