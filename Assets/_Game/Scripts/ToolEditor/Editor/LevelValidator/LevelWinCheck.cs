using System;
using System.Collections.Generic;
using System.Linq;
using HeroTower.Editor.PowerBalancer;

namespace HeroTower.Editor.LevelValidation
{
    public enum WinVerdict
    {
        Winnable,
        OnlyWithRelic,
        NoWinFound
    }

    public sealed class WinCheckResult
    {
        public WinVerdict Verdict;
        public int Attempts;
        public int Wins;
        public double SensibleWinRate;
        public string WinningPolicy;
        public string MainLoseReason;
        public string FurthestLoss;
    }

    // Tìm một lượt thắng bằng bộ mô phỏng PowerBalancer: không RV, không Booster, không Revive.
    // Không relic trước; chỉ khi không thắng được mới thử có relic (level ≥2 phase).
    public static class LevelWinCheck
    {
        private static readonly (BalancePolicy policy, float share)[] Policies =
        {
            (BalancePolicy.Sensible, 1f),
            (BalancePolicy.Greedy, 0.25f),
            (BalancePolicy.LowestRisk, 0.25f),
            (BalancePolicy.NearestGoal, 0.25f),
            (BalancePolicy.Random, 1f)
        };

        public static WinCheckResult Run(BalanceLevel level, BalanceConfigSO config, int runs, int seed)
        {
            var result = new WinCheckResult { Verdict = WinVerdict.NoWinFound };
            var losses = new List<BalanceRunResult>();

            foreach (var bomb in new[] { BalanceBombScenario.TakeHitAfterCombat, BalanceBombScenario.Evade })
            {
                foreach (var (policy, share) in Policies)
                {
                    var options = new BalanceRunOptions { Policy = policy, TraverseCleared = true, Bomb = bomb, RelicCap = 0 };
                    int count = Math.Max(1, (int)(runs * share));
                    int wins = Sample(level, options, config, count, seed, losses);

                    result.Attempts += count;
                    result.Wins += wins;
                    if (policy == BalancePolicy.Sensible && bomb == BalanceBombScenario.TakeHitAfterCombat)
                        result.SensibleWinRate = (double)wins / count;

                    if (wins > 0 && result.WinningPolicy == null)
                        result.WinningPolicy = policy.ToString();
                }

                if (result.Wins > 0)
                {
                    result.Verdict = WinVerdict.Winnable;
                    return result;
                }
            }

            if (level.IsMultiPhase && level.Pool.Count > 0)
            {
                int cap = config.relicScenarioCaps is { Length: > 0 } ? config.relicScenarioCaps.Max() : 4;
                foreach (var pick in new[] { BalanceRelicPick.BestImmediate, BalanceRelicPick.Random })
                {
                    var options = new BalanceRunOptions { Policy = BalancePolicy.Sensible, TraverseCleared = true, RelicCap = cap, RelicPick = pick };
                    result.Attempts += runs;
                    if (Sample(level, options, config, runs, seed, null) > 0)
                    {
                        result.Verdict = WinVerdict.OnlyWithRelic;
                        result.WinningPolicy = $"Sensible + relic ({pick})";
                        break;
                    }
                }
            }

            Describe(losses, result);
            return result;
        }

        private static int Sample(BalanceLevel level, BalanceRunOptions options, BalanceConfigSO config, int count, int seed, List<BalanceRunResult> losses)
        {
            var rng = new Random(seed);
            int wins = 0;
            for (int i = 0; i < count; i++)
            {
                var run = BalanceRunSimulator.Run(level, options, config, rng);
                if (run.Won) wins++;
                else losses?.Add(run);
            }

            return wins;
        }

        private static void Describe(List<BalanceRunResult> losses, WinCheckResult result)
        {
            if (losses.Count == 0) return;

            result.MainLoseReason = losses.GroupBy(l => l.Reason ?? "?").OrderByDescending(g => g.Count()).First().Key;

            // Lượt đi xa nhất: nhiều phase nhất, rồi nhiều bước nhất — cho biết kẹt ở đâu.
            var furthest = losses.OrderByDescending(l => l.Trace.Count > 0 ? l.Trace[l.Trace.Count - 1].Phase : -1)
                .ThenByDescending(l => l.Trace.Count).First();
            if (furthest.Trace.Count == 0)
            {
                result.FurthestLoss = "Lượt đi xa nhất không đi được bước nào.";
                return;
            }

            var last = furthest.Trace[furthest.Trace.Count - 1];
            result.FurthestLoss = $"Lượt đi xa nhất thua vì \"{furthest.Reason}\" ở phase {last.Phase + 1}/{last.NodeKey.Substring(last.NodeKey.IndexOf(':') + 1)} (Power {last.Before} → {last.After}).";
        }
    }
}
