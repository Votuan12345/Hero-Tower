using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HeroTower.Relic;
using HeroTower.Shared;

namespace HeroTower.Editor.PowerBalancer
{
    public enum BalanceTargetMode { None, Level, PerPhase }

    // Target Power (spec 2026-10-19): cả level (chia theo tỉ lệ, phase sau bù lệch) hoặc từng phase.
    public sealed class BalanceTargetInput
    {
        public BalanceTargetMode Mode;
        public long LevelTarget;
        public List<long> PhaseTargets = new();
        // Chế độ Level: tỉ lệ chia cho từng phase, không cần cộng đủ 1.
        public List<double> Shares = new();
    }

    public sealed class BalancePhaseTargetResult
    {
        public int Phase;
        public long Target;
        public long Achieved;
        public bool Passed;
        public string Reason;
        // Node không lượt baseline nào tới — giá trị nhân theo tỉ lệ Power vào phase.
        public List<string> UnreachedNodes = new();
        // Ràng buộc bị nhường ở phase này (spec 2026-10-20 §7), gồm cả Target khi xung đột với sàn / trần.
        public List<BalanceConflict> Conflicts = new();
    }

    public sealed class BalanceTargetResult
    {
        public BalanceLevel Level;
        public BalanceTargetMode Mode;
        public long LevelTarget;
        public long LevelAchieved;
        public bool Passed;
        public List<BalancePhaseTargetResult> Phases = new();
        public BalanceScore Score;
        public List<BalanceScenarioReport> Reports = new();
        public string Note = "";
        public List<BalanceConflict> Conflicts = new();
    }

    public static class BalanceTargetPower
    {
        // Spec §4: Enemy / Boss, Buff không RV, Ambush. DeBuff, Multiplier, RV… không tính (vẫn mô phỏng).
        public static bool Counts(BalanceEntity e) =>
            e.IsEnemy
            || e.Kind == BalanceEntityKind.Ambush
            || e.Kind == BalanceEntityKind.Item && e.ItemType == ItemType.Buff && !e.IsRv;

        // Tổng giá trị trên map của phase — mọi node thật, kể cả Lock và node không tới được.
        public static long MapTotal(BalancePhase phase)
        {
            long total = 0;
            foreach (var node in phase.Nodes.Values)
            {
                foreach (var entity in node.Entities)
                {
                    if (Counts(entity))
                        total = checked(total + (entity.Kind == BalanceEntityKind.Ambush ? entity.AmbushPower : entity.Value));
                }
            }

            return total;
        }

        // Tỉ lệ tổng map hiện tại của từng phase; cả level đang 0 thì chia đều.
        public static List<double> CurrentShares(BalanceLevel level)
        {
            var totals = level.Phases.Select(MapTotal).ToList();
            double sum = totals.Sum(t => (double)t);
            return sum <= 0
                ? totals.Select(_ => 1.0 / totals.Count).ToList()
                : totals.Select(t => t / sum).ToList();
        }

        // Chia total theo tỉ lệ (chuẩn hoá). Phase share ≤ 0 nhận phần đều 1/n, các phase còn lại chia phần dư theo tỉ lệ.
        // Phần lẻ do làm tròn dồn vào phase cuối → tổng các phần luôn = total.
        public static List<long> Split(long total, IReadOnlyList<double> shares)
        {
            int n = shares.Count;
            var result = new List<long>(n);
            if (n == 0) return result;

            var weights = new double[n];
            int empty = shares.Count(s => s <= 0);
            double positive = shares.Where(s => s > 0).Sum();
            double rest = empty == n ? 0 : 1.0 - (double)empty / n;
            for (int i = 0; i < n; i++)
                weights[i] = shares[i] <= 0 ? 1.0 / n : rest * shares[i] / positive;

            long assigned = 0;
            for (int i = 0; i < n; i++)
            {
                long part = i == n - 1 ? total - assigned : (long)Math.Floor(total * weights[i]);
                result.Add(part);
                assigned += part;
            }

            return result;
        }

        // ─── Suggest theo Target (spec §5) ───────────────────────────────────

        private sealed class Attempt
        {
            public BalanceLevel Level;
            public List<BalanceRunResult> Runs;
            public BalanceScenarioReport Report;
        }

