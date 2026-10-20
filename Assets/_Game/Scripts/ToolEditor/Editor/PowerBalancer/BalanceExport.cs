using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HeroTower.Editor.PowerBalancer
{
    // Xuất báo cáo JSON (spec §9). DTO phẳng cho JsonUtility.
    public static class BalanceExport
    {
        [Serializable]
        private class NodeRow
        {
            public string key;
            public string kind;
            public int current;
            public int value;
            public bool locked;
            public bool rv;
        }

        [Serializable]
        private class RouteRow
        {
            public string key;
            public int wins;
            public double share;
            public double meanFinalPower;
        }

        [Serializable]
        private class ReportRow
        {
            public string label;
            public int attempts;
            public int wins;
            public double winRate;
            // Power cuối chỉ tính lượt thắng.
            public int p10;
            public int p50;
            public int p90;
            public List<double> phaseEndPowerMean = new();
            public List<RouteRow> mainRoutes = new();
            public List<RouteRow> minorRoutes = new();
            // Đường tới đích từng phase — dùng chấm độ khó.
            public List<PhaseRoutesRow> phaseRoutes = new();
            public List<string> limits = new();
        }

        [Serializable]
        private class PhaseRoutesRow
        {
            public int phase;
            public List<RouteRow> mainRoutes = new();
            public int minorRouteCount;
        }

        [Serializable]
        private class RelicRow
        {
            public string relicId;
            public int samples;
            public double medianGain;
            public int winsOnlyWithRelic;
            public int newRoutes;
            public string tier;
        }

        // Báo cáo theo node (spec 2026-10-20 §8). arrival* = -1 khi chưa lượt baseline nào tới.
        [Serializable]
        private class InsightRow
        {
            public string key;
            public int arrivalMin = -1;
            public int arrivalMedian = -1;
            public int arrivalMax = -1;
            public double ratio;
            public string status;
            public List<string> reasons = new();
            public List<string> warnings = new();
            public List<string> scenarios = new();
        }

        [Serializable]
        private class TargetRow
        {
            public int phase;
            public long target;
            public long achieved;
            public bool passed;
            public string reason;
        }

        [Serializable]
        private class Root
        {
            public string level;
            public string coverage;
            public BalanceSettings settings;
            public bool passed;
            public int baselineRoutes;
            public List<int> phaseRoutes = new();
            public int relicRoutes;
            public List<string> scoreNotes = new();
            public List<NodeRow> nodes = new();
            public List<InsightRow> progression = new();
            public List<ReportRow> reports = new();
            public List<RelicRow> relics = new();
            public List<string> warnings = new();
            public List<string> errors = new();
            public List<string> limits = new();
            // Target Power: trống khi chưa chạy "Suggest theo Target" trên bản nháp hiện tại.
            public string targetMode;
            public long levelTarget;
            public long levelAchieved;
            public List<TargetRow> targets = new();
        }

        public static string ToJson(BalanceSettings settings, BalanceLevel draft, BalanceAnalysis analysis, List<BalanceWarning> warnings, BalanceIssues issues,
            BalanceTargetResult target = null)
        {
            var root = new Root
            {
                level = draft.Root != null ? draft.Root.name : "",
                coverage = "Mô phỏng theo mẫu (không vét cạn). " + string.Join(" ", issues?.Limits ?? new List<string>()),
                settings = settings,
                limits = issues?.Limits.ToList() ?? new List<string>(),
                errors = issues?.Errors.ToList() ?? new List<string>()
            };

            if (target != null)
            {
                root.targetMode = target.Mode.ToString();
                root.levelTarget = target.LevelTarget;
                root.levelAchieved = target.LevelAchieved;
                root.targets = target.Phases.Select(p => new TargetRow { phase = p.Phase, target = p.Target, achieved = p.Achieved, passed = p.Passed, reason = p.Reason ?? "" }).ToList();
            }

            foreach (var node in draft.AllNodes)
            {
                foreach (var entity in node.Entities.Where(e => e.IsNumeric))
                {
                    root.nodes.Add(new NodeRow
                    {
                        key = node.Key,
                        kind = entity.Kind + (entity.Kind == BalanceEntityKind.Item ? "/" + entity.ItemType : ""),
                        current = entity.Current,
                        value = entity.Value,
                        locked = entity.Locked,
                        rv = entity.IsRv
                    });
                }
            }

            if (analysis != null)
            {
                if (analysis.Score != null)
                {
                    root.passed = analysis.Score.Passed;
                    root.baselineRoutes = analysis.Score.BaselineRoutes;
                    root.phaseRoutes = analysis.Score.PhaseRoutes.ToList();
                    root.relicRoutes = analysis.Score.RelicRoutes;
                    root.scoreNotes = analysis.Score.Notes.ToList();
                }

                var all = new List<BalanceScenarioReport>();
                if (analysis.Baseline != null) all.Add(analysis.Baseline);
                all.AddRange(analysis.RelicReports);
                all.AddRange(analysis.CapReports);
                all.AddRange(analysis.BombReports);
                all.AddRange(analysis.RvReports);
                root.reports = all.Select(ToRow).ToList();

                if (analysis.Insights != null)
                {
                    root.progression = analysis.Insights.Values.Select(i => new InsightRow
                    {
                        key = i.NodeKey,
                        arrivalMin = i.ArrivalMin ?? -1,
                        arrivalMedian = i.ArrivalMedian ?? -1,
                        arrivalMax = i.ArrivalMax ?? -1,
                        ratio = i.Ratio,
                        status = i.Status.ToString(),
                        reasons = i.Reasons.ToList(),
                        warnings = i.Warnings.Select(w => w.Type + ": " + w.Message).ToList(),
                        scenarios = i.Scenarios.ToList()
                    }).ToList();
                }

                root.relics = analysis.RelicImpacts.Select(i => new RelicRow
                {
                    relicId = i.RelicId,
                    samples = i.Samples,
                    medianGain = i.MedianGain,
                    winsOnlyWithRelic = i.WinsOnlyWithRelic,
                    newRoutes = i.NewRoutes,
                    tier = i.Tier.ToString()
                }).ToList();
            }

            if (warnings != null)
                root.warnings = warnings.Select(w => w.Type + ": " + w.Message).ToList();

            return JsonUtility.ToJson(root, true);
        }

        private static ReportRow ToRow(BalanceScenarioReport report) => new()
        {
            label = report.Label,
            attempts = report.Attempts,
            wins = report.Wins,
            winRate = report.WinRate,
            p10 = report.P10,
            p50 = report.P50,
            p90 = report.P90,
            phaseEndPowerMean = report.PhaseEndPowerMean.ToList(),
            mainRoutes = report.MainRoutes.Select(ToRoute).ToList(),
            minorRoutes = report.MinorRoutes.Select(ToRoute).ToList(),
            phaseRoutes = report.PhaseMainRoutes.Select((main, p) => new PhaseRoutesRow
            {
                phase = p + 1,
                mainRoutes = main.Select(ToRoute).ToList(),
                minorRouteCount = p < report.PhaseMinorRoutes.Count ? report.PhaseMinorRoutes[p].Count : 0
            }).ToList(),
            limits = report.Limits.ToList()
        };

        private static RouteRow ToRoute(BalanceRoute route) => new()
        {
            key = route.Key,
            wins = route.Wins,
            share = route.Share,
            meanFinalPower = route.MeanFinalPower
        };
    }
}
