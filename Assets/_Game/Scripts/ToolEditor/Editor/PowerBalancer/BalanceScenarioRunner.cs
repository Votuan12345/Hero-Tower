using System;
using System.Collections.Generic;
using System.Linq;

namespace HeroTower.Editor.PowerBalancer
{
    public sealed class BalanceScenario
    {
        public string Label;
        public int Runs;
        public int Seed;
        public BalanceRunOptions Options;
    }

    public sealed class BalanceRoute
    {
        public string Key;
        public string KeyWithoutRelics;
        public int Wins;
        public double Share;
        public double MeanFinalPower;
        public BalanceRunResult Example;
    }

    public sealed class BalanceRvStats
    {
        public int Visits;
        public int Claims;
        public double MeanBefore;
        public double MeanAfter;
        public double MaxEnemyRatio;
        public double MaxTrivialFraction;
    }

    public sealed class BalanceScenarioReport
    {
        public string Label;
        public BalanceScenario Scenario;
        public BalanceRunOptions Options;
        public int Attempts;
        public int Wins;
        public int P10;
        public int P50;
        public int P90;
        public List<double> PhaseEndPowerMean = new();
        public List<int> PhaseCompletions = new();
        public List<BalanceRoute> MainRoutes = new();
        public List<BalanceRoute> MinorRoutes = new();
        public Dictionary<string, int> MedianFirstSeenPower = new();
        public Dictionary<string, int> MedianArrivalPower = new();
        public Dictionary<string, BalanceRvStats> Rv = new();
        public Dictionary<string, (int samples, int wins)> Forks = new();
        public Dictionary<string, int> LoseReasons = new();
        public List<BalanceRunResult> Examples = new();
        public List<string> Limits = new();

        public double WinRate => Attempts == 0 ? 0 : (double)Wins / Attempts;
    }

    public static class BalanceScenarioRunner
    {
        public const string SinglePhaseRelicLimit = "Relic chỉ bật ở level ≥2 phase — kịch bản này chạy không relic.";
        private const int MaxExamples = 24;

        public static BalanceScenarioReport Run(BalanceLevel level, BalanceScenario scenario, BalanceConfigSO config, Func<float, bool> cancel)
        {
            var normalized = Normalize(level, scenario, out var limit);
            var results = RunAll(level, scenario, config, cancel);
            if (normalized.Options.RelicCap > 0)
                MarkDecisiveRelics(level, normalized, results, config, cancel);

            return Summarize(normalized, results, config, limit);
        }

        // Spec B18: với mỗi lượt thắng, chạy lại cùng chuỗi node + cùng các lá khác, bỏ riêng từng lá.
        // Bỏ lá nào mà lượt đó thua (hoặc không đi tiếp được) thì lá đó là relic quyết định thắng.
        public static void MarkDecisiveRelics(BalanceLevel level, BalanceScenario scenario, List<BalanceRunResult> results,
            BalanceConfigSO config, Func<float, bool> cancel)
        {
            for (int i = 0; i < results.Count; i++)
            {
                if (i % 25 == 0 && cancel != null && cancel((float)i / results.Count))
                    throw new OperationCanceledException("Đã huỷ phân tích — dữ liệu level không đổi.");

                var result = results[i];
                if (!result.Won || result.Relics.Count == 0) continue;

                var decisive = new List<string>();
                for (int popup = 0; popup < result.Relics.Count; popup++)
                {
                    var options = scenario.Options;
                    options.Replay = result.Trace.Select(t => t.NodeKey).ToList();
                    options.ForcedPicks = result.Relics;
                    options.DeclinePopupIndex = popup;

                    if (!BalanceRunSimulator.Run(level, options, config, new Random(scenario.Seed)).Won)
                        decisive.Add(result.Relics[popup]);
                }

                result.Signature.SetDecisive(decisive);
            }
        }

        public static List<BalanceRunResult> RunAll(BalanceLevel level, BalanceScenario scenario, BalanceConfigSO config, Func<float, bool> cancel)
        {
            var normalized = Normalize(level, scenario, out _);
            var rng = new Random(normalized.Seed);
            var results = new List<BalanceRunResult>(normalized.Runs);

            for (int i = 0; i < normalized.Runs; i++)
            {
                if (i % 25 == 0 && cancel != null && cancel((float)i / normalized.Runs))
                    throw new OperationCanceledException("Đã huỷ phân tích — dữ liệu level không đổi.");

                results.Add(BalanceRunSimulator.Run(level, normalized.Options, config, rng));
            }

            return results;
        }