        // Cân lần lượt phase 1 → n: chỉnh hệ số Buff (rồi tới độ lệch enemy trong ±band) tới khi tổng map nằm trong sai số.
        // Nhận 1 vòng khi baseline còn qua được phase đang cân; phase cuối qua được = thắng → bản trả về luôn thắng được.
        public static BalanceTargetResult Suggest(BalanceLevel source, BalanceTargetInput input, BalanceSettings settings, BalanceConfigSO config, Func<float, bool> cancel)
        {
            var scenario = BalanceScenarioRunner.Baseline(settings);
            int count = source.Phases.Count;
            var targets = input.Mode == BalanceTargetMode.PerPhase
                ? Enumerable.Range(0, count).Select(i => i < input.PhaseTargets.Count ? input.PhaseTargets[i] : 0).ToList()
                : Split(input.LevelTarget, Shares(input, count));

            var current = Run(source.Clone(), scenario, config, cancel);
            var oldIn = Enumerable.Range(0, count).Select(p => PowerIn(current.Runs, p, source.StartPower)).ToList();
            var result = new BalanceTargetResult { Mode = input.Mode, LevelTarget = input.LevelTarget };

            for (int p = 0; p < count; p++)
            {
                bool noneLeft = false;
                if (input.Mode == BalanceTargetMode.Level && p > 0)
                {
                    long remaining = input.LevelTarget - result.Phases.Sum(r => r.Achieved);
                    noneLeft = remaining <= 0;
                    var rest = Split(Math.Max(0, remaining), Shares(input, count).Skip(p).ToList());
                    for (int i = p; i < count; i++)
                        targets[i] = rest[i - p];
                }

                var (next, phaseResult) = TunePhase(current, p, targets[p], oldIn[p], scenario, config, settings, cancel);
                if (noneLeft)
                    phaseResult.Reason = "Target còn lại ≤ 0 (phase trước đã vượt) — giữ mức nhỏ nhất. " + phaseResult.Reason;
                result.Phases.Add(phaseResult);
                result.Conflicts.AddRange(phaseResult.Conflicts);
                current = next;
            }

            result.Level = current.Level;

            // Spec 2026-10-20 §7 (GD chốt): Target cũng chạy tường relic; tường đổi tổng map → tính lại kết quả Target.
            var wall = BalanceRelicWall.Raise(result.Level, settings, config, cancel);
            if (wall.WallNodes.Count > 0)
            {
                result.Note = "Tường relic: " + string.Join(", ", wall.WallNodes) + " — tổng map tính lại sau khi nâng.";
                ApplyWall(result, wall.Level, wall.WallNodes, config);
            }

            result.Conflicts.AddRange(wall.Conflicts);
            result.Reports = BalanceSuggester.Analyze(result.Level, settings, config, cancel, out result.Score);

            // Kiểm lại trên số cuối với Power lúc tới mới (review): vi phạm còn lại = bị nhường → phase đó Chưa.
            foreach (var conflict in BalanceProgression.Validate(result.Level, result.Reports[0], config, settings.difficulty))
            {
                int phase = int.TryParse(conflict.NodeKey?.Split(':')[0], out int index) ? index : -1;
                if (phase < 0 || phase >= result.Phases.Count) continue;
                if (result.Phases[phase].Conflicts.Exists(c => c.ToString() == conflict.ToString())) continue;

                result.Phases[phase].Conflicts.Add(conflict);
                result.Phases[phase].Passed = false;
                result.Conflicts.Add(conflict);
            }

            result.LevelAchieved = result.Phases.Sum(r => r.Achieved);
            result.Passed = (input.Mode == BalanceTargetMode.Level
                ? Within(result.LevelAchieved, input.LevelTarget, config.targetTolerance)
                : result.Phases.All(r => r.Passed)) && result.Conflicts.Count == 0;

            // Spec §2: không bao giờ trả bản baseline không thắng (vd phase sau không qua được vì phase trước đã giảm).
            if (result.Reports[0].Wins == 0)
            {
                result.Passed = false;
                result.Note = "Bộ số đề xuất không thắng được ở baseline (phase sau không qua được với Power mới) — giữ nguyên bản nháp. "
                    + "Nới Target của phase không đạt hoặc bỏ Lock.";
                result.Level = source.Clone();
                result.Reports = BalanceSuggester.Analyze(result.Level, settings, config, cancel, out result.Score);
            }

            return result;
        }

