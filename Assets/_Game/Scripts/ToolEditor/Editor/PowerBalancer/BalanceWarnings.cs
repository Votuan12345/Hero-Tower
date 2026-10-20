using System.Collections.Generic;
using System.Linq;
using HeroTower.Relic;

namespace HeroTower.Editor.PowerBalancer
{
    public sealed class BalanceAnalysis
    {
        public BalanceScenarioReport Baseline;
        public List<BalanceScenarioReport> RelicReports = new();
        public List<BalanceScenarioReport> CapReports = new();
        public List<BalanceScenarioReport> BombReports = new();
        public List<BalanceScenarioReport> RvReports = new();
        public List<BalanceRelicImpact> RelicImpacts = new();
        public BalanceScore Score;
        // Báo cáo theo node (spec 2026-10-20 §8); null = Build tự tính.
        public Dictionary<string, BalanceNodeInsight> Insights;
    }

    public enum BalanceWarningType
    {
        ImpossibleNode,
        RequiresRelic,
        MandatoryRelic,
        DominantRoute,
        DeadRoute,
        RelicTooStrong,
        RelicUseless,
        BossTooEasy,
        BossTooHard,
        RvOverLimit,
        BelowAnchor,
        PaceDrop,
        PaceSpike,
        PartlyUnbeatable,
        AboveCeiling,
        NeedsRelic,
        Unbeatable,
        ScenarioBlocks,
        Unverified
    }

    public sealed class BalanceWarning
    {
        public BalanceWarningType Type;
        public string Message;
        public string NodeKey;
    }

    // Cảnh báo spec §7. Cảnh báo dựa trên mẫu mô phỏng ghi rõ là mẫu.
    public static class BalanceWarnings
    {
        public static List<BalanceWarning> Build(BalanceLevel level, BalanceAnalysis analysis, BalanceSettings settings, BalanceConfigSO config)
        {
            var warnings = new List<BalanceWarning>();
            ImpossibleNodes(level, warnings);
            RelicDependence(analysis, warnings);
            Routes(analysis.Baseline, config, warnings);
            RelicStrength(analysis, config, warnings);
            UselessRelics(level, warnings);
            Bosses(level, analysis.Baseline, settings, config, warnings);

            // Nhịp sức mạnh theo node (spec 2026-10-20). Unverified đã nằm trong bảng Node — không lặp ở đây.
            var insights = analysis.Insights ?? BalanceNodeInsights.Build(level, analysis, settings, config);
            warnings.AddRange(insights.Values.SelectMany(i => i.Warnings).Where(w => w.Type != BalanceWarningType.Unverified));

            if (analysis.RvReports.Count > 0)
            {
                foreach (var failure in BalanceSuggester.RvViolations(level, analysis.RvReports, config))
                    Add(warnings, BalanceWarningType.RvOverLimit, failure);
            }

            return warnings;
        }

        private static void ImpossibleNodes(BalanceLevel level, List<BalanceWarning> warnings)
        {
            foreach (var phase in level.Phases)
            {
                var reachable = BalancePhaseState.StaticReachable(phase);
                foreach (var node in phase.Nodes.Values)
                {
                    bool matters = node.IsGoal(phase.LevelType) || node.Entities.Exists(e => e.IsNumeric);
                    if (matters && !reachable.Contains(node.Id))
                        Add(warnings, BalanceWarningType.ImpossibleNode, $"{node.Key}: không tới được từ start (kể cả khi gạt mọi Lever tới được).", node.Key);
                }
            }
        }

        private static void RelicDependence(BalanceAnalysis analysis, List<BalanceWarning> warnings)
        {
            if (analysis.Baseline.Wins > 0 || !analysis.RelicReports.Any(r => r.Wins > 0)) return;

            Add(warnings, BalanceWarningType.RequiresRelic, "Không có lượt thắng nào khi không relic — level cần relic mới qua được (theo mẫu).");

            var routes = analysis.RelicReports.SelectMany(r => r.MainRoutes).ToList();
            if (routes.Count == 0) return;

            var common = new HashSet<string>(routes[0].Example.Signature.DecisiveRelics);
            foreach (var route in routes.Skip(1))
                common.IntersectWith(route.Example.Signature.DecisiveRelics);

            foreach (var relic in common)
                Add(warnings, BalanceWarningType.MandatoryRelic, $"Mọi hướng thắng đều cần relic '{relic}'.");
        }