        public static BalanceScenarioReport Summarize(BalanceScenario scenario, List<BalanceRunResult> results, BalanceConfigSO config) =>
            Summarize(scenario, results, config, null);

        private static BalanceScenarioReport Summarize(BalanceScenario scenario, List<BalanceRunResult> results, BalanceConfigSO config, string limit)
        {
            var report = new BalanceScenarioReport { Label = scenario.Label, Scenario = scenario, Options = scenario.Options, Attempts = results.Count };
            if (limit != null)
                report.Limits.Add(limit);
            if (results.Count == 0) return report;

            // Power cuối chỉ tính lượt thắng (lượt thua dừng giữa chừng / Power 0 làm lệch P10). Không thắng → 0.
            var powers = results.Where(r => r.Won).Select(r => r.FinalPower).OrderBy(p => p).ToList();
            if (powers.Count > 0)
            {
                report.P10 = powers[(powers.Count - 1) / 10];
                report.P50 = powers[(powers.Count - 1) / 2];
                report.P90 = powers[(powers.Count - 1) * 9 / 10];
            }

            int phaseCount = results.Max(r => r.PhaseEndPower.Count);
            for (int p = 0; p < phaseCount; p++)
            {
                var ended = results.Where(r => r.PhaseEndPower.Count > p).Select(r => r.PhaseEndPower[p]).ToList();
                report.PhaseCompletions.Add(ended.Count);
                report.PhaseEndPowerMean.Add(ended.Count == 0 ? 0 : ended.Average());
            }

            var wins = results.Where(r => r.Won).ToList();
            report.Wins = wins.Count;
            BuildRoutes(report, wins, config);
            BuildFirstSeen(report, results);
            BuildRv(report, results);

            var exampleKeys = new HashSet<string>();
            foreach (var result in results)
            {
                foreach (var fork in result.ForkChoices)
                {
                    report.Forks.TryGetValue(fork, out var stats);
                    report.Forks[fork] = (stats.samples + 1, stats.wins + (result.Won ? 1 : 0));
                }

                if (!result.Won)
                {
                    report.LoseReasons.TryGetValue(result.Reason ?? "", out int count);
                    report.LoseReasons[result.Reason ?? ""] = count + 1;
                }

                if (report.Examples.Count < MaxExamples && exampleKeys.Add(result.Won + result.Signature.Key(true, 0f)))
                    report.Examples.Add(result);
            }

            return report;
        }

        // Spec B7 + B14: gom lượt thắng theo chữ ký; tổ hợp < minRouteShare là hướng phụ.
        private static void BuildRoutes(BalanceScenarioReport report, List<BalanceRunResult> wins, BalanceConfigSO config)
        {
            foreach (var group in wins.GroupBy(r => r.Signature.Key(true, config.routeMergeThreshold)))
            {
                var first = group.First();
                var route = new BalanceRoute
                {
                    Key = group.Key,
                    KeyWithoutRelics = first.Signature.Key(false, config.routeMergeThreshold),
                    Wins = group.Count(),
                    Share = (double)group.Count() / wins.Count,
                    MeanFinalPower = group.Average(r => r.FinalPower),
                    Example = first
                };

                (route.Share >= config.minRouteShare ? report.MainRoutes : report.MinorRoutes).Add(route);
            }

            report.MainRoutes.Sort((a, b) => b.Wins.CompareTo(a.Wins));
            report.MinorRoutes.Sort((a, b) => b.Wins.CompareTo(a.Wins));
        }

        private static void BuildFirstSeen(BalanceScenarioReport report, List<BalanceRunResult> results)
        {
            Median(results.Select(r => r.ArrivalPower), report.MedianArrivalPower);
            Median(results.Select(r => r.FirstSeenPower), report.MedianFirstSeenPower);
        }

        private static void Median(IEnumerable<Dictionary<string, int>> source, Dictionary<string, int> target)
        {
            var samples = new Dictionary<string, List<int>>();
            foreach (var values in source)
            {
                foreach (var pair in values)
                {
                    if (!samples.TryGetValue(pair.Key, out var list))
                        samples[pair.Key] = list = new List<int>();
                    list.Add(pair.Value);
                }
            }

            foreach (var pair in samples)
            {
                pair.Value.Sort();
                target[pair.Key] = pair.Value[(pair.Value.Count - 1) / 2];
            }
        }

