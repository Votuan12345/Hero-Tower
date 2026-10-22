using System.Collections.Generic;
using System.Linq;

namespace HeroTower.Editor.PowerBalancer
{
    public enum BalanceCeilingSource { None, GoalEnemy, StrongestMandatory }

    public sealed class BalanceCeiling
    {
        public string NodeId;
        public int Value;
        public BalanceCeilingSource Source;
    }

    // Nhịp sức mạnh theo tiến trình (spec 2026-10-20). Mọi khái niệm tính trên graph tĩnh của phase:
    // Neighbors, Teleport, Door / Fog mở theo điểm cố định Lever — không dùng tên node hay thứ tự danh sách.
    public static partial class BalanceProgression
    {
        // Node enemy chắn mọi đường từ Start tới đích phase, xếp từ Start tới đích. Đích không tới được → rỗng.
        public static List<string> MandatoryEnemyNodes(BalancePhase phase)
        {
            var result = new List<string>();
            var reachable = BalancePhaseState.StaticReachable(phase);
            var goals = phase.Nodes.Values.Where(n => n.IsGoal(phase.LevelType) && reachable.Contains(n.Id)).Select(n => n.Id).ToList();
            if (goals.Count == 0) return result;

            foreach (var node in phase.Nodes.Values)
            {
                if (!node.HasCombat || !reachable.Contains(node.Id)) continue;

                var without = BalancePhaseState.StaticReachable(phase, new HashSet<string> { node.Id });
                if (!goals.Any(without.Contains))
                    result.Add(node.Id);
            }

            // Node bắt buộc trước luôn chắn node bắt buộc sau → khoảng cách từ Start tăng dần.
            var distance = Distances(phase);
            return result.OrderBy(id => distance.TryGetValue(id, out int d) ? d : int.MaxValue).ThenBy(id => id, System.StringComparer.Ordinal).ToList();
        }

        // Mốc cuối của phase: node bắt buộc gần đích nhất (thường là Boss / enemy đích). null = không có mốc.
        public static string Anchor(BalancePhase phase) => MandatoryEnemyNodes(phase).LastOrDefault();

        // Lớp enemy đầu tiên của mỗi nhánh: tới được từ Start mà không đi qua node enemy khác.
        public static List<string> OpeningEnemies(BalancePhase phase)
        {
            BalancePhaseState.StaticReachable(phase, null, out var triggers);
            return Frontier(phase, phase.StartNodeId, triggers).ToList();
        }

        // Enemy liền trước X: đi ngược từ X qua node không có enemy chạm tới Y, Y tới được từ Start khi chặn X,
        // và Y gần Start hơn X (bỏ enemy ở nhánh song song cùng lớp). Bỏ node đích: đánh đích là hết phase, không đi tiếp được.
        public static List<string> Predecessors(BalancePhase phase, string nodeId)
        {
            var reachable = BalancePhaseState.StaticReachable(phase, new HashSet<string> { nodeId }, out var triggers);
            var distance = Distances(phase);
            int own = distance.TryGetValue(nodeId, out int d) ? d : int.MaxValue;
            return Frontier(phase, nodeId, triggers)
                .Where(id => reachable.Contains(id) && distance.TryGetValue(id, out int other) && other < own && !phase.Nodes[id].IsGoal(phase.LevelType))
                .ToList();
        }

        // Trần phase (GD chốt): enemy ở node đích; đích không có enemy → enemy mạnh nhất trong node bắt buộc.
        public static BalanceCeiling Ceiling(BalancePhase phase)
        {
            var goal = phase.Nodes.Values.Where(n => n.HasCombat && n.IsGoal(phase.LevelType))
                .OrderByDescending(n => n.TotalEnemyPower).FirstOrDefault();
            if (goal != null)
                return new BalanceCeiling { NodeId = goal.Id, Value = goal.TotalEnemyPower, Source = BalanceCeilingSource.GoalEnemy };

            var strongest = MandatoryEnemyNodes(phase).Select(id => phase.Nodes[id]).OrderByDescending(n => n.TotalEnemyPower).FirstOrDefault();
            return strongest == null
                ? new BalanceCeiling { Source = BalanceCeilingSource.None }
                : new BalanceCeiling { NodeId = strongest.Id, Value = strongest.TotalEnemyPower, Source = BalanceCeilingSource.StrongestMandatory };
        }

        // Node trần và node Boss (kể cả không phải đích) không bị luật "enemy thường < trần".
        public static bool IsCeilingExempt(BalancePhase phase, BalanceNode node, BalanceCeiling ceiling) =>
            node.Id == ceiling.NodeId || node.Has(BalanceEntityKind.Boss);

        // BFS từ `from` qua node không có enemy; trả các node enemy chạm tới (không đi xuyên qua chúng).
        private static HashSet<string> Frontier(BalancePhase phase, string from, HashSet<int> triggers)
        {
            var state = Open(phase, triggers);
            var found = new HashSet<string>();
            var seen = new HashSet<string> { from };
            var queue = new Queue<string>();
            queue.Enqueue(from);

            while (queue.Count > 0)
            {
                foreach (var id in Next(phase, state, queue.Dequeue()))
                {
                    if (!seen.Add(id)) continue;
                    if (phase.Nodes[id].HasCombat)
                        found.Add(id);
                    else
                        queue.Enqueue(id);
                }
            }

            return found;
        }

        // Số bước từ Start (Teleport tính là kề đối tác), Door / Fog mở theo điểm cố định Lever.
        private static Dictionary<string, int> Distances(BalancePhase phase)
        {
            BalancePhaseState.StaticReachable(phase, null, out var triggers);
            var state = Open(phase, triggers);
            var distance = new Dictionary<string, int> { [phase.StartNodeId] = 0 };
            var queue = new Queue<string>();
            queue.Enqueue(phase.StartNodeId);

            while (queue.Count > 0)
            {
                var id = queue.Dequeue();
                foreach (var next in Next(phase, state, id))
                {
                    if (distance.ContainsKey(next)) continue;
                    distance[next] = distance[id] + 1;
                    queue.Enqueue(next);
                }
            }

            return distance;
        }

        private static IEnumerable<string> Next(BalancePhase phase, BalancePhaseState state, string id)
        {
            foreach (var neighbor in phase.Nodes[id].Neighbors)
            {
                if (!phase.Nodes.TryGetValue(neighbor, out var node)) continue;
                if (state.IsFogged(node) || state.IsDoorClosed(node)) continue;

                yield return neighbor;
                var exit = node.Has(BalanceEntityKind.Teleport) ? BalancePhaseState.TeleportPartner(phase, node) : null;
                if (exit != null)
                    yield return exit;
            }
        }

        private static BalancePhaseState Open(BalancePhase phase, HashSet<int> triggers)
        {
            var state = new BalancePhaseState(phase) { GoalDone = true };
            state.ActiveTriggers.UnionWith(triggers);
            return state;
        }
    }
}
