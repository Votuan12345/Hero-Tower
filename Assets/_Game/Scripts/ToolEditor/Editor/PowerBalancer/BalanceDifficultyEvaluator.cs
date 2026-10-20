using System;
using System.Collections.Generic;
using System.Linq;

namespace HeroTower.Editor.PowerBalancer
{
    public sealed class BalanceScore
    {
        public bool Passed;
        // +1 quá dễ (cần khó hơn), −1 quá khó, 0 đạt.
        public int Direction;
        // Số hướng chính ít nhất trong các phase (0 = có phase không có hướng thắng chính).
        public int BaselineRoutes;
        // Hướng chính (đường tới đích) của từng phase.
        public List<int> PhaseRoutes = new();
        public int RelicRoutes;
        public double WinRate;
        public double Distance;
        // Phần của Distance do thiếu / thừa hướng nhờ relic — vòng Suggest bỏ qua (tường relic xử lý).
        public double RelicGap;
        public List<string> Notes = new();
    }

    // Chấm độ khó theo số hướng giải chính của từng phase (spec B8, B16; sửa 2026-10-19).
    public static class BalanceDifficultyEvaluator
    {
        // phaseDifficulties[i] = độ khó riêng của phase i (null = độ khó chung) — mục tiêu số hướng của phase đó.
        public static BalanceScore Evaluate(BalanceDifficulty difficulty, BalanceConfigSO config, BalanceScenarioReport baseline,
            IReadOnlyList<BalanceScenarioReport> relicReports, bool multiPhase, bool includeRelics = true,
            IReadOnlyList<BalanceDifficulty?> phaseDifficulties = null)
        {
            var targets = config.Get(difficulty);
            var score = new BalanceScore { WinRate = baseline.WinRate };

            // Tắt "Tính relic" (settings.includeRelics): chỉ chấm hướng chính baseline, bỏ mục tiêu hướng nhờ relic.
            bool relics = multiPhase && includeRelics;
            if (relics && relicReports != null && relicReports.Count > 0)
                score.RelicRoutes = RelicContributedRoutes(relicReports).Count;

            int phaseCount = Math.Max(1, Math.Max(baseline.PhaseMainRoutes.Count, phaseDifficulties?.Count ?? 0));
            double routeGap = 0;
            int under = 0, over = 0;
            var parts = new List<string>();
            for (int p = 0; p < phaseCount; p++)
            {
                int routes = p < baseline.PhaseMainRoutes.Count ? baseline.PhaseMainRoutes[p].Count : 0;
                var phaseTargets = config.Get(phaseDifficulties != null && p < phaseDifficulties.Count ? phaseDifficulties[p] ?? difficulty : difficulty);
                int min = multiPhase ? phaseTargets.multiPhaseRoutesMin : phaseTargets.singlePhaseRoutesMin;
                int max = multiPhase ? phaseTargets.multiPhaseRoutesMax : phaseTargets.singlePhaseRoutesMax;

                score.PhaseRoutes.Add(routes);
                routeGap += Gap(routes, min, max);
                under += Math.Max(0, min - routes);
                over += Math.Max(0, routes - max);
                parts.Add(phaseCount == 1 ? $"{routes} (mục tiêu {min}–{max})" : $"P{p + 1} {routes} ({min}–{max})");
            }

            score.BaselineRoutes = score.PhaseRoutes.Min();

            if (baseline.Wins == 0)
                score.Notes.Add(relics && score.RelicRoutes > 0
                    ? "Level cần relic mới thắng được (baseline không có hướng thắng)."
                    : "Baseline không có hướng thắng chính.");

            score.Notes.Add("Hướng chính: " + string.Join(" · ", parts) + ".");

            bool checkRelic = relics && difficulty != BalanceDifficulty.Easy;
            double relicGap = 0;
            if (checkRelic)
            {
                relicGap = Gap(score.RelicRoutes, targets.relicRoutesMin, targets.relicRoutesMax);
                score.Notes.Add($"Hướng nhờ relic: {score.RelicRoutes} (mục tiêu {targets.relicRoutesMin}–{targets.relicRoutesMax}).");
            }
            else if (multiPhase && !includeRelics)
            {
                score.Notes.Add("Không tính relic — bỏ qua mục tiêu hướng nhờ relic.");
            }

            double winGap = 0;
            if (targets.minWinRate > 0)
            {
                winGap = Math.Max(0, targets.minWinRate - score.WinRate);
                score.Notes.Add($"Tỉ lệ thắng: {score.WinRate:P0} (tối thiểu {targets.minWinRate:P0}).");
            }

            score.Distance = routeGap + relicGap + winGap * 10;
            score.RelicGap = relicGap;
            score.Passed = score.Distance == 0 && score.BaselineRoutes > 0;

            // Có phase không có hướng / thắng ít → quá khó (−1). Thiếu hướng nhiều hơn thừa → −1, ngược lại +1.
            // Thiếu hướng nhờ relic không kéo về "dễ hơn" — do bước tường relic xử lý (spec 2026-10-20 §10b).
            if (score.Passed)
                score.Direction = 0;
            else if (score.BaselineRoutes == 0 || winGap > 0 || under > over)
                score.Direction = -1;
            else if (over > 0)
                score.Direction = 1;
            else
                score.Direction = 0;

            if (score.BaselineRoutes == 0 && score.Distance == 0)
                score.Distance = 1;

            return score;
        }

        // Spec B18 (sửa 2026-10-19): hướng nhờ relic = nhóm lượt thắng theo bộ relic quyết định (bỏ đi thì lượt đó thua),
        // chiếm ≥ minRouteShare lượt thắng của kịch bản relic — tính cả khi đi đường baseline đã có.
        public static HashSet<string> RelicContributedRoutes(IReadOnlyList<BalanceScenarioReport> relicReports)
        {
            var contributed = new HashSet<string>();
            foreach (var report in relicReports)
            {
                foreach (var route in report.RelicRoutes)
                    contributed.Add(route.Key);
            }

            return contributed;
        }

        private static double Gap(int value, int min, int max) => value < min ? min - value : value > max ? value - max : 0;
    }
}
