using System;
using System.Collections.Generic;
using System.Linq;
using HeroTower.Relic;
using HeroTower.Shared;

namespace HeroTower.Editor.PowerBalancer
{
    public sealed class BalanceSuggestResult
    {
        public BalanceLevel Level;
        public BalanceScore Score;
        public List<BalanceScenarioReport> Reports = new();
        public bool ReachedTarget;
        public string Note = "";
        // Ràng buộc bị nhường (spec 2026-10-20 §7) — có thì không bao giờ báo Đạt.
        public List<BalanceConflict> Conflicts = new();
    }

    // Đề xuất Power (spec §6). Mọi hàm làm trên bản sao, bỏ qua entity Locked, không đổi loại item, giá trị ≥ 1.
    public static class BalanceSuggester
    {
        public static BalanceSuggestResult SuggestEnemies(BalanceLevel source, BalanceSettings settings, BalanceConfigSO config, Func<float, bool> cancel)
        {
            // Độ lệch chung cộng vào tỉ lệ của từng phase khi tool tự chỉnh khó hơn / dễ hơn.
            double offset = 0;
            var current = source.Clone();
            var notes = new HashSet<string>();

            BalanceLevel best = null;
            BalanceScore bestScore = null;
            List<BalanceScenarioReport> bestReports = null;
            List<BalanceConflict> bestConflicts = new();
            int bestRank = -1;

            for (int i = 0; i < Math.Max(1, config.suggestIterations); i++)
            {
                var arrival = BalanceScenarioRunner.Run(current, BalanceScenarioRunner.Baseline(settings), config, cancel);
                var candidate = current.Clone();
                var roundNotes = new HashSet<string>();
                ApplyEnemyRatio(candidate, arrival.MedianArrivalPower, config, settings.difficulty, offset, roundNotes);
                // Spec 2026-10-20: kẹp theo tiến trình (mốc, trần, nhịp) sau khi đặt theo tỉ lệ.
                var conflicts = BalanceProgression.Constrain(candidate, arrival, config, settings.difficulty);

                var reports = Analyze(candidate, settings, config, cancel, out var score);
                int rank = BalanceProgression.Rank(reports[0], conflicts);
                // Hướng nhờ relic không chấm trong vòng tỉ lệ — bước tường relic xử lý sau (spec 2026-10-20 §10b).
                double distance = score.Distance - score.RelicGap;
                if (reports[0].Wins > 0 && (bestScore == null || rank > bestRank || rank == bestRank && distance < bestScore.Distance - bestScore.RelicGap))
                {
                    best = candidate;
                    bestScore = score;
                    bestReports = reports;
                    bestConflicts = conflicts;
                    bestRank = rank;
                    notes = roundNotes;
                }
                else if (best == null)
                {
                    notes = roundNotes;
                }

                if (distance == 0 && score.BaselineRoutes > 0 && conflicts.Count == 0) break;

                offset = Math.Max(-2.0, Math.Min(2.0, offset + config.enemyRatioStep * score.Direction));
                // Luôn đi tiếp từ bản vừa đề xuất: node nằm sau enemy mạnh chỉ lộ ra khi enemy trước đã được cân.
                current = candidate;
            }

            if (best == null)
            {
                notes.Add("Không có bản đề xuất nào thắng được ở baseline (không relic, không RV). Kiểm tra node bị Lock hoặc mechanic. Bản nháp giữ nguyên.");
                return new BalanceSuggestResult { Level = source.Clone(), Note = string.Join("\n", notes) };
            }

            // Spec 2026-10-20 §6: thiếu hướng nhờ relic → tường ở Boss / enemy đích.
            var wall = BalanceRelicWall.Raise(best, settings, config, cancel);
            if (wall.Score != null)
            {
                best = wall.Level;
                bestScore = wall.Score;
                bestReports = wall.Reports;
                bestConflicts.AddRange(wall.Conflicts);
                if (wall.WallNodes.Count > 0)
                    notes.Add("Tường relic: " + string.Join(", ", wall.WallNodes) + ".");
            }

            // Kiểm lại trên số cuối cùng với Power lúc tới mới — vi phạm còn lại là ràng buộc bị nhường.
            bestConflicts = BalanceProgression.Merge(bestConflicts, BalanceProgression.Validate(best, bestReports[0], config, settings.difficulty));

            if (!bestScore.Passed)
                notes.Add("Chưa đạt mục tiêu độ khó sau số vòng cho phép — giữ bản gần mục tiêu nhất.");

            var lines = notes.ToList();
            if (bestConflicts.Count > 0)
                lines.Add(BalanceProgression.DescribeConflicts(bestConflicts));

            return new BalanceSuggestResult
            {
                Level = best,
                Score = bestScore,
                Reports = bestReports,
                ReachedTarget = bestScore.Passed && bestConflicts.Count == 0,
                Conflicts = bestConflicts,
                Note = string.Join("\n", lines)
            };
        }