        private static (Attempt, BalancePhaseTargetResult) TunePhase(Attempt start, int p, long target, int oldIn, BalanceScenario scenario,
            BalanceConfigSO config, BalanceSettings settings, Func<float, bool> cancel)
        {
            var phaseResult = new BalancePhaseTargetResult { Phase = p + 1, Target = target };
            var phase = start.Level.Phases[p];
            var targets = config.ForPhase(phase, settings.difficulty);
            int newIn = PowerIn(start.Runs, p, start.Level.StartPower);
            double inScale = oldIn > 0 ? (double)newIn / oldIn : 1;
            bool hasBuff = phase.Nodes.Values.SelectMany(n => n.Entities).Any(e => IsTunableBuff(e));

            double scale = 1, offset = 0;
            Attempt best = null;
            List<string> bestUnreached = null;
            List<BalanceConflict> bestConflicts = new();
            Dictionary<string, BalanceNodeBounds> bestBounds = null;
            int bestRank = -1;
            long? nearestLosing = null;
            long bestTotal = 0, minTotal = long.MaxValue, maxTotal = long.MinValue;
            var current = start;

            for (int i = 0; i < Math.Max(1, config.targetIterations); i++)
            {
                var unreached = new List<string>();
                var bounds = new Dictionary<string, BalanceNodeBounds>();
                List<BalanceConflict> conflicts;
                Attempt attempt;
                long total;
                try
                {
                    var candidate = current.Level.Clone();
                    SetPhase(candidate.Phases[p], start.Level.Phases[p], current.Report.MedianArrivalPower, targets, scale, offset, inScale, config, unreached);
                    // Spec 2026-10-20 §7: sàn / trần tiến trình đứng trên Target — kẹp sau bước chỉnh tỉ lệ.
                    conflicts = BalanceProgression.Constrain(candidate, current.Report, config, settings.difficulty, bounds, p);
                    total = MapTotal(candidate.Phases[p]);
                    attempt = Run(candidate, scenario, config, cancel);
                }
                catch (OverflowException)
                {
                    break;
                }

                bool accepted = attempt.Report.PhaseCompletions.Count > p && attempt.Report.PhaseCompletions[p] > 0;
                if (accepted)
                {
                    minTotal = Math.Min(minTotal, total);
                    maxTotal = Math.Max(maxTotal, total);
                    int rank = BalanceProgression.Rank(attempt.Report, conflicts);
                    if (rank == (int)BalanceConstraint.BaselineWin && (nearestLosing == null || Math.Abs(total - target) < Math.Abs(nearestLosing.Value - target)))
                        nearestLosing = total;
                    if (best == null || BetterAttempt(rank, total, bestRank, bestTotal, target))
                    {
                        best = attempt;
                        bestRank = rank;
                        bestTotal = total;
                        bestUnreached = unreached;
                        bestConflicts = conflicts;
                        bestBounds = bounds;
                    }

                    if (Within(total, target, config.targetTolerance) && conflicts.Count == 0) break;
                }

                (scale, offset) = NextStep(scale, offset, total, target, accepted, hasBuff, config);

                // Luôn đi tiếp từ bản vừa thử: node sau enemy chỉ lộ ra khi enemy trước đã được cân.
                current = attempt;
            }

            if (best == null)
            {
                phaseResult.Achieved = MapTotal(start.Level.Phases[p]);
                phaseResult.Reason = $"Không tìm được bộ số qua được phase {p + 1} — kiểm tra node Lock / mechanic. Giữ nguyên phase này.";
                return (start, phaseResult);
            }

            phaseResult.Achieved = bestTotal;
            phaseResult.UnreachedNodes = bestUnreached;
            phaseResult.Conflicts.AddRange(bestConflicts);
            bool within = Within(bestTotal, target, config.targetTolerance);
            if (!within)
            {
                string conflict = ProgressionMiss(best.Level, p, target, bestBounds);
                // Bản gần Target hơn làm baseline thua (phase sau không qua được) → nhường cho "baseline thắng", không phải chưa hội tụ.
                if (conflict == null && bestRank > (int)BalanceConstraint.BaselineWin && nearestLosing.HasValue
                    && Math.Abs(nearestLosing.Value - target) < Math.Abs(bestTotal - target))
                    conflict = $"Tổng {N(nearestLosing.Value)} (gần Target {N(target)} hơn) làm baseline thua ở phase sau — giữ bản thắng {N(bestTotal)}.";
                phaseResult.Reason = conflict ?? MissReason(bestTotal, target, minTotal, maxTotal, newIn);
                if (conflict != null)
                    phaseResult.Conflicts.Add(new BalanceConflict { Constraint = BalanceConstraint.Target, Message = $"P{p + 1}: {conflict}" });
            }

            phaseResult.Passed = within && phaseResult.Conflicts.Count == 0;

            return (best, phaseResult);
        }

