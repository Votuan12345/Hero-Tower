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
        public int BaselineRoutes;
        public int RelicRoutes;
        public double WinRate;
        public double Distance;
        public List<string> Notes = new();
    }

    // Chấm độ khó theo số hướng giải chính (spec B8, B16).
    public static class BalanceDifficultyEvaluator
    {
        public static BalanceScore Evaluate(BalanceDifficulty difficulty, BalanceConfigSO config, BalanceScenarioReport baseline,
            IReadOnlyList<BalanceScenarioReport> relicReports, bool multiPhase, bool includeRelics = true)
        {
            var targets = config.Get(difficulty);
            var score = new BalanceScore
            {
                BaselineRoutes = baseline.MainRoutes.Count,
                WinRate = baseline.WinRate
            };

            // Tắt "Tính relic" (settings.includeRelics): chỉ chấm hướng chính baseline, bỏ mục tiêu hướng nhờ relic.
            bool relics = multiPhase && includeRelics;
            if (relics && relicReports != null && relicReports.Count > 0)
                score.RelicRoutes = RelicContributedRoutes(baseline, relicReports).Count;

            int routes = score.BaselineRoutes + (relics ? score.RelicRoutes : 0);
            int min = multiPhase ? targets.multiPhaseRoutesMin : targets.singlePhaseRoutesMin;
            int max = multiPhase ? targets.multiPhaseRoutesMax : targets.singlePhaseRoutesMax;

            if (score.BaselineRoutes == 0)
                score.Notes.Add(relics && score.RelicRoutes > 0
                    ? "Level cần relic mới thắng được (baseline không có hướng thắng)."
                    : "Baseline không có hướng thắng chính.");

            double routeGap = Gap(routes, min, max);
            score.Notes.Add($"Hướng chính: {routes} (mục tiêu {min}–{max}).");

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
            score.Passed = score.Distance == 0 && score.BaselineRoutes > 0;

            // Thiếu hướng / thắng ít → quá khó (−1); thừa hướng → quá dễ (+1). Vừa thừa tổng vừa thiếu relic → ưu tiên làm khó hơn.
            bool tooHard = score.BaselineRoutes == 0 || winGap > 0 || routes < min || checkRelic && score.RelicRoutes < targets.relicRoutesMin;
            if (score.Passed)
                score.Direction = 0;
            else
                score.Direction = tooHard && routes <= max ? -1 : 1;

            if (score.BaselineRoutes == 0 && score.Distance == 0)
                score.Distance = 1;

            return score;
        }

        // Hướng chính của kịch bản relic (bỏ tên relic) không có trong tập hướng chính baseline.
        public static HashSet<string> RelicContributedRoutes(BalanceScenarioReport baseline, IReadOnlyList<BalanceScenarioReport> relicReports)
        {
            var known = new HashSet<string>(baseline.MainRoutes.Select(r => r.KeyWithoutRelics));
            var contributed = new HashSet<string>();
            foreach (var report in relicReports)
            {
                foreach (var route in report.MainRoutes)
                {
                    // Spec B18: hướng nhờ relic = hướng chính có ≥1 relic quyết định; cùng đường + relic quyết định khác = hướng khác.
                    if (route.Example.Signature.DecisiveRelics.Count == 0) continue;
                    if (!known.Contains(route.KeyWithoutRelics))
                        contributed.Add(route.Key);
                }
            }

            return contributed;
        }

        private static double Gap(int value, int min, int max) => value < min ? min - value : value > max ? value - max : 0;
    }
}