        public static BalanceSuggestResult SuggestItems(BalanceLevel source, BalanceSettings settings, BalanceConfigSO config, Func<float, bool> cancel)
        {
            var arrival = BalanceScenarioRunner.Run(source, BalanceScenarioRunner.Baseline(settings), config, cancel).MedianArrivalPower;
            var candidate = source.Clone();
            var debuffs = new List<BalanceEntity>();
            var notes = new List<string>();

            foreach (var node in candidate.AllNodes)
            {
                var targets = config.ForPhase(candidate.Phases.Find(p => p.Index == node.Phase), settings.difficulty);
                foreach (var item in node.Entities)
                {
                    if (item.Kind != BalanceEntityKind.Item || item.IsRv || item.Locked) continue;

                    if (item.ItemType == ItemType.Multiplier)
                    {
                        item.Value = Math.Max(targets.multiplierMin, Math.Min(targets.multiplierMax, item.Value));
                        continue;
                    }

                    if (!arrival.TryGetValue(node.Key, out int power))
                    {
                        notes.Add($"{node.Key}: chưa lượt nào tới — giữ giá trị.");
                        continue;
                    }

                    if (item.ItemType == ItemType.Buff)
                    {
                        item.Value = Round(AtLeastOne(targets.buffRatio * power), config);
                    }
                    else if (item.ItemType == ItemType.DeBuff)
                    {
                        item.Value = Round(AtLeastOne(targets.debuffRatio * power), config);
                        debuffs.Add(item);
                    }
                }
            }

            // DeBuff phải luôn để lại đường thắng ở baseline.
            var reports = Analyze(candidate, settings, config, cancel, out var score);
            for (int i = 0; i < 4 && reports[0].Wins == 0 && debuffs.Count > 0; i++)
            {
                foreach (var debuff in debuffs)
                    debuff.Value = Round(AtLeastOne(debuff.Value * 0.75), config);
                reports = Analyze(candidate, settings, config, cancel, out score);
            }

            // Item đổi thì Power lúc tới enemy cũng đổi — enemy cần cân lại theo item mới.
            if (reports[0].Wins == 0)
                notes.Add("Baseline chưa có lượt thắng với giá trị item mới — chạy Suggest Enemy + Boss tiếp theo.");

            return new BalanceSuggestResult { Level = candidate, Score = score, Reports = reports, ReachedTarget = score.Passed, Note = string.Join("\n", notes) };
        }