        // Bản tốt hơn theo bậc ưu tiên (Rank, như SuggestEnemies); cùng bậc thì tổng gần Target hơn.
        internal static bool BetterAttempt(int rank, long total, int bestRank, long bestTotal, long target) =>
            rank > bestRank || rank == bestRank && Math.Abs(total - target) < Math.Abs(bestTotal - target);

        // Tường relic đổi tổng map → tính lại kết quả từng phase. Phase bị đẩy khỏi sai số = nhường cho tường (RelicRoutes > Target).
        internal static void ApplyWall(BalanceTargetResult result, BalanceLevel walled, IReadOnlyList<string> wallNodes, BalanceConfigSO config)
        {
            result.Level = walled;
            for (int p = 0; p < result.Phases.Count; p++)
            {
                var phaseResult = result.Phases[p];
                long before = phaseResult.Achieved;
                long after = MapTotal(walled.Phases[p]);
                phaseResult.Achieved = after;
                bool within = Within(after, phaseResult.Target, config.targetTolerance);
                if (after != before && !within)
                {
                    var nodes = wallNodes.Where(k => k.StartsWith(p + ":", StringComparison.Ordinal)).ToList();
                    string wall = $"Ngoài sai số vì nhường cho tường relic ({string.Join(", ", nodes)}): tổng map {N(before)} → {N(after)}.";
                    phaseResult.Reason = Within(before, phaseResult.Target, config.targetTolerance) || string.IsNullOrEmpty(phaseResult.Reason)
                        ? wall
                        : wall + " Trước tường: " + phaseResult.Reason;
                }

                phaseResult.Passed = within && phaseResult.Conflicts.Count == 0;
            }
        }

        // Target nằm ngoài khoảng tổng enemy khả thi theo sàn / trần tiến trình → xung đột (không phải "chưa hội tụ").
        private static string ProgressionMiss(BalanceLevel level, int p, long target, Dictionary<string, BalanceNodeBounds> bounds)
        {
            if (bounds == null || bounds.Count == 0) return null;

            var phase = level.Phases[p];
            var (min, max, bounded) = BalanceProgression.FeasibleEnemyTotals(phase, bounds);
            if (target < min)
            {
                var anchor = bounds.Values.FirstOrDefault(b => b.FloorRule == "Continuity");
                return anchor != null
                    ? $"Target {N(target)} < tổng tối thiểu {N(min)} để enemy mở đầu P{p + 1} > mốc {N(anchor.AnchorValue)} ({anchor.AnchorKey}) và giữ nhịp — giữ luật tiến trình."
                    : $"Target {N(target)} < tổng tối thiểu {N(min)} để giữ nhịp (không tụt dưới {N(min)}) — giữ luật tiến trình.";
            }

            long withItems = max + MapTotal(phase) - phase.Nodes.Values.Sum(n => (long)n.TotalEnemyPower);
            if (bounded && target > withItems)
                return $"Target {N(target)} > tổng tối đa {N(withItems)} khi enemy chạm trần phase / luật tăng đột ngột — giữ luật tiến trình.";

            return null;
        }