        private static void Routes(BalanceScenarioReport baseline, BalanceConfigSO config, List<BalanceWarning> warnings)
        {
            // Theo từng phase: đường tới đích áp đảo (chiếm phần lớn lượt thắng hoặc luôn mạnh hơn hẳn).
            for (int p = 0; p < baseline.PhaseMainRoutes.Count; p++)
            {
                var main = baseline.PhaseMainRoutes[p];
                string phase = baseline.PhaseMainRoutes.Count > 1 ? $"Phase {p + 1}: " : "";
                if (main.Count > 0 && main[0].Share > config.dominantShare)
                    Add(warnings, BalanceWarningType.DominantRoute, $"{phase}Hướng '{main[0].Key}' chiếm {main[0].Share:P0} lượt thắng.");
                else if (main.Count >= 2)
                {
                    var byPower = main.OrderByDescending(r => r.MeanFinalPower).ToList();
                    if (byPower[0].MeanFinalPower > byPower[1].MeanFinalPower * (1 + config.dominantMargin))
                        Add(warnings, BalanceWarningType.DominantRoute, $"{phase}Hướng '{byPower[0].Key}' luôn mạnh hơn các hướng khác ({byPower[0].MeanFinalPower:F0} so với {byPower[1].MeanFinalPower:F0}).");
                }
            }

            if (baseline.Wins == 0) return;

            foreach (var fork in baseline.Forks)
            {
                if (fork.Value.samples >= config.deadRouteMinSamples && fork.Value.wins == 0)
                    Add(warnings, BalanceWarningType.DeadRoute, $"{fork.Key}: rẽ vào đây {fork.Value.samples} lượt, không lượt nào thắng (theo mẫu).", fork.Key);
            }
        }

        private static void RelicStrength(BalanceAnalysis analysis, BalanceConfigSO config, List<BalanceWarning> warnings)
        {
            if (config.relicTooStrongFactor > 0f)
            {
                foreach (var report in analysis.RelicReports.Where(r => r.P90 > config.relicTooStrongFactor * analysis.Baseline.P90))
                    Add(warnings, BalanceWarningType.RelicTooStrong, $"{report.Label}: P90 Power {report.P90} > {config.relicTooStrongFactor}× baseline ({analysis.Baseline.P90}).");
            }

            if (config.relicTooStrongRoutes > 0)
            {
                foreach (var impact in analysis.RelicImpacts.Where(i => i.NewRoutes > config.relicTooStrongRoutes))
                    Add(warnings, BalanceWarningType.RelicTooStrong, $"Relic '{impact.RelicId}' mở {impact.NewRoutes} hướng mới.");
            }
        }

        private static void UselessRelics(BalanceLevel level, List<BalanceWarning> warnings)
        {
            var available = RelicMechanic.None;
            foreach (var node in level.AllNodes)
                available |= BalanceRunSimulator.Mechanics(node);

            foreach (var relic in level.Pool)
            {
                if (relic != null && (relic.requiredMechanic & ~available) != 0)
                    Add(warnings, BalanceWarningType.RelicUseless, $"Relic '{relic.relicId}' cần mechanic {relic.requiredMechanic} nhưng level không có.");
            }
        }

        private static void Bosses(BalanceLevel level, BalanceScenarioReport baseline, BalanceSettings settings, BalanceConfigSO config, List<BalanceWarning> warnings)
        {
            foreach (var phase in level.Phases)
            {
                var targets = config.ForPhase(phase, settings.difficulty);
                foreach (var node in phase.Nodes.Values)
                {
                    bool isBoss = node.Has(BalanceEntityKind.Boss) || node.HasCombat && node.IsGoal(phase.LevelType);
                    if (!isBoss || !baseline.MedianArrivalPower.TryGetValue(node.Key, out int arrival) || arrival <= 0) continue;

                    double ratio = (double)node.TotalEnemyPower / arrival;
                    // Tường relic (spec 2026-10-20 §6) cố ý trên bossRatioMax — không phải Boss quá khó.
                    if (BalanceRelicWall.IsWall(level, phase, node, arrival, settings, config)) continue;
                    if (ratio < targets.bossRatioMin)
                        Add(warnings, BalanceWarningType.BossTooEasy, $"{node.Key}: Boss {node.TotalEnemyPower} = {ratio:P0} Power lúc tới ({arrival}), dưới {targets.bossRatioMin:P0}.", node.Key);
                    else if (ratio > targets.bossRatioMax)
                        Add(warnings, BalanceWarningType.BossTooHard, $"{node.Key}: Boss {node.TotalEnemyPower} = {ratio:P0} Power lúc tới ({arrival}), trên {targets.bossRatioMax:P0}.", node.Key);
                }
            }
        }

        private static void Add(List<BalanceWarning> warnings, BalanceWarningType type, string message, string nodeKey = null) =>
            warnings.Add(new BalanceWarning { Type = type, Message = message, NodeKey = nodeKey });
    }
}
