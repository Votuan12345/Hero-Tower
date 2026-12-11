using System;
using System.Collections.Generic;
using HeroTower.Shared;

namespace HeroTower.Editor.PowerBalancer
{
    // Cách "người chơi" mô phỏng chọn node kế tiếp (spec §5.3). Đếm hướng giải chỉ dùng Sensible.
    public static class BalancePlayerPolicy
    {
        public static BalanceNode Choose(List<BalanceNode> choices, BalancePhaseState state, int power, bool hasSword,
            BalancePolicy policy, BalanceConfigSO config, Random rng, bool hasBow = false)
        {
            if (choices.Count == 0) return null;

            return policy switch
            {
                BalancePolicy.Random => choices[rng.Next(choices.Count)],
                BalancePolicy.Greedy => PickBest(choices, n => IsSafe(n, power, hasSword, hasBow) ? Gain(n, power, hasBow) : double.MinValue, rng),
                BalancePolicy.LowestRisk => PickBest(choices, n => -Risk(n, power, hasSword, hasBow), rng),
                BalancePolicy.NearestGoal => PickBest(choices, n => -GoalDistance(n, state), rng),
                _ => ChooseSensible(choices, state, power, hasSword, config, rng, hasBow)
            };
        }

        // Không tự sát: thắng được combat, item không làm Power ≤ 0, phục kích không chết.
        public static bool IsSafe(BalanceNode node, int power, bool hasSword, bool hasBow = false)
        {
            long projected = power;

            if (node.HasCombat)
            {
                int total = node.TotalEnemyPower;
                if (projected <= total) return false;
                projected += total;
            }

            foreach (var entity in node.Entities)
            {
                if (entity.Kind == BalanceEntityKind.Ambush && !hasSword)
                    projected -= entity.AmbushPower;
                else if (entity.Kind == BalanceEntityKind.Item && !entity.IsRv && entity.ItemType == ItemType.DeBuff && !(hasBow && entity.IsTrap))
                    projected -= Math.Abs(entity.Value);
                else if (entity.Kind == BalanceEntityKind.Item && !entity.IsRv && entity.ItemType == ItemType.Buff)
                    projected += Math.Abs(entity.Value);

                if (projected <= 0) return false;
            }

            return true;
        }

        private static BalanceNode ChooseSensible(List<BalanceNode> choices, BalancePhaseState state, int power, bool hasSword,
            BalanceConfigSO config, Random rng, bool hasBow)
        {
            var safe = choices.FindAll(n => IsSafe(n, power, hasSword, hasBow));
            if (safe.Count == 0) return null;

            var exits = safe.FindAll(n => IsExit(n, state));
            var others = safe.FindAll(n => !IsExit(n, state));

            if (exits.Count > 0 && (others.Count == 0 || rng.NextDouble() < config.exitChance))
                return exits[rng.Next(exits.Count)];

            // Node tăng Power được ưu tiên nhẹ (trọng số 2).
            int totalWeight = 0;
            foreach (var node in others)
                totalWeight += Gain(node, power, hasBow) > 0 ? 2 : 1;

            int roll = rng.Next(totalWeight);
            foreach (var node in others)
            {
                roll -= Gain(node, power, hasBow) > 0 ? 2 : 1;
                if (roll < 0) return node;
            }

            return others[others.Count - 1];
        }

        private static bool IsExit(BalanceNode node, BalancePhaseState state) =>
            node.Has(BalanceEntityKind.PhaseDoor) || node.IsGoal(state.Phase.LevelType);

        private static double Gain(BalanceNode node, int power, bool hasBow = false)
        {
            double gain = node.HasCombat ? node.TotalEnemyPower : 0;
            foreach (var entity in node.Entities)
            {
                if (entity.Kind == BalanceEntityKind.RewardRoom)
                    gain += 1;
                if (entity.Kind != BalanceEntityKind.Item || entity.IsRv) continue;

                gain += entity.ItemType switch
                {
                    ItemType.Buff => Math.Abs(entity.Value),
                    ItemType.DeBuff => hasBow && entity.IsTrap ? 0 : -Math.Abs(entity.Value),
                    ItemType.Multiplier => (double)power * (Math.Abs(entity.Value) - 1),
                    _ => 0
                };
            }

            return gain;
        }

        private static double Risk(BalanceNode node, int power, bool hasSword, bool hasBow)
        {
            if (!IsSafe(node, power, hasSword, hasBow)) return double.MaxValue;

            double risk = node.HasCombat ? node.TotalEnemyPower : 0;
            foreach (var entity in node.Entities)
            {
                if (entity.Kind == BalanceEntityKind.Ambush && !hasSword)
                    risk += entity.AmbushPower;
                else if (entity.Kind == BalanceEntityKind.Item && entity.ItemType == ItemType.DeBuff && !(hasBow && entity.IsTrap))
                    risk += Math.Abs(entity.Value);
            }

            return risk;
        }

        private static double GoalDistance(BalanceNode node, BalancePhaseState state)
        {
            int best = int.MaxValue;
            foreach (var target in state.Phase.Nodes.Values)
            {
                bool isTarget = state.GoalDone ? target.Has(BalanceEntityKind.PhaseDoor) : target.IsGoal(state.Phase.LevelType);
                if (isTarget)
                    best = Math.Min(best, state.HopDistance(node.Id, target.Id));
            }

            return best;
        }

        private static BalanceNode PickBest(List<BalanceNode> choices, Func<BalanceNode, double> score, Random rng)
        {
            double best = double.MinValue;
            var ties = new List<BalanceNode>();
            foreach (var node in choices)
            {
                double value = score(node);
                if (value > best)
                {
                    best = value;
                    ties.Clear();
                    ties.Add(node);
                }
                else if (value == best)
                {
                    ties.Add(node);
                }
            }

            return ties[rng.Next(ties.Count)];
        }
    }
}
