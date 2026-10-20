using System;
using System.Collections.Generic;
using System.Linq;

namespace HeroTower.Editor.PowerBalancer
{
    public enum BalanceNodeStatus { Anchor, Ceiling, RelicWall, Raised, Lowered, Kept, Unverified }

    // Một dòng báo cáo theo node enemy (spec 2026-10-20 §8) — bảng Node, Cảnh báo, Export.
    public sealed class BalanceNodeInsight
    {
        public string NodeKey;
        public int? ArrivalMin;
        public int? ArrivalMedian;
        public int? ArrivalMax;
        public double Ratio;
        public BalanceNodeStatus Status;
        public List<string> Reasons = new();
        public List<BalanceWarning> Warnings = new();
        public List<string> Scenarios = new();
    }

    public static class BalanceNodeInsights
    {
        public static Dictionary<string, BalanceNodeInsight> Build(BalanceLevel level, BalanceAnalysis analysis, BalanceSettings settings, BalanceConfigSO config)
        {
            var result = new Dictionary<string, BalanceNodeInsight>();
            var baseline = analysis?.Baseline;
            if (baseline == null) return result;

            // Sàn / trần tính trên bản sao — báo cáo không bao giờ sửa bản nháp.
            var bounds = new Dictionary<string, BalanceNodeBounds>();
            BalanceProgression.Constrain(level.Clone(), baseline, config, settings.difficulty, bounds);

            for (int p = 0; p < level.Phases.Count; p++)
            {
                var phase = level.Phases[p];
                var targets = config.ForPhase(phase, settings.difficulty);
                var ceiling = BalanceProgression.Ceiling(phase);
                string anchor = p < level.Phases.Count - 1 ? BalanceProgression.Anchor(phase) : null;
                string prevAnchor = p > 0 ? BalanceProgression.Anchor(level.Phases[p - 1]) : null;
                var prevAnchorNode = prevAnchor != null ? level.Phases[p - 1].Nodes[prevAnchor] : null;
                var openings = prevAnchorNode != null ? new HashSet<string>(BalanceProgression.OpeningEnemies(phase)) : new HashSet<string>();

                foreach (var node in phase.Nodes.Values.Where(n => n.HasCombat))
                {
                    var insight = new BalanceNodeInsight { NodeKey = node.Key };
                    result[node.Key] = insight;
                    int value = node.TotalEnemyPower;
                    int current = node.Entities.Where(e => e.IsEnemy).Sum(e => e.Current);

                    Scenarios(insight, node, analysis);

                    if (!baseline.MedianArrivalPower.TryGetValue(node.Key, out int median))
                    {
                        insight.Status = BalanceNodeStatus.Unverified;
                        insight.Reasons.Add("Chưa lượt baseline nào tới — giữ số, chưa kiểm chứng.");
                        Warn(insight, BalanceWarningType.Unverified, "chưa lượt baseline nào tới — chưa kiểm chứng.");
                        continue;
                    }

                    insight.ArrivalMin = baseline.MinArrivalPower.TryGetValue(node.Key, out int min) ? min : median;
                    insight.ArrivalMedian = median;
                    insight.ArrivalMax = baseline.MaxArrivalPower.TryGetValue(node.Key, out int max) ? max : median;
                    insight.Ratio = median > 0 ? (double)value / median : 0;

                    bool exempt = ceiling.Source == BalanceCeilingSource.None || BalanceProgression.IsCeilingExempt(phase, node, ceiling);
                    insight.Status = BalanceRelicWall.IsWall(level, phase, node, median, settings, config) ? BalanceNodeStatus.RelicWall
                        : node.Id == anchor ? BalanceNodeStatus.Anchor
                        : node.Id == ceiling.NodeId ? BalanceNodeStatus.Ceiling
                        : value > current ? BalanceNodeStatus.Raised
                        : value < current ? BalanceNodeStatus.Lowered
                        : BalanceNodeStatus.Kept;

                    if (value != current)
                        insight.Reasons.Add($"{(value > current ? "Tăng" : "Giảm")} {N(current)} → {N(value)} ({insight.Ratio:P0} Power lúc tới).");

                    if (bounds.TryGetValue(node.Key, out var b))
                        Explain(insight, b, ceiling, phase, config);

                    if (openings.Contains(node.Id))
                    {
                        int anchorValue = prevAnchorNode.TotalEnemyPower;
                        if (value <= anchorValue)
                            Warn(insight, BalanceWarningType.BelowAnchor, $"enemy mở đầu {N(value)} ≤ mốc phase trước {N(anchorValue)} ({prevAnchorNode.Key}).");
                        else if (value >= insight.ArrivalMin)
                            Warn(insight, BalanceWarningType.PartlyUnbeatable, $"một phần lượt tới không đánh nổi (Power thấp nhất {N(insight.ArrivalMin.Value)}).");
                    }

                    if (!exempt && value >= ceiling.Value)
                        Warn(insight, BalanceWarningType.AboveCeiling, $"{N(value)} ≥ trần phase {N(ceiling.Value)} ({phase.Index}:{ceiling.NodeId}).");

                    double spike = (targets.enemyRatio + config.paceSpikeMargin) * median;
                    bool bossLike = node.Has(BalanceEntityKind.Boss) || node.IsGoal(phase.LevelType);
                    if (!bossLike && value > spike)
                        Warn(insight, BalanceWarningType.PaceSpike, $"tăng đột ngột: {N(value)} > {targets.enemyRatio + config.paceSpikeMargin:0.##} × Power lúc tới ({N(median)}).");

                    Beatable(insight, node, value, analysis);
                    Blocked(insight, node, value, analysis);
                }

                PaceAlongRoutes(level, phase, p, baseline, config, result);
            }

            return result;
        }