        // Hãm bằng căn bậc hai để không dao động; Buff chạm biên (hoặc phase không có Buff) mới lệch enemy.
        // Vòng không qua được phase → hạ enemy cho dễ qua.
        public static (double scale, double offset) NextStep(double scale, double offset, long total, long target, bool accepted, bool hasBuff, BalanceConfigSO config)
        {
            double wanted = total <= 0 ? 2 : Math.Sqrt(Math.Max(0, (double)target) / total);
            // Đã về biên dưới (vd 0) mà cần tăng → khởi động lại từ số dương nhỏ (nhân 0 mãi vẫn là 0).
            if (wanted > 1 && scale - config.targetBuffScaleMin < 0.05)
                scale = config.targetBuffScaleMin + 0.1;
            double nextScale = Math.Max(config.targetBuffScaleMin, Math.Min(config.targetBuffScaleMax, scale * wanted));
            // Nhân dần không bao giờ chạm đúng biên dưới (vd 0) → sát biên thì gán bằng biên.
            if (nextScale - config.targetBuffScaleMin < 0.05)
                nextScale = config.targetBuffScaleMin;
            bool atBound = nextScale <= config.targetBuffScaleMin || nextScale >= config.targetBuffScaleMax;
            if (accepted && hasBuff && !atBound)
                return (nextScale, offset);

            int direction = !accepted ? -1 : Math.Sign(target - total);
            double nextOffset = Math.Max(-config.targetEnemyRatioBand, Math.Min(config.targetEnemyRatioBand, offset + config.enemyRatioStep * direction));
            return (accepted && hasBuff ? nextScale : scale, nextOffset);
        }

        // Lý do không đạt: Target nằm giữa tổng nhỏ nhất / lớn nhất đã thấy = chưa hội tụ; ngoài khoảng = giới hạn của luật cân bằng.
        public static string MissReason(long best, long target, long minTotal, long maxTotal, int powerIn)
        {
            if (minTotal <= target && target <= maxTotal)
                return $"Chưa hội tụ trong số vòng cho phép (đã thử từ {N(minTotal)} tới {N(maxTotal)}) — giữ bản gần nhất. Tăng targetIterations hoặc targetTolerance.";

            return best > target
                ? $"Tổng tối thiểu đạt được {N(minTotal)} > Target {N(target)} — Power vào phase quá lớn ({N(powerIn)}) so với số node cộng dồn. Giảm Target phase trước, Start Power, hoặc nới targetEnemyRatioBand."
                : $"Tổng tối đa đạt được {N(maxTotal)} < Target {N(target)} — Power vào phase quá nhỏ ({N(powerIn)}). Tăng Target phase trước, Start Power, hoặc nới targetBuffScaleMax.";
        }

        // Đặt lại node chưa Lock của phase theo Power lúc tới. Node không lượt nào tới: giá trị lúc bắt đầu cân × tỉ lệ Power vào phase.
        private static void SetPhase(BalancePhase phase, BalancePhase original, Dictionary<string, int> arrival, BalanceConfigSO.DifficultyTargets targets,
            double scale, double offset, double inScale, BalanceConfigSO config, List<string> unreached)
        {
            double enemyRatio = Clamp(targets.enemyRatio + offset);
            double bossRatio = Clamp((targets.bossRatioMin + targets.bossRatioMax) / 2.0 + offset);

            foreach (var node in phase.Nodes.Values)
            {
                if (!arrival.TryGetValue(node.Key, out int power))
                {
                    var before = original.Nodes[node.Id].Entities;
                    bool touched = false;
                    for (int e = 0; e < node.Entities.Count; e++)
                    {
                        var entity = node.Entities[e];
                        if (!entity.IsNumeric || entity.Locked || entity.IsRv || entity.ItemType == ItemType.Multiplier && entity.Kind == BalanceEntityKind.Item) continue;
                        entity.Value = Pretty(before[e].Value * inScale, config);
                        touched = true;
                    }

                    if (touched)
                        unreached.Add(node.Id);
                    continue;
                }

                foreach (var item in node.Entities.Where(e => e.Kind == BalanceEntityKind.Item && !e.IsRv && !e.Locked))
                {
                    if (item.ItemType == ItemType.Multiplier)
                        item.Value = Math.Max(targets.multiplierMin, Math.Min(targets.multiplierMax, item.Value));
                    else if (item.ItemType == ItemType.Buff)
                        item.Value = Pretty(targets.buffRatio * scale * power, config);
                    else if (item.ItemType == ItemType.DeBuff)
                        item.Value = Pretty(targets.debuffRatio * power, config);
                }

                var unlocked = node.Entities.Where(e => e.IsEnemy && !e.Locked).ToList();
                if (unlocked.Count == 0) continue;

                bool isBoss = node.Has(BalanceEntityKind.Boss) || node.IsGoal(phase.LevelType);
                int lockedSum = node.Entities.Where(e => e.IsEnemy && e.Locked).Sum(e => e.Value);
                int total = Math.Max(unlocked.Count, Pretty((isBoss ? bossRatio : enemyRatio) * power, config) - lockedSum);
                BalanceSuggester.Split(unlocked, total);
                foreach (var enemy in unlocked)
                    enemy.Value = Pretty(enemy.Value, config);
            }
        }

