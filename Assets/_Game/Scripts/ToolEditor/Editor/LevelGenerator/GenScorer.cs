using System.Collections.Generic;
using System.Linq;
using HeroTower.Editor.PowerBalancer;
using UnityEngine;

namespace HeroTower.Editor.LevelGenerator
{
    public sealed class GenScore
    {
        public float WinSensible, WinGreedy, WinRandom;
        public float? Margin;
        public int Score;
        // Key = BalanceNode.Key ("0:Node_5"); chỉ lấy từ lượt Sensible.
        public Dictionary<string, int> ArrivalMin = new();
        public Dictionary<string, int> ArrivalMedian = new();
    }

    // Điểm khó 0–100: cùng cách đo với ZZ_Difficulty.cs + difficulty_rows.py (dashboard 2026-10-28).
    public static class GenScorer
    {
        public static GenScore Evaluate(BalanceLevel level, BalanceConfigSO config, int runs)
        {
            var score = new GenScore();
            var arrivals = new Dictionary<string, List<int>>();
            var ceilingArrivals = new List<int>();
            var phase = level.Phases[0];
            var ceiling = BalanceProgression.Ceiling(phase);
            string ceilingKey = string.IsNullOrEmpty(ceiling.NodeId) ? null : phase.Index + ":" + ceiling.NodeId;

            foreach (var policy in new[] { BalancePolicy.Sensible, BalancePolicy.Greedy, BalancePolicy.Random })
            {
                var rng = new System.Random(31);
                var options = new BalanceRunOptions { Policy = policy, TraverseCleared = true, Bomb = BalanceBombScenario.TakeHitAfterCombat };
                int wins = 0;
                for (int r = 0; r < runs; r++)
                {
                    var result = BalanceRunSimulator.Run(level, options, config, rng);
                    if (result.Won) wins++;
                    // Power tới chỉ lấy từ người chơi khôn (baseline): lấy cả lượt Random thì mọi số bị ép dưới lượt đi sai → số phẳng.
                    if (policy != BalancePolicy.Sensible) continue;

                    foreach (var pair in result.ArrivalPower)
                    {
                        if (!arrivals.TryGetValue(pair.Key, out var list)) arrivals[pair.Key] = list = new List<int>();
                        list.Add(pair.Value);
                    }

                    if (policy == BalancePolicy.Sensible && ceilingKey != null && result.ArrivalPower.TryGetValue(ceilingKey, out int atCeiling))
                        ceilingArrivals.Add(atCeiling);
                }

                float rate = runs > 0 ? wins / (float)runs : 0f;
                if (policy == BalancePolicy.Sensible) score.WinSensible = rate;
                else if (policy == BalancePolicy.Greedy) score.WinGreedy = rate;
                else score.WinRandom = rate;
            }

            foreach (var pair in arrivals)
            {
                pair.Value.Sort();
                score.ArrivalMin[pair.Key] = pair.Value[0];
                score.ArrivalMedian[pair.Key] = pair.Value[pair.Value.Count / 2];
            }

            if (ceilingArrivals.Count > 0 && ceiling.Value > 0)
                score.Margin = ceilingArrivals.Min() / (float)ceiling.Value;

            score.Score = Formula(score.WinSensible, score.WinGreedy, score.WinRandom, score.Margin);
            return score;
        }

        public static int Formula(float ws, float wg, float wr, float? margin)
        {
            bool blocked = ws == 0;
            float tight = blocked ? 1f : margin == null ? 0f : Mathf.Clamp01((1.3f - margin.Value) / 0.3f);
            return Mathf.RoundToInt(100 * (0.35f * (1 - ws) + 0.30f * (1 - wr) + 0.25f * tight + 0.10f * (1 - wg)));
        }
    }
}
