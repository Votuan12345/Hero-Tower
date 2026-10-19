using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HeroTower.Editor.PowerBalancer
{
    // Chữ ký hướng giải (spec B7, sửa 2026-10-19): mỗi phase là con đường tới đích (lần ngược từ node cuối về Start
    // theo thứ tự đã đi) + relic quyết định. Enemy / item ăn thêm ngoài đường không làm đổi hướng.
    public sealed class BalanceRouteSignature
    {
        private readonly SortedDictionary<int, List<string>> _paths = new();
        private readonly List<string> _relics = new();

        private List<string> _decisive;

        public IReadOnlyList<string> Relics => _relics;

        public IReadOnlyList<string> DecisiveRelics => _decisive ?? _relics;

        public IEnumerable<int> Phases => _paths.Keys;

        public void SetDecisive(IEnumerable<string> relicIds) => _decisive = relicIds.ToList();

        public void SetPath(int phase, IEnumerable<string> nodeIds) => _paths[phase] = nodeIds.ToList();

        public void AddRelic(string relicId) => _relics.Add(relicId);

        public string PhaseKey(int phase, bool includeRelics = false)
        {
            string path = _paths.TryGetValue(phase, out var nodes) ? string.Join(">", nodes) : "";
            return includeRelics ? (path + " " + RelicPart()).TrimEnd() : path;
        }

        public string Key(bool includeRelics)
        {
            var builder = new StringBuilder();
            foreach (var pair in _paths)
                builder.Append('P').Append(pair.Key + 1).Append(' ').Append(string.Join(">", pair.Value)).Append(' ');

            if (includeRelics)
                builder.Append(RelicPart());

            return builder.ToString().TrimEnd();
        }

        // Bộ relic quyết định, vd "R[last_resort]"; "" = không có.
        public string DecisiveKey() => RelicPart();

        // Spec B18: chỉ relic quyết định thắng (bỏ đi thì lượt đó thua) nằm trong chữ ký.
        private string RelicPart()
        {
            var relics = DecisiveRelics;
            return relics.Count == 0 ? "" : "R[" + string.Join(",", relics.OrderBy(r => r, System.StringComparer.Ordinal)) + "]";
        }

        // Đường tới đích của 1 phase: node cuối → node kề đã đi sớm nhất → ... → Start.
        // Node đi xuyên (trống / Ignored / Teleport / Door) lấy thứ tự của node kề sớm nhất; cổng Teleport kề đối tác.
        public static List<string> BuildPath(BalancePhase phase, IReadOnlyList<string> visited)
        {
            var order = new Dictionary<string, int> { [phase.StartNodeId] = -1 };
            for (int i = 0; i < visited.Count; i++)
            {
                if (!order.ContainsKey(visited[i]))
                    order[visited[i]] = i;
            }

            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (var node in phase.Nodes.Values)
                {
                    if (order.ContainsKey(node.Id) || BalancePhaseState.IsInteractable(node)) continue;

                    int best = int.MaxValue;
                    foreach (var id in Adjacent(phase, node))
                    {
                        if (order.TryGetValue(id, out int index) && index < best)
                            best = index;
                    }

                    if (best == int.MaxValue) continue;
                    order[node.Id] = best;
                    changed = true;
                }
            }

            string current = visited.Count > 0 ? visited[visited.Count - 1] : phase.StartNodeId;
            var path = new List<string> { current };
            var used = new HashSet<string> { current };

            while (current != phase.StartNodeId && phase.Nodes.TryGetValue(current, out var node))
            {
                string parent = null;
                int parentOrder = int.MaxValue;
                foreach (var id in Adjacent(phase, node))
                {
                    if (used.Contains(id) || !order.TryGetValue(id, out int index) || index > order[current]) continue;
                    if (index < parentOrder || index == parentOrder && string.CompareOrdinal(id, parent) < 0)
                    {
                        parent = id;
                        parentOrder = index;
                    }
                }

                if (parent == null) break;
                path.Add(parent);
                used.Add(parent);
                current = parent;
            }

            path.Reverse();
            return path;
        }

        private static IEnumerable<string> Adjacent(BalancePhase phase, BalanceNode node)
        {
            var result = new HashSet<string>(node.Neighbors);
            foreach (var other in phase.Nodes.Values)
            {
                if (other.Neighbors.Contains(node.Id))
                    result.Add(other.Id);
            }

            var partner = BalancePhaseState.TeleportPartner(phase, node);
            if (partner != null)
                result.Add(partner);

            result.RemoveWhere(id => !phase.Nodes.ContainsKey(id));
            return result;
        }
    }
}