        private static bool IsTunableBuff(BalanceEntity e) => e.Kind == BalanceEntityKind.Item && e.ItemType == ItemType.Buff && !e.IsRv && !e.Locked;

        private static Attempt Run(BalanceLevel level, BalanceScenario scenario, BalanceConfigSO config, Func<float, bool> cancel)
        {
            var runs = BalanceScenarioRunner.RunAll(level, scenario, config, cancel);
            return new Attempt { Level = level, Runs = runs, Report = BalanceScenarioRunner.Summarize(scenario, runs, config) };
        }

        // Power vào phase p: trung vị Power cuối phase p-1 của các lượt qua được phase đó; phase 1 = Start Power.
        private static int PowerIn(List<BalanceRunResult> runs, int p, int startPower)
        {
            if (p == 0) return startPower;

            var values = runs.Where(r => r.PhaseEndPower.Count >= p).Select(r => r.PhaseEndPower[p - 1]).OrderBy(v => v).ToList();
            return values.Count == 0 ? startPower : values[(values.Count - 1) / 2];
        }

        private static List<double> Shares(BalanceTargetInput input, int count) =>
            Enumerable.Range(0, count).Select(i => i < input.Shares.Count ? input.Shares[i] : 0).ToList();

        private static int Pretty(double value, BalanceConfigSO config) =>
            BalanceSuggester.PrettyValue(Math.Max(1, RelicMath.RoundHalfUp((float)value)), config.prettifySignificantDigits, false, config.prettifyMultiple);

        private static double Clamp(double ratio) => Math.Max(0.05, Math.Min(2.0, ratio));

        private static bool Within(long value, long target, float tolerance) => Math.Abs(value - target) <= tolerance * Math.Max(0, target);

        private static string N(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

        // Message cho window (spec §7).
        public static string Describe(BalanceTargetResult r)
        {
            var lines = new List<string>();
            if (!string.IsNullOrEmpty(r.Note))
                lines.Add(r.Note);
            if (r.Mode == BalanceTargetMode.Level)
                lines.Add($"Cả level: {Line(r.LevelAchieved, r.LevelTarget, r.Passed)}");

            foreach (var phase in r.Phases)
            {
                lines.Add($"P{phase.Phase}: {Line(phase.Achieved, phase.Target, phase.Passed)}");
                if (!string.IsNullOrEmpty(phase.Reason))
                    lines.Add("   " + phase.Reason);
                if (phase.UnreachedNodes.Count > 0)
                    lines.Add($"   Node không lượt nào tới (nhân theo Power vào phase): {string.Join(", ", phase.UnreachedNodes)}");
            }

            var yielded = r.Conflicts.Where(c => c.Constraint != BalanceConstraint.Target).ToList();
            if (yielded.Count > 0)
                lines.Add(BalanceProgression.DescribeConflicts(yielded));

            if (r.Score != null)
                lines.Add(r.Score.Passed ? "Độ khó: Đạt mục tiêu." : "Độ khó: Chưa đạt mục tiêu — xem Tổng quan sau Analyze.");
            return string.Join("\n", lines);
        }

        private static string Line(long achieved, long target, bool passed)
        {
            string deviation = target > 0 ? $" ({(achieved >= target ? "+" : "−")}{Math.Abs(achieved - target) * 100.0 / target:0.0}%)" : "";
            return $"{N(achieved)} / {N(target)}{deviation} — {(passed ? "Đạt" : "Chưa")}";
        }
    }
}
