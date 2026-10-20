using System;
using System.Collections.Generic;
using System.Linq;

namespace HeroTower.Editor.PowerBalancer
{
    public sealed class BalanceWallResult
    {
        public BalanceLevel Level;
        public BalanceScore Score;
        public List<BalanceScenarioReport> Reports = new();
        public List<string> WallNodes = new();
        public List<BalanceConflict> Conflicts = new();
    }

    // Tường relic (spec 2026-10-20 §6, GD chọn phương án a): khi thiếu hướng nhờ relic, nâng Boss / enemy đích
    // từ bossRatioMax lên tới relicWallRatioMax × Power lúc tới, phase cuối → đầu, cộng dồn. Không đặt tường ở nhánh phụ.
    public static class BalanceRelicWall
    {
        public static BalanceWallResult Raise(BalanceLevel source, BalanceSettings settings, BalanceConfigSO config, Func<float, bool> cancel)
        {
            var level = source.Clone();
            var result = new BalanceWallResult { Level = level };

            if (!Runs(level, settings))
                return result;

            var reports = BalanceSuggester.Analyze(level, settings, config, cancel, out var score);
            result.Score = score;
            result.Reports = reports;

            int min = config.Get(settings.difficulty).relicRoutesMin;
            if (score.RelicRoutes >= min || reports[0].Wins == 0) return result;

            var reasons = new List<string>();
            var stepConflicts = new List<BalanceConflict>();
            for (int p = level.Phases.Count - 1; p >= 0; p--)
            {
                var phase = level.Phases[p];
                if (config.ForPhase(phase, settings.difficulty).relicRoutesMin <= 0) continue;

                var ceiling = BalanceProgression.Ceiling(phase);
                var node = ceiling.NodeId != null ? phase.Nodes[ceiling.NodeId] : null;
                if (node == null || ceiling.Source != BalanceCeilingSource.GoalEnemy && !node.Has(BalanceEntityKind.Boss))
                {
                    reasons.Add($"P{p + 1}: không có Boss / enemy đích để làm tường");
                    continue;
                }

                var unlocked = node.Entities.Where(e => e.IsEnemy && !e.Locked).ToList();
                if (unlocked.Count == 0)
                {
                    reasons.Add($"P{p + 1}: trần {node.Key} bị Lock");
                    continue;
                }

                if (!reports[0].MedianArrivalPower.TryGetValue(node.Key, out int arrival))
                {
                    reasons.Add($"P{p + 1}: chưa lượt nào tới {node.Key}");
                    continue;
                }

                var targets = config.ForPhase(phase, settings.difficulty);
                var before = score.PhaseRoutes.ToList();
                // Boss đang trên bossRatioMax (GD chỉnh tay) → bắt đầu từ tỉ lệ hiện tại, không bao giờ hạ.
                double start = Math.Max((double)node.TotalEnemyPower / arrival, targets.bossRatioMax);
                for (double ratio = start + config.enemyRatioStep; ratio <= config.relicWallRatioMax + 1e-6; ratio += config.enemyRatioStep)
                {
                    var candidate = level.Clone();
                    SetTotal(candidate.Phases[p].Nodes[node.Id], (int)Math.Round(ratio * arrival), config);
                    var constrained = BalanceProgression.Constrain(candidate, reports[0], config, settings.difficulty);

                    var nextReports = BalanceSuggester.Analyze(candidate, settings, config, cancel, out var next);
                    if (nextReports[0].Wins == 0)
                    {
                        reasons.Add($"P{p + 1}: nâng {node.Key} lên {ratio:0.00}× làm baseline thua hết");
                        break;
                    }

                    string lost = LostRoutes(level, before, next, settings, config);
                    if (lost != null)
                    {
                        reasons.Add($"P{p + 1}: nâng {node.Key} lên {ratio:0.00}× làm {lost}");
                        break;
                    }

                    level = candidate;
                    reports = nextReports;
                    score = next;
                    stepConflicts = constrained;
                    if (!result.WallNodes.Contains(node.Key))
                        result.WallNodes.Add(node.Key);
                    if (score.RelicRoutes >= min) break;
                }

                if (score.RelicRoutes >= min) break;
            }

            result.Level = level;
            result.Score = score;
            result.Reports = reports;
            result.Conflicts.AddRange(stepConflicts);
            if (score.RelicRoutes < min)
            {
                if (reasons.Count == 0)
                    reasons.Add($"đã nâng tới {config.relicWallRatioMax:0.00}× ở mọi phase");
                result.Conflicts.Add(new BalanceConflict
                {
                    Constraint = BalanceConstraint.RelicRoutes,
                    Message = $"Thiếu hướng nhờ relic: {score.RelicRoutes} (cần {min}) — " + string.Join("; ", reasons) + "."
                });
            }

            return result;
        }

        // Tường chỉ chạy ở level ≥2 phase, bật "Tính relic", không phải Easy, pool có relic.
        // Pool rỗng: không relic nào có thể quyết định thắng — điểm độ khó đã báo thiếu, không nâng vô ích.
        public static bool Runs(BalanceLevel level, BalanceSettings settings) =>
            level.IsMultiPhase && settings.includeRelics && settings.difficulty != BalanceDifficulty.Easy && level.Pool.Any(r => r != null);

        // Node trần đang là tường: tỉ lệ / Power lúc tới trong (bossRatioMax, relicWallRatioMax], chỉ khi tường được chạy (Runs).
        public static bool IsWall(BalanceLevel level, BalancePhase phase, BalanceNode node, int arrival, BalanceSettings settings, BalanceConfigSO config)
        {
            if (!Runs(level, settings) || arrival <= 0) return false;

            var targets = config.ForPhase(phase, settings.difficulty);

            var ceiling = BalanceProgression.Ceiling(phase);
            if (ceiling.NodeId != node.Id && !node.Has(BalanceEntityKind.Boss)) return false;

            double ratio = (double)node.TotalEnemyPower / arrival;
            return ratio > targets.bossRatioMax && ratio <= config.relicWallRatioMax + 1e-6;
        }

        // Mục tiêu độ khó (5b) đứng trên hướng nhờ relic (6): không được làm phase nào ít hướng chính hơn min (hoặc hơn trước khi nâng).
        private static string LostRoutes(BalanceLevel level, List<int> before, BalanceScore next, BalanceSettings settings, BalanceConfigSO config)
        {
            for (int i = 0; i < before.Count && i < next.PhaseRoutes.Count; i++)
            {
                var targets = config.ForPhase(level.Phases[i], settings.difficulty);
                int need = Math.Min(before[i], level.IsMultiPhase ? targets.multiPhaseRoutesMin : targets.singlePhaseRoutesMin);
                if (next.PhaseRoutes[i] < need)
                    return $"hướng chính P{i + 1} còn {next.PhaseRoutes[i]} (cần {need})";
            }

            return null;
        }

        private static void SetTotal(BalanceNode node, int total, BalanceConfigSO config)
        {
            var unlocked = node.Entities.Where(e => e.IsEnemy && !e.Locked).ToList();
            int locked = node.Entities.Where(e => e.IsEnemy && e.Locked).Sum(e => e.Value);
            BalanceSuggester.Split(unlocked, Math.Max(unlocked.Count, total - locked));
            foreach (var enemy in unlocked)
                enemy.Value = BalanceSuggester.PrettyAtLeast(enemy.Value, 1, config);
        }
    }
}
