using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HeroTower.Editor.PowerBalancer
{
    // Thứ tự = ưu tiên khi xung đột (spec 2026-10-20 §7): bậc trên không bao giờ nhường bậc dưới.
    public enum BalanceConstraint { Lock, BaselineWin, Continuity, Ceiling, Pace, Difficulty, RelicRoutes, Target }

    public sealed class BalanceConflict
    {
        public BalanceConstraint Constraint;
        public string NodeKey;
        public string Message;

        public override string ToString() => string.IsNullOrEmpty(NodeKey) ? Message : $"{NodeKey}: {Message}";
    }

    // Sàn / trần của 1 node enemy trong lần Constrain gần nhất — báo cáo theo node dùng lại.
    public sealed class BalanceNodeBounds
    {
        public int Floor;
        public int SoftCap = int.MaxValue;
        public int HardCap = int.MaxValue;
        public string AnchorKey;
        public int AnchorValue;
        public string FloorRule;
        public string CapRule;
    }

    public static partial class BalanceProgression
    {
        // Kẹp enemy chưa Lock theo luật nối tiếp phase (§4), trần phase và nhịp (§5). Sửa tại chỗ.
        // Node không lượt baseline nào tới thì giữ nguyên (Chưa kiểm chứng). onlyPhase: chỉ sửa phase đó (Target đang cân).
        public static List<BalanceConflict> Constrain(BalanceLevel level, BalanceScenarioReport baseline, BalanceConfigSO config,
            BalanceDifficulty levelDifficulty, Dictionary<string, BalanceNodeBounds> bounds = null, int? onlyPhase = null)
        {
            var conflicts = new List<BalanceConflict>();
            for (int p = 0; p < level.Phases.Count; p++)
            {
                if (onlyPhase.HasValue && onlyPhase.Value != p) continue;
                ConstrainPhase(level, p, baseline, config, levelDifficulty, bounds, conflicts);
            }

            return conflicts;
        }

        // Tổng enemy của phase nếu mọi node chưa Lock ở sàn / ở trần (Lock và node chưa có bounds giữ giá trị hiện tại).
        // bounded = mọi node chưa Lock đều có trần (không có node chưa kiểm chứng / Boss tăng tự do) — chỉ khi đó max mới là giới hạn thật.
        public static (long min, long max, bool bounded) FeasibleEnemyTotals(BalancePhase phase, Dictionary<string, BalanceNodeBounds> bounds)
        {
            long min = 0, max = 0;
            bool bounded = true;
            foreach (var node in phase.Nodes.Values.Where(n => n.HasCombat))
            {
                int locked = node.Entities.Where(e => e.IsEnemy && e.Locked).Sum(e => e.Value);
                bool open = node.Entities.Exists(e => e.IsEnemy && !e.Locked);
                if (!open || bounds == null || !bounds.TryGetValue(node.Key, out var b))
                {
                    if (open) bounded = false;
                    min += node.TotalEnemyPower;
                    max += node.TotalEnemyPower;
                    continue;
                }

                int cap = Math.Min(b.SoftCap, b.HardCap);
                if (cap == int.MaxValue) bounded = false;
                min += Math.Max(locked, b.Floor);
                max += cap == int.MaxValue ? node.TotalEnemyPower : Math.Max(Math.Max(locked, b.Floor), cap);
            }

            return (min, max, bounded);
        }

        private static void ConstrainPhase(BalanceLevel level, int p, BalanceScenarioReport baseline, BalanceConfigSO config,
            BalanceDifficulty levelDifficulty, Dictionary<string, BalanceNodeBounds> bounds, List<BalanceConflict> conflicts)
        {
            var phase = level.Phases[p];
            var targets = config.ForPhase(phase, levelDifficulty);
            var ceiling = Ceiling(phase);

            string anchorId = p > 0 ? Anchor(level.Phases[p - 1]) : null;
            var anchorNode = anchorId != null ? level.Phases[p - 1].Nodes[anchorId] : null;
            var openings = anchorNode != null ? new HashSet<string>(OpeningEnemies(phase)) : new HashSet<string>();

            var distance = Distances(phase);
            var order = phase.Nodes.Values.Where(n => n.HasCombat && distance.ContainsKey(n.Id))
                .OrderBy(n => distance[n.Id]).ThenBy(n => n.Id, StringComparer.Ordinal).ToList();

            foreach (var node in order)
            {
                if (!baseline.MedianArrivalPower.TryGetValue(node.Key, out int arrival)) continue;

                // Trần cứng: miễn cho node trần / Boss / phase không có trần. Luật tăng đột ngột: chỉ miễn Boss / enemy đích (theo bossRatio).
                bool exempt = ceiling.Source == BalanceCeilingSource.None || IsCeilingExempt(phase, node, ceiling);
                bool spikeExempt = IsBossLike(phase, node);
                var b = new BalanceNodeBounds();

                // Bậc 3 — nối tiếp phase: mốc < enemy mở đầu.
                int continuity = 0;
                if (openings.Contains(node.Id))
                {
                    continuity = checked(anchorNode.TotalEnemyPower + 1);
                    b.AnchorKey = anchorNode.Key;
                    b.AnchorValue = anchorNode.TotalEnemyPower;
                }

                // Bậc 4 — enemy thường < trần phase.
                int hard = exempt ? int.MaxValue : Math.Max(1, ceiling.Value - 1);

                // Bậc 5 — nhịp: không tụt dưới paceDropRatio × enemy liền trước nhỏ nhất, không vượt (enemyRatio + margin) × Power lúc tới.
                var predecessors = Predecessors(phase, node.Id);
                int pace = predecessors.Count == 0 ? 0
                    : (int)Math.Ceiling(config.paceDropRatio * predecessors.Min(id => phase.Nodes[id].TotalEnemyPower));
                int soft = spikeExempt ? int.MaxValue
                    : Math.Max(1, Math.Min(arrival - 1, (int)Math.Floor((targets.enemyRatio + config.paceSpikeMargin) * arrival)));

                int current = node.TotalEnemyPower;
                int value = Math.Max(pace, Math.Min(current, soft));
                if (pace > Math.Min(soft, hard))
                    Add(conflicts, BalanceConstraint.Pace, node,
                        $"tụt nhịp không tránh được: sàn {N(pace)} (={config.paceDropRatio:0.##} × enemy liền trước) > trần {N(Math.Min(soft, hard))}.");
                value = Math.Min(value, hard);
                if (continuity > hard)
                    Add(conflicts, BalanceConstraint.Ceiling, node,
                        $"phải > mốc {N(b.AnchorValue)} ({b.AnchorKey}) nhưng trần phase là {N(ceiling.Value)} ({phase.Index}:{ceiling.NodeId}) — giữ luật nối tiếp.");
                value = Math.Max(value, continuity);
                if (continuity > 0 && continuity >= arrival)
                    Add(conflicts, BalanceConstraint.Continuity, node,
                        $"phải > mốc {N(b.AnchorValue)} ({b.AnchorKey}) nhưng Power lúc tới chỉ {N(arrival)} — không đánh nổi.");

                int floor = Math.Max(continuity, Math.Min(pace, hard));
                int cap = Math.Max(floor, Math.Min(soft, hard));
                b.Floor = floor;
                b.SoftCap = soft;
                b.HardCap = hard;
                b.FloorRule = continuity >= pace && continuity > 0 ? "Continuity" : pace > 0 ? "Pace" : null;
                b.CapRule = hard <= soft ? (hard == int.MaxValue ? null : "Ceiling") : "Pace";
                if (bounds != null)
                    bounds[node.Key] = b;

                if (current >= floor && current <= cap) continue;

                var unlocked = node.Entities.Where(e => e.IsEnemy && !e.Locked).ToList();
                if (unlocked.Count == 0)
                {
                    LockConflicts(conflicts, node, current, continuity, hard, pace, soft, b, ceiling);
                    continue;
                }

                bool continuityFloor = continuity > 0 && continuity >= floor;
                if (!Write(node, unlocked, value, floor, cap, continuityFloor, config))
                    Add(conflicts, continuityFloor ? BalanceConstraint.Ceiling : BalanceConstraint.Pace, node,
                        $"làm tròn bội {config.prettifyMultiple} không giữ được khoảng [{N(floor)}, {N(cap)}] — giữ {(continuityFloor ? "sàn mốc" : "trần")}, đặt {N(node.TotalEnemyPower)}.");
            }
        }

        // Boss / enemy ở node đích đi theo bossRatio — không áp luật tăng đột ngột.
        private static bool IsBossLike(BalancePhase phase, BalanceNode node) => node.Has(BalanceEntityKind.Boss) || node.IsGoal(phase.LevelType);

        // Số đẹp (bội prettifyMultiple) nằm trong [floor, cap], thử thêm dần chữ số có nghĩa. null = không có.
        public static int? FitPretty(int value, int floor, int cap, BalanceConfigSO config)
        {
            if (floor > cap || cap < 1) return null;

            int step = Math.Max(1, config.prettifyMultiple);
            int target = Math.Max(floor, Math.Min(cap, value));
            for (int digits = Math.Max(1, config.prettifySignificantDigits); digits <= 9; digits++)
            {
                int magnitude = target < 1 ? 1 : (int)Math.Floor(Math.Log10(target)) + 1;
                int unit = target < step ? 1 : (int)(Math.Ceiling(Math.Max(step, Math.Pow(10, Math.Max(0, magnitude - digits))) / step) * step);
                int v = BalanceSuggester.PrettyValue(target, digits, false, step);
                if (v < floor) v = (int)(Math.Ceiling((double)floor / unit) * unit);
                if (v > cap) v = (int)(Math.Floor((double)cap / unit) * unit);
                if (v >= floor && v <= cap && v >= 1) return v;
                // Đã tới bước nhỏ nhất (bội prettifyMultiple) mà vẫn không vừa → không có số đẹp nào.
                if (unit <= step) break;
            }

            return null;
        }

        // Kiểm lại số cuối cùng (review): sàn / trần tính với Power lúc tới của lần mô phỏng mới nhất; vi phạm = ràng buộc bị nhường.
        public static List<BalanceConflict> Validate(BalanceLevel level, BalanceScenarioReport baseline, BalanceConfigSO config, BalanceDifficulty levelDifficulty)
        {
            var bounds = new Dictionary<string, BalanceNodeBounds>();
            var conflicts = Constrain(level.Clone(), baseline, config, levelDifficulty, bounds)
                .Where(c => c.Message.Contains("bị Lock") || c.Message.Contains("không tránh được") || c.Message.Contains("không đánh nổi"))
                .ToList();

            foreach (var pair in bounds)
            {
                var node = level.FindNode(pair.Key);
                if (node == null || node.Entities.All(e => !e.IsEnemy || e.Locked)) continue;

                var b = pair.Value;
                int value = node.TotalEnemyPower;
                if (value < b.Floor)
                    Add(conflicts, b.FloorRule == "Continuity" ? BalanceConstraint.Continuity : BalanceConstraint.Pace, node,
                        b.FloorRule == "Continuity"
                            ? $"{N(value)} ≤ mốc {N(b.AnchorValue)} ({b.AnchorKey}) sau mô phỏng."
                            : $"{N(value)} < sàn nhịp {N(b.Floor)} sau mô phỏng.");
                else if (value > b.HardCap)
                    Add(conflicts, BalanceConstraint.Ceiling, node, $"{N(value)} ≥ trần phase sau mô phỏng.");
                else if (value > b.SoftCap)
                    Add(conflicts, BalanceConstraint.Pace, node, $"tăng đột ngột: {N(value)} > {N(b.SoftCap)} (Power lúc tới mới) sau mô phỏng.");
            }

            return conflicts;
        }

        // Gộp, bỏ trùng theo node + nội dung.
        public static List<BalanceConflict> Merge(IEnumerable<BalanceConflict> a, IEnumerable<BalanceConflict> b) =>
            a.Concat(b).GroupBy(c => c.ToString()).Select(g => g.First()).ToList();

        // Chia lại tổng mới cho enemy chưa Lock (theo tỉ lệ cũ), làm đẹp, rồi giữ tổng trong [floor, cap].
        // Khung hẹp thì thêm chữ số có nghĩa (FitPretty); vẫn không vừa thì giữ bên có bậc ưu tiên cao hơn
        // (sàn mốc — bậc 3 — thắng trần; sàn nhịp — bậc 5 — thua trần) và trả false.
        private static bool Write(BalanceNode node, List<BalanceEntity> unlocked, int value, int floor, int cap, bool keepFloor, BalanceConfigSO config)
        {
            int locked = node.Entities.Where(e => e.IsEnemy && e.Locked).Sum(e => e.Value);
            BalanceSuggester.Split(unlocked, Math.Max(unlocked.Count, value - locked));
            foreach (var enemy in unlocked)
                enemy.Value = BalanceSuggester.PrettyAtLeast(enemy.Value, 1, config);

            int total = node.TotalEnemyPower;
            if (total >= floor && total <= cap) return true;

            var last = unlocked[unlocked.Count - 1];
            int others = total - last.Value;
            int want = Math.Max(floor, Math.Min(cap, value)) - others;
            var fit = FitPretty(want, Math.Max(1, floor - others), cap - others, config);
            if (fit.HasValue)
            {
                last.Value = fit.Value;
                return true;
            }

            if (keepFloor || cap - others < 1)
            {
                int need = Math.Max(1, floor - others);
                last.Value = BalanceSuggester.PrettyAtLeast(need, need, config);
            }
            else
            {
                last.Value = BalanceSuggester.PrettyAtMost(cap - others, cap - others, config);
            }

            return false;
        }

        private static void LockConflicts(List<BalanceConflict> conflicts, BalanceNode node, int current, int continuity, int hard, int pace, int soft,
            BalanceNodeBounds b, BalanceCeiling ceiling)
        {
            if (current < continuity)
                Add(conflicts, BalanceConstraint.Continuity, node, $"bị Lock = {N(current)} ≤ mốc {N(b.AnchorValue)} ({b.AnchorKey}) — không đổi được.");
            if (current > hard)
                Add(conflicts, BalanceConstraint.Ceiling, node, $"bị Lock = {N(current)} ≥ trần phase {N(ceiling.Value)} ({node.Phase}:{ceiling.NodeId}) — không đổi được.");
            if (current < pace || current > soft)
                Add(conflicts, BalanceConstraint.Pace, node, $"bị Lock = {N(current)} ngoài nhịp [{N(pace)}, {N(soft)}] — không đổi được.");
        }

        // Bậc ưu tiên cao nhất bị vi phạm (giá trị enum); không vi phạm gì = Target + 1. Lớn hơn = tốt hơn.
        internal static int Rank(BalanceScenarioReport baseline, IReadOnlyList<BalanceConflict> conflicts)
        {
            if (baseline.Wins == 0) return (int)BalanceConstraint.BaselineWin;
            return conflicts.Count == 0 ? (int)BalanceConstraint.Target + 1 : conflicts.Min(c => (int)c.Constraint);
        }

        // Message cho GD: "CHƯA ĐẠT — bị nhường: ..." mỗi ràng buộc một dòng, theo thứ tự ưu tiên.
        public static string DescribeConflicts(IEnumerable<BalanceConflict> conflicts)
        {
            var lines = conflicts.OrderBy(c => c.Constraint).Select(c => "   " + c).Distinct().ToList();
            return lines.Count == 0 ? "" : "CHƯA ĐẠT — bị nhường:\n" + string.Join("\n", lines);
        }

        private static void Add(List<BalanceConflict> conflicts, BalanceConstraint constraint, BalanceNode node, string message) =>
            conflicts.Add(new BalanceConflict { Constraint = constraint, NodeKey = node.Key, Message = message });

        internal static string N(long value) => value.ToString("N0", CultureInfo.InvariantCulture);
    }
}
