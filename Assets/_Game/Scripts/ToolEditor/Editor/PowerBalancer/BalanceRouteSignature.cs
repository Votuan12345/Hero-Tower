using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HeroTower.Editor.PowerBalancer
{
    // Chữ ký hướng giải (spec B7): theo phase, tập enemy đã giết + tập node có lợi đã nhận + relic đã chọn; bỏ qua thứ tự.
    public sealed class BalanceRouteSignature
    {
        private readonly struct Benefit
        {
            public readonly int Phase;
            public readonly string NodeId;
            public readonly int Effect;
            public readonly int Arrival;

            public Benefit(int phase, string nodeId, int effect, int arrival)
            {
                Phase = phase;
                NodeId = nodeId;
                Effect = effect;
                Arrival = arrival;
            }
        }

        private readonly List<(int phase, string nodeId)> _kills = new();
        private readonly List<Benefit> _benefits = new();
        private readonly List<string> _relics = new();

        private List<string> _decisive;

        public IReadOnlyList<string> Relics => _relics;

        public IReadOnlyList<string> DecisiveRelics => _decisive ?? _relics;

        public void SetDecisive(IEnumerable<string> relicIds) => _decisive = relicIds.ToList();

        public void AddKill(int phase, string nodeId) => _kills.Add((phase, nodeId));

        public void AddBenefit(int phase, string nodeId, int effect, int arrivalPower) =>
            _benefits.Add(new Benefit(phase, nodeId, effect, arrivalPower));

        public void AddRelic(string relicId) => _relics.Add(relicId);

        public bool Contains(string nodeKey) =>
            _kills.Any(k => k.phase + ":" + k.nodeId == nodeKey) || _benefits.Any(b => b.Phase + ":" + b.NodeId == nodeKey);

        // mergeThreshold > 0: bỏ node có hiệu ứng < threshold × Power lúc tới (gộp khác biệt nhỏ).
        public string Key(bool includeRelics, float mergeThreshold, string excludeNodeKey = null)
        {
            var phases = _kills.Select(k => k.phase).Concat(_benefits.Select(b => b.Phase)).Distinct().OrderBy(p => p);
            var builder = new StringBuilder();

            foreach (int phase in phases)
            {
                var kills = _kills.Where(k => k.phase == phase && phase + ":" + k.nodeId != excludeNodeKey)
                    .Select(k => k.nodeId).Distinct().OrderBy(id => id, System.StringComparer.Ordinal);
                var benefits = _benefits.Where(b => b.Phase == phase && phase + ":" + b.NodeId != excludeNodeKey)
                    .Where(b => mergeThreshold <= 0f || b.Effect >= mergeThreshold * b.Arrival)
                    .Select(b => b.NodeId).Distinct().OrderBy(id => id, System.StringComparer.Ordinal);

                builder.Append('P').Append(phase + 1).Append(" K[").Append(string.Join(",", kills))
                    .Append("] B[").Append(string.Join(",", benefits)).Append("] ");
            }

            // Spec B18: chỉ relic quyết định thắng (bỏ đi thì lượt đó thua) nằm trong chữ ký.
            var relics = DecisiveRelics;
            if (includeRelics && relics.Count > 0)
                builder.Append("R[").Append(string.Join(",", relics.OrderBy(r => r, System.StringComparer.Ordinal))).Append(']');

            return builder.ToString().TrimEnd();
        }
    }
}