        public static BalanceSuggestResult SuggestRv(BalanceLevel source, BalanceSettings settings, BalanceConfigSO config, Func<float, bool> cancel)
        {
            int marked = source.AllNodes.SelectMany(n => n.Entities).Count(e => IsRvReward(e) && e.RvAllowOp);
            if (marked > config.rvOpBudget)
                throw new ArgumentException($"Đánh dấu {marked} RV OP, vượt ngân sách {config.rvOpBudget} của Config.");

            var editable = source.AllNodes.Where(n => n.Entities.Exists(e => IsRvReward(e) && !e.Locked)).ToList();
            if (editable.Count == 0)
                throw new InvalidOperationException("Không có RV Buff/Multiplier nào chưa khoá.");

            if (BalanceScenarioRunner.Run(source, BalanceScenarioRunner.Baseline(settings), config, cancel).Wins == 0)
                throw new InvalidOperationException("Baseline (không RV, không relic) không có lượt thắng — cân Enemy/Item trước. Không đổi RV.");

            var probe = BalanceScenarioRunner.Run(source, BalanceScenarioRunner.CompareRv(source, settings)[0], config, cancel);
            var initial = source.Clone();
            var notes = new List<string>();

            foreach (var node in initial.AllNodes)
            {
                foreach (var rv in node.Entities.Where(e => IsRvReward(e) && !e.Locked))
                {
                    if (!probe.Rv.TryGetValue(node.Key, out var visit) || visit.Visits == 0)
                    {
                        notes.Add($"{node.Key}: chưa lượt nào tới RV — giữ giá trị.");
                        continue;
                    }

                    double arrival = visit.MeanBefore;
                    double bonus = Math.Max(arrival * config.rvArrivalBonus, TypicalItem(source, node, rv.ItemType, arrival) * config.rvNormalItemFactor);
                    if (rv.RvAllowOp)
                        bonus *= 2;

                    rv.Value = rv.ItemType == ItemType.Multiplier
                        ? Math.Max(2, (int)Math.Ceiling(1 + bonus / Math.Max(1, arrival)))
                        : PrettyValue(AtLeastOne(Math.Floor(bonus)), config.prettifySignificantDigits, true, config.prettifyMultiple);
                }
            }

            var failures = new List<string>();
            for (int pass = 0; pass < 6; pass++)
            {
                var candidate = initial.Clone();
                double scale = Math.Pow(0.75, pass);
                foreach (var rv in candidate.AllNodes.SelectMany(n => n.Entities).Where(e => IsRvReward(e) && !e.Locked && !e.RvAllowOp))
                {
                    rv.Value = rv.ItemType == ItemType.Multiplier
                        ? Math.Max(2, 1 + (int)Math.Floor((rv.Value - 1) * scale))
                        : PrettyValue(AtLeastOne(Math.Floor(rv.Value * scale)), config.prettifySignificantDigits, true, config.prettifyMultiple);
                }

                var reports = BalanceScenarioRunner.CompareRv(candidate, settings)
                    .Select(s => BalanceScenarioRunner.Run(candidate, s, config, cancel)).ToList();
                failures = RvViolations(candidate, reports, config);
                if (failures.Count > 0) continue;

                notes.Add("RV đạt giới hạn: mỗi món ≤ " + config.rvMaxNewRoutes + " hướng thắng mới và tỉ lệ sức mạnh trong ngưỡng (kiểm trên mẫu, không bảo đảm mọi đường).");
                return new BalanceSuggestResult { Level = candidate, Reports = reports, ReachedTarget = true, Note = string.Join("\n", notes) };
            }

            notes.Add("Không tìm được mức RV trong giới hạn — bản nháp giữ nguyên. Giảm mức hấp dẫn, kiểm RV bị khoá hoặc đánh dấu RV OP.");
            notes.AddRange(failures.Take(8));
            return new BalanceSuggestResult { Level = source.Clone(), Note = string.Join("\n", notes) };
        }

        // Vi phạm giới hạn RV từng món (không OP): hướng mới > rvMaxNewRoutes hoặc tỉ lệ sức mạnh vượt ngưỡng.
        public static List<string> RvViolations(BalanceLevel level, List<BalanceScenarioReport> reports, BalanceConfigSO config)
        {
            var failures = new List<string>();
            if (reports.Count == 0 || reports[0].Wins == 0)
            {
                failures.Add("Không có lượt thắng khi bỏ qua RV.");
                return failures;
            }

            var baseline = PhaseRouteKeys(reports[0]);

            foreach (var node in level.AllNodes)
            {
                var rv = node.Entities.FirstOrDefault(IsRvReward);
                if (rv == null || rv.RvAllowOp) continue;

                var only = reports.FirstOrDefault(r => r.Options.OnlyRvKey == node.Key);
                if (only == null) continue;

                int newRoutes = NewRoutes(only, baseline);
                if (newRoutes > config.rvMaxNewRoutes)
                    failures.Add($"{node.Key}: mở {newRoutes} hướng mới (tối đa {config.rvMaxNewRoutes}).");

                if (only.Rv.TryGetValue(node.Key, out var stats) && stats.Claims > 0
                    && (stats.MaxEnemyRatio > config.rvMaxEnemyRatio || stats.MaxTrivialFraction > config.rvMaxTrivialFraction))
                    failures.Add($"{node.Key}: Power / enemy mạnh nhất {stats.MaxEnemyRatio:F2}, enemy bị nghiền {stats.MaxTrivialFraction:P0} — vượt ngưỡng.");
            }

            return failures;
        }