        private static void Explain(BalanceNodeInsight insight, BalanceNodeBounds b, BalanceCeiling ceiling, BalancePhase phase, BalanceConfigSO config)
        {
            if (b.FloorRule == "Continuity")
                insight.Reasons.Add($"Mở đầu nhánh P{phase.Index + 1} → phải > mốc {N(b.AnchorValue)} ({b.AnchorKey}) và < Power lúc tới.");
            else if (b.FloorRule == "Pace")
                insight.Reasons.Add($"Không tụt dưới {N(b.Floor)} (= {config.paceDropRatio:0.##} × enemy liền trước nhỏ nhất).");

            if (b.CapRule == "Ceiling")
                insight.Reasons.Add($"Phải dưới trần phase {N(ceiling.Value)} ({phase.Index}:{ceiling.NodeId}).");
            else if (b.CapRule == "Pace" && b.SoftCap != int.MaxValue)
                insight.Reasons.Add($"Không vượt {N(b.SoftCap)} (luật tăng đột ngột).");
        }

        // Power lúc tới theo từng kịch bản đã chạy (relic gộp khoảng, từng RV, tất cả RV).
        private static void Scenarios(BalanceNodeInsight insight, BalanceNode node, BalanceAnalysis analysis)
        {
            if (Range(analysis.Baseline, node.Key, out int bMin, out int bMed, out int bMax))
                insight.Scenarios.Add($"Baseline: {N(bMin)} · {N(bMed)} · {N(bMax)}");

            var relic = analysis.RelicReports.Where(r => r.MinArrivalPower.ContainsKey(node.Key)).ToList();
            if (relic.Count > 0)
                insight.Scenarios.Add($"Relic: {N(relic.Min(r => r.MinArrivalPower[node.Key]))}–{N(relic.Max(r => r.MaxArrivalPower[node.Key]))}");

            foreach (var rv in analysis.RvReports)
            {
                if (!rv.MedianArrivalPower.TryGetValue(node.Key, out int median)) continue;
                if (rv.Options.OnlyRvKey != null)
                    insight.Scenarios.Add($"RV {rv.Options.OnlyRvKey}: {N(median)}");
                else if (rv.Options.ClaimAllRv)
                    insight.Scenarios.Add($"Tất cả RV: {N(median)}");
            }
        }

