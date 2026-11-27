using System.Linq;
using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Relic;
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
        PhaseExitReached,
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
        // Phần thưởng pet đã gộp trong PowerDelta; lúc đánh thật được cộng sau, khi pet nuốt xong.
        public int PetBonus;
        
        public static InteractionResult Empty => new()
        {
            ResultType = InteractionResultType.Empty,
            PowerMultiplier = 0f,
            CoinDelta       = 0
        };
    }

    public static class InteractionResolver
    {
        public static InteractionResult Resolve(MapNode node, int playerPower, IRelicModifierView relics = null, int petBonusPerKill = 0)
        {
            if (node == null || !node.IsInteractable)
                return InteractionResult.Empty;
            
            int coinDelta = CollectCoinsOnNode(node);

            // Cửa thoát phase đã mở không block node → kiểm trước nhánh !IsBlocked.
            if (node.Entities.OfType<DoorEntity>().Any(d => d.IsPhaseExit && d.IsOpened))
                return new InteractionResult { ResultType = InteractionResultType.PhaseExitReached, CoinDelta = coinDelta };

            if (!node.IsBlocked)
            {
                var empty = InteractionResult.Empty;
                empty.CoinDelta = coinDelta;
                return empty;
            }

            InteractionResult result;

            if (HasCombatTarget(node))
                result = ResolveCombat(node, playerPower, relics, petBonusPerKill);
            else if (node.Entities.OfType<TeleportGateEntity>().Any())         
                result = new InteractionResult { ResultType = InteractionResultType.TeleportGateReached };
            else if (node.Entities.OfType<LeverEntity>().FirstOrDefault(l => l != null && l.IsActive && !l.IsActivated) is { } lever)
                result = new InteractionResult { ResultType = InteractionResultType.LeverActivated };
            else if (node.Entities.OfType<ItemEntity>().FirstOrDefault() is { } item)
                result = ResolveItem(item, playerPower, relics);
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

        private static InteractionResult ResolveCombat(MapNode node, int playerPower, IRelicModifierView relics, int petBonusPerKill)
        {
            var enemyPower = node.TotalPower;
            if (playerPower > enemyPower)
            {
                int reward = enemyPower;
                if (relics != null)
                {
                    var enemies = node.Entities.OfType<EnemyEntity>();
                    if (enemies.Count() > 1)
                        GameLogger.LogWarning($"[InteractionResolver] Node '{node.NodeId}' có nhiều enemy — Relic chỉ hỗ trợ 1 enemy/node.");

                    reward = relics.PreviewKillReward(enemies.FirstOrDefault(), enemyPower, KillSource.Combat);
                }

                int petBonus = petBonusPerKill > 0 ? petBonusPerKill * node.Entities.OfType<EnemyEntity>().Count() : 0;
                reward += petBonus;

                return new InteractionResult
                {
                    ResultType = InteractionResultType.CombatWin,
                    PowerDelta = reward,
                    PetBonus = petBonus,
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

        public static InteractionResult ResolveItem(ItemEntity item, int playerPower, IRelicModifierView relics = null)
        {
            var value = GetItemPowerValue(item);
            if (relics != null && item.ItemType != ItemType.Key)
                value = relics.PreviewItemValue(item, value);

            // Bẫy bom: modifier Item trước, rồi Boom Master đảo dấu như bom Bomber.
            if (relics != null && IsBombTrap(item) && !value.IsMultiplier)
                value = PowerValue.Additive(relics.PreviewBombDelta(value.Delta));

            return item.ItemType switch
            {
                ItemType.Buff => new InteractionResult
                {
                    ResultType = InteractionResultType.BuffCollected,
                    PowerDelta = value.Delta
                },

                // IsLethal tính sau modifier để projected khớp Power thực nhận.
                ItemType.DeBuff => new InteractionResult
                {
                    ResultType = InteractionResultType.DeBuffCollected,
                    PowerDelta = value.Delta,
                    IsLethal = playerPower + value.Delta <= 0,
                    RevivePower = relics != null ? -value.Delta + 1 : item.Value + 1
                },

                ItemType.Multiplier => new InteractionResult
                {
                    ResultType = InteractionResultType.MultiplierCollected,
                    PowerMultiplier = value.Factor
                },

                ItemType.Key => new InteractionResult
                {
                    ResultType = InteractionResultType.KeyCollected,
                    KeyCollected = true
                },

                _ => InteractionResult.Empty
            };
        }

        private static bool IsBombTrap(ItemEntity item) =>
            item is TrapEntity { IsBomb: true } && item.ItemType == ItemType.DeBuff;

        private static PowerValue GetItemPowerValue(ItemEntity item)
        {
            int magnitude = Mathf.Abs(item.Value);
            return item.ItemType switch
            {
                ItemType.Buff => PowerValue.Additive(magnitude),
                ItemType.DeBuff => PowerValue.Additive(-magnitude),
                ItemType.Multiplier => PowerValue.Multiplier(magnitude),
                _ => PowerValue.Additive(0)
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