        // Hướng mới RV mở = đường tới đích (hướng chính, theo phase) không có trong baseline.
        public static int NewRoutes(BalanceScenarioReport only, HashSet<string> baselineKeys)
        {
            var fresh = PhaseRouteKeys(only);
            fresh.ExceptWith(baselineKeys);
            return fresh.Count;
        }

        public static HashSet<string> PhaseRouteKeys(BalanceScenarioReport report)
        {
            var keys = new HashSet<string>();
            for (int p = 0; p < report.PhaseMainRoutes.Count; p++)
            {
                foreach (var route in report.PhaseMainRoutes[p])
                    keys.Add($"P{p + 1} {route.KeyWithoutRelics}");
            }

            return keys;
        }

        public static BalanceLevel Prettify(BalanceLevel source, BalanceConfigSO config)
        {
            var copy = source.Clone();
            foreach (var entity in copy.AllNodes.SelectMany(n => n.Entities))
            {
                if (!entity.IsNumeric || entity.Locked) continue;
                if (entity.Kind == BalanceEntityKind.Item && entity.ItemType == ItemType.Multiplier) continue;

                entity.Value = PrettyValue(entity.Value, config.prettifySignificantDigits, entity.IsRv, config.prettifyMultiple);
            }

            return copy;
        }

        // Giữ N chữ số có nghĩa và luôn là bội của `multiple` (dễ tính cho người chơi); số < multiple giữ nguyên.
        // roundDown (RV) để số làm đẹp không vượt mức đã kiểm.
        public static int PrettyValue(int value, int significantDigits, bool roundDown, int multiple)
        {
            if (value < 1) return 1;

            int step = Math.Max(1, multiple);
            if (value < step) return value;

            int digits = (int)Math.Floor(Math.Log10(value)) + 1;
            int drop = digits - Math.Max(1, significantDigits);
            double unit = Math.Max(step, drop > 0 ? Math.Pow(10, drop) : 1);
            unit = Math.Ceiling(unit / step) * step;

            double scaled = value / unit;
            double rounded = roundDown ? Math.Floor(scaled) : RelicMath.RoundHalfUp((float)scaled);
            return Math.Max(step, checked((int)(rounded * unit)));
        }

        // Làm đẹp nhưng không dưới `min` (sàn mốc: 2,223 → 2,230, không về 2,220).
        public static int PrettyAtLeast(int value, int min, BalanceConfigSO config)
        {
            int v = Round(Math.Max(value, min), config);
            while (v < min)
                v = checked(v + Unit(v, config));
            return v;
        }

        // Làm đẹp nhưng không vượt `max` (trần: 949 → 940), không dưới 1.
        public static int PrettyAtMost(int value, int max, BalanceConfigSO config)
        {
            int v = Round(Math.Max(1, Math.Min(value, max)), config);
            while (v > max && v > 1)
                v = Math.Max(1, v - Unit(v, config));
            return v;
        }

        // Bước làm tròn của PrettyValue tại giá trị v (số đã đẹp cộng / trừ 1 bước vẫn đẹp).
        private static int Unit(int v, BalanceConfigSO config)
        {
            int step = Math.Max(1, config.prettifyMultiple);
            if (v <= step) return 1;

            int digits = (int)Math.Floor(Math.Log10(v)) + 1;
            int drop = digits - Math.Max(1, config.prettifySignificantDigits);
            double unit = Math.Max(step, drop > 0 ? Math.Pow(10, drop) : 1);
            return (int)(Math.Ceiling(unit / step) * step);
        }