        // Enemy ≥ Power cao nhất của baseline: có kịch bản relic / RV đánh được → "cần relic", không ai đánh nổi → cảnh báo.
        private static void Beatable(BalanceNodeInsight insight, BalanceNode node, int value, BalanceAnalysis analysis)
        {
            if (insight.ArrivalMax.HasValue && value < insight.ArrivalMax.Value) return;

            bool relic = analysis.RelicReports.Any(r => r.MaxArrivalPower.TryGetValue(node.Key, out int m) && m > value);
            bool rv = analysis.RvReports.Any(r => r.MaxArrivalPower.TryGetValue(node.Key, out int m) && m > value);
            if (relic)
                Warn(insight, BalanceWarningType.NeedsRelic, "cần relic — baseline không lượt nào đánh nổi, kịch bản relic đánh được (đường thắng nhờ relic).");
            else if (!rv)
                Warn(insight, BalanceWarningType.Unbeatable, $"không vượt được: {N(value)} ≥ Power lúc tới cao nhất ở mọi kịch bản đã chạy.");
        }

        // Kịch bản relic có lượt thua ở node mà baseline luôn qua (vd Forbidden Power).
        private static void Blocked(BalanceNodeInsight insight, BalanceNode node, int value, BalanceAnalysis analysis)
        {
            if (!insight.ArrivalMin.HasValue || value >= insight.ArrivalMin.Value) return;

            foreach (var report in analysis.RelicReports)
            {
                bool lost = report.Examples.Any(e => !e.Won && e.Trace.Count > 0 && e.Trace[e.Trace.Count - 1].NodeKey == node.Key);
                if (lost)
                    Warn(insight, BalanceWarningType.ScenarioBlocks, $"kịch bản '{report.Label}' có lượt thua ở đây trong khi baseline luôn qua.");
            }
        }

        // Tụt nhịp xét dọc từng hướng chính thật của baseline (đường tới đích B7'), dãy enemy theo thứ tự đi.
        private static void PaceAlongRoutes(BalanceLevel level, BalancePhase phase, int p, BalanceScenarioReport baseline, BalanceConfigSO config,
            Dictionary<string, BalanceNodeInsight> result)
        {
            if (p >= baseline.PhaseMainRoutes.Count) return;

            foreach (var route in baseline.PhaseMainRoutes[p])
            {
                var enemies = route.KeyWithoutRelics.Split('>')
                    .Where(id => phase.Nodes.TryGetValue(id, out var n) && n.HasCombat)
                    .Select(id => phase.Nodes[id]).ToList();
                for (int i = 1; i < enemies.Count; i++)
                {
                    int before = enemies[i - 1].TotalEnemyPower, value = enemies[i].TotalEnemyPower;
                    if (value >= config.paceDropRatio * before || !result.TryGetValue(enemies[i].Key, out var insight)) continue;
                    if (insight.Warnings.Any(w => w.Type == BalanceWarningType.PaceDrop)) continue;

                    Warn(insight, BalanceWarningType.PaceDrop, $"tụt nhịp trên hướng '{route.KeyWithoutRelics}': {N(before)} ({enemies[i - 1].Key}) → {N(value)}.");
                }
            }
        }

        private static bool Range(BalanceScenarioReport report, string key, out int min, out int median, out int max)
        {
            min = median = max = 0;
            if (report == null || !report.MedianArrivalPower.TryGetValue(key, out median)) return false;

            min = report.MinArrivalPower.TryGetValue(key, out int a) ? a : median;
            max = report.MaxArrivalPower.TryGetValue(key, out int b) ? b : median;
            return true;
        }

        private static void Warn(BalanceNodeInsight insight, BalanceWarningType type, string message) =>
            insight.Warnings.Add(new BalanceWarning { Type = type, NodeKey = insight.NodeKey, Message = $"{insight.NodeKey}: {message}" });

        private static string N(long value) => BalanceProgression.N(value);
    }
}
