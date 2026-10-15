using System;
using System.Collections.Generic;
using System.Linq;

namespace HeroTower.Editor.PowerBalancer
{
    public enum BalanceRelicTier { NoData, Low, Medium, High }

    public sealed class BalanceRelicImpact
    {
        public string RelicId;
        public int Samples;
        public double MedianGain;
        public double MeanGain;
        public int ReplayBroken;
        public int WinsOnlyWithRelic;
        public int NewRoutes;
        public BalanceRelicTier Tier;
    }

    public sealed class BalanceCombo
    {
        public string Relics;
        public int Wins;
        public double MeanFinalPower;
    }

    // Phân loại hiệu quả relic trên map cụ thể (spec §6.4): so cặp cùng chuỗi node, có / không nhận relic.
    public static class BalanceRelicAnalyzer
    {
        private const int MinSamples = 5;

        public static List<BalanceRelicImpact> Analyze(BalanceLevel level, BalanceScenarioReport relicReport, BalanceScenarioReport baseline,
            BalanceConfigSO config, Func<float, bool> cancel)
        {
            var scenario = relicReport.Scenario;
            if (scenario == null) return new List<BalanceRelicImpact>();

            var results = BalanceScenarioRunner.RunAll(level, scenario, config, cancel);
            var gains = new Dictionary<string, List<double>>();
            var onlyWith = new Dictionary<string, int>();
            var broken = new Dictionary<string, int>();

            for (int i = 0; i < results.Count; i++)
            {
                if (i % 25 == 0 && cancel != null && cancel((float)i / results.Count))
                    throw new OperationCanceledException("Đã huỷ phân tích relic — dữ liệu level không đổi.");

                var withRelic = results[i];
                for (int popup = 0; popup < withRelic.Relics.Count; popup++)
                {
                    // Lượt đối chứng: cùng chuỗi node, cùng lá ở mọi popup khác, riêng popup này không nhận relic.
                    string relicId = withRelic.Relics[popup];
                    var options = scenario.Options;
                    options.Replay = withRelic.Trace.Select(t => t.NodeKey).ToList();
                    options.ForcedPicks = withRelic.Relics;
                    options.DeclinePopupIndex = popup;
                    var without = BalanceRunSimulator.Run(level, options, config, new Random(scenario.Seed));

                    if (!gains.ContainsKey(relicId))
                        gains[relicId] = new List<double>();

                    // Không đi tiếp được khi thiếu relic → relic là điều kiện của đường đó, không tính thành % tăng.
                    if (without.Reason == BalanceRunSimulator.ReasonReplay)
                    {
                        Increment(broken, relicId);
                        if (withRelic.Won)
                            Increment(onlyWith, relicId);
                        continue;
                    }

                    gains[relicId].Add((double)(withRelic.FinalPower - without.FinalPower) / Math.Max(1, without.FinalPower));
                    if (withRelic.Won && !without.Won)
                        Increment(onlyWith, relicId);
                }
            }

            var contributed = BalanceDifficultyEvaluator.RelicContributedRoutes(baseline, new[] { relicReport });
            var impacts = new List<BalanceRelicImpact>();

            foreach (var pair in gains)
            {
                var sorted = pair.Value.OrderBy(v => v).ToList();
                var impact = new BalanceRelicImpact
                {
                    RelicId = pair.Key,
                    Samples = sorted.Count,
                    MedianGain = sorted.Count == 0 ? 0 : sorted[(sorted.Count - 1) / 2],
                    MeanGain = sorted.Count == 0 ? 0 : sorted.Average(),
                    ReplayBroken = broken.TryGetValue(pair.Key, out int lost) ? lost : 0,
                    WinsOnlyWithRelic = onlyWith.TryGetValue(pair.Key, out int wins) ? wins : 0,
                    NewRoutes = relicReport.MainRoutes
                        .Where(r => contributed.Contains(r.Key) && r.Example.Signature.DecisiveRelics.Contains(pair.Key))
                        .Select(r => r.Key).Distinct().Count()
                };

                impact.Tier = impact.Samples < MinSamples ? BalanceRelicTier.NoData
                    : impact.MedianGain < config.relicLowGain ? BalanceRelicTier.Low
                    : impact.MedianGain > config.relicHighGain ? BalanceRelicTier.High
                    : BalanceRelicTier.Medium;
                impacts.Add(impact);
            }

            impacts.Sort((a, b) => b.MedianGain.CompareTo(a.MedianGain));
            return impacts;
        }

        private static void Increment(Dictionary<string, int> counts, string key)
        {
            counts.TryGetValue(key, out int count);
            counts[key] = count + 1;
        }

        public static List<BalanceCombo> TopCombos(BalanceScenarioReport relicReport, int count)
        {
            return relicReport.MainRoutes.Concat(relicReport.MinorRoutes)
                .GroupBy(r => string.Join(" + ", r.Example.Signature.Relics.OrderBy(id => id, StringComparer.Ordinal)))
                .Select(g => new BalanceCombo
                {
                    Relics = string.IsNullOrEmpty(g.Key) ? "(không relic)" : g.Key,
                    Wins = g.Sum(r => r.Wins),
                    MeanFinalPower = g.Sum(r => r.MeanFinalPower * r.Wins) / Math.Max(1, g.Sum(r => r.Wins))
                })
                .OrderByDescending(c => c.MeanFinalPower)
                .Take(count)
                .ToList();
        }
    }
}