        internal static List<BalanceScenarioReport> Analyze(BalanceLevel level, BalanceSettings settings, BalanceConfigSO config, Func<float, bool> cancel, out BalanceScore score)
        {
            var reports = new List<BalanceScenarioReport> { BalanceScenarioRunner.Run(level, BalanceScenarioRunner.Baseline(settings), config, cancel) };
            var relicReports = BalanceScenarioRunner.RelicScenarios(level, settings, config)
                .Select(s => BalanceScenarioRunner.Run(level, s, config, cancel)).ToList();
            reports.AddRange(relicReports);
            score = BalanceDifficultyEvaluator.Evaluate(settings.difficulty, config, reports[0], relicReports, level.IsMultiPhase, settings.includeRelics,
                level.Phases.Select(p => p.Difficulty).ToList());
            return reports;
        }

        private static void ApplyEnemyRatio(BalanceLevel level, Dictionary<string, int> arrival, BalanceConfigSO config,
            BalanceDifficulty levelDifficulty, double offset, HashSet<string> notes)
        {
            foreach (var phase in level.Phases)
            {
                var targets = config.ForPhase(phase, levelDifficulty);
                double ratio = Math.Max(0.05, Math.Min(2.0, targets.enemyRatio + offset));
                double bossRatio = Math.Max(0.05, Math.Min(2.0, (targets.bossRatioMin + targets.bossRatioMax) / 2.0 + offset));

                foreach (var node in phase.Nodes.Values)
                {
                    var unlocked = node.Entities.Where(e => e.IsEnemy && !e.Locked).ToList();
                    if (unlocked.Count == 0) continue;

                    if (!arrival.TryGetValue(node.Key, out int power))
                    {
                        notes.Add($"{node.Key}: chưa lượt nào tới — giữ giá trị.");
                        continue;
                    }

                    bool isBoss = node.Has(BalanceEntityKind.Boss) || node.IsGoal(phase.LevelType);
                    int lockedSum = node.Entities.Where(e => e.IsEnemy && e.Locked).Sum(e => e.Value);
                    int target = Math.Max(unlocked.Count, AtLeastOne((isBoss ? bossRatio : ratio) * power) - lockedSum);
                    Split(unlocked, target);
                    foreach (var enemy in unlocked)
                        enemy.Value = Round(enemy.Value, config);
                }
            }
        }

        // Chia tổng đích theo tỉ lệ Current giữa các enemy chưa khoá; enemy cuối nhận phần dư.
        internal static void Split(List<BalanceEntity> enemies, int target)
        {
            double weight = enemies.Sum(e => Math.Max(1, e.Current));
            int assigned = 0;
            for (int i = 0; i < enemies.Count; i++)
            {
                int value = i == enemies.Count - 1
                    ? target - assigned
                    : AtLeastOne(target * Math.Max(1, enemies[i].Current) / weight);
                enemies[i].Value = Math.Max(1, value);
                assigned += enemies[i].Value;
            }
        }

        private static double TypicalItem(BalanceLevel level, BalanceNode rvNode, ItemType type, double arrival)
        {
            var values = level.Phases[rvNode.Phase].Nodes.Values
                .SelectMany(n => n.Entities)
                .Where(e => e.Kind == BalanceEntityKind.Item && !e.IsRv && e.ItemType == type)
                .Select(e => type == ItemType.Multiplier ? arrival * Math.Max(0, e.Value - 1) : e.Value)
                .OrderBy(v => v)
                .ToList();

            return values.Count == 0 ? 0 : values[values.Count / 2];
        }

        private static bool IsRvReward(BalanceEntity e) =>
            e.IsRv && e.Kind == BalanceEntityKind.Item && (e.ItemType == ItemType.Buff || e.ItemType == ItemType.Multiplier);

        // GD: mọi số tool sinh ra ≥ 10 chia hết cho prettifyMultiple (làm tròn gần nhất, không phải tròn xuống như RV).
        private static int Round(int value, BalanceConfigSO config) =>
            PrettyValue(value, config.prettifySignificantDigits, false, config.prettifyMultiple);

        private static int AtLeastOne(double value) => Math.Max(1, RelicMath.RoundHalfUp((float)value));
    }
}