        private static void BuildRv(BalanceScenarioReport report, List<BalanceRunResult> results)
        {
            foreach (var result in results)
            {
                foreach (var pair in result.RvVisits)
                {
                    if (!report.Rv.TryGetValue(pair.Key, out var stats))
                        report.Rv[pair.Key] = stats = new BalanceRvStats();

                    var visit = pair.Value;
                    stats.MeanBefore += (visit.Before - stats.MeanBefore) / (stats.Visits + 1);
                    stats.MeanAfter += (visit.After - stats.MeanAfter) / (stats.Visits + 1);
                    stats.Visits++;
                    if (!visit.Claimed) continue;

                    stats.Claims++;
                    stats.MaxEnemyRatio = Math.Max(stats.MaxEnemyRatio, visit.EnemyRatio);
                    stats.MaxTrivialFraction = Math.Max(stats.MaxTrivialFraction, visit.TrivialFraction);
                }
            }
        }

        private static BalanceScenario Normalize(BalanceLevel level, BalanceScenario scenario, out string limit)
        {
            limit = null;
            if (level.IsMultiPhase || scenario.Options.RelicCap <= 0) return scenario;

            limit = SinglePhaseRelicLimit;
            var copy = new BalanceScenario { Label = scenario.Label, Runs = scenario.Runs, Seed = scenario.Seed, Options = scenario.Options };
            copy.Options.RelicCap = 0;
            return copy;
        }

        public static BalanceScenario Baseline(BalanceSettings s) => new()
        {
            Label = "Baseline (không relic, không RV)",
            Runs = s.runs,
            Seed = s.seed,
            Options = new BalanceRunOptions { Policy = BalancePolicy.Sensible, TraverseCleared = s.traverseCleared, Bomb = s.bomb }
        };

        public static List<BalanceScenario> RelicScenarios(BalanceLevel level, BalanceSettings s, BalanceConfigSO c)
        {
            var list = new List<BalanceScenario>();
            if (!level.IsMultiPhase || !s.includeRelics) return list;

            foreach (int cap in c.relicScenarioCaps)
            {
                var scenario = Baseline(s);
                scenario.Label = $"Relic tối đa {cap}";
                scenario.Options.RelicCap = cap;
                scenario.Options.RelicPick = s.relicPick;
                list.Add(scenario);
            }

            return list;
        }

        public static List<BalanceScenario> CompareCaps(BalanceLevel level, BalanceSettings s)
        {
            var list = new List<BalanceScenario>();
            foreach (int cap in new[] { 0, 2, 3, 4, 5 })
            {
                var scenario = FromSettings(s, $"Relic tối đa {cap}");
                scenario.Options.RelicCap = cap;
                list.Add(scenario);
            }

            return list;
        }

        public static List<BalanceScenario> CompareRv(BalanceLevel level, BalanceSettings s)
        {
            var list = new List<BalanceScenario>();
            var none = FromSettings(s, "Không nhận RV");
            none.Options.Policy = BalancePolicy.Sensible;
            none.Options.ClaimAllRv = false;
            list.Add(none);

            foreach (var node in level.AllNodes.Where(n => n.Entities.Exists(e => e.IsRv)))
            {
                var only = FromSettings(s, "Chỉ RV " + node.Key);
                only.Options.Policy = BalancePolicy.Sensible;
                only.Options.OnlyRvKey = node.Key;
                list.Add(only);
            }

            var all = FromSettings(s, "Nhận tất cả RV");
            all.Options.Policy = BalancePolicy.Sensible;
            all.Options.ClaimAllRv = true;
            list.Add(all);
            return list;
        }

        public static List<BalanceScenario> CompareBomber(BalanceSettings s)
        {
            var hit = FromSettings(s, "Bomber: trúng nổ");
            hit.Options.Bomb = BalanceBombScenario.TakeHitAfterCombat;
            var evade = FromSettings(s, "Bomber: né");
            evade.Options.Bomb = BalanceBombScenario.Evade;
            return new List<BalanceScenario> { hit, evade };
        }

        public static BalanceScenario FromSettings(BalanceSettings s, string label) => new()
        {
            Label = label,
            Runs = s.runs,
            Seed = s.seed,
            Options = new BalanceRunOptions
            {
                Policy = s.policy,
                TraverseCleared = s.traverseCleared,
                RelicCap = s.includeRelics ? s.relicCap : 0,
                RelicPick = s.relicPick,
                ClaimAllRv = s.claimRv,
                Bomb = s.bomb
            }
        };
    }
}
