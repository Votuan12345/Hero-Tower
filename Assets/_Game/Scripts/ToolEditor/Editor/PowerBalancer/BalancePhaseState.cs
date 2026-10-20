using System.Collections.Generic;

namespace HeroTower.Editor.PowerBalancer
{
    // Trạng thái di chuyển trong 1 phase: node đã xử lý, trigger Lever, goal.
    public sealed class BalancePhaseState
    {
        public BalancePhaseState(BalancePhase phase)
        {
            Phase = phase;
            Current = phase.StartNodeId;
            Consumed = new HashSet<string> { phase.StartNodeId };
            ActiveTriggers = new HashSet<int>();
        }

        public BalancePhase Phase { get; }
        public string Current { get; set; }
        public bool GoalDone { get; set; }
        public HashSet<string> Consumed { get; }
        public HashSet<int> ActiveTriggers { get; }

        public bool IsDoorClosed(BalanceNode node)
        {
            foreach (var entity in node.Entities)
            {
                if (entity.Kind == BalanceEntityKind.Door && !AllActive(entity.RequiredTriggerIds))
                    return true;
            }

            return false;
        }

        public bool IsFogged(BalanceNode node) => node.FogPermanent || node.FogTriggerIds.Count > 0 && !AllActive(node.FogTriggerIds);

        public List<BalanceNode> Choices(bool traverseCleared)
        {
            var result = new List<BalanceNode>();
            var seen = new HashSet<string> { Current };
            var queue = new Queue<string>();
            queue.Enqueue(Current);

            while (queue.Count > 0)
            {
                var from = Phase.Nodes[queue.Dequeue()];
                foreach (var id in from.Neighbors)
                {
                    if (!seen.Add(id) || !Phase.Nodes.TryGetValue(id, out var node)) continue;
                    if (IsFogged(node) || IsDoorClosed(node)) continue;

                    if (node.Has(BalanceEntityKind.PhaseDoor))
                    {
                        if (GoalDone)
                            result.Add(node);
                        continue;
                    }

                    bool consumed = Consumed.Contains(id);
                    if (!consumed && IsInteractable(node))
                    {
                        result.Add(node);
                        continue;
                    }

                    // Cổng (chặn đường): tới cổng → sang đối tác; bấm lại cổng đích → về đứng ở cổng này.
                    // Nên cả node kề cổng lẫn node kề cổng đích đều tới được, không tốn tương tác.
                    if (node.Has(BalanceEntityKind.Teleport))
                    {
                        var exit = TeleportPartner(Phase, node);
                        if (exit != null && seen.Add(exit))
                            queue.Enqueue(exit);
                        queue.Enqueue(id);
                        continue;
                    }

                    if (!consumed || traverseCleared)
                        queue.Enqueue(id);
                }
            }

            return result;
        }

        public int HopDistance(string from, string to)
        {
            if (from == to) return 0;

            var seen = new HashSet<string> { from };
            var queue = new Queue<(string id, int depth)>();
            queue.Enqueue((from, 0));

            while (queue.Count > 0)
            {
                var (id, depth) = queue.Dequeue();
                if (!Phase.Nodes.TryGetValue(id, out var node)) continue;

                foreach (var neighbor in node.Neighbors)
                {
                    if (!seen.Add(neighbor)) continue;
                    if (neighbor == to) return depth + 1;
                    queue.Enqueue((neighbor, depth + 1));
                }
            }

            return int.MaxValue;
        }

        // Bỏ qua Power: node tới được khi mở mọi Door/Fog bằng các Lever tới được (lặp tới điểm cố định).
        // blocked: node coi như tường (không vào, không gạt Lever trong đó) — dùng tìm node bắt buộc.
        public static HashSet<string> StaticReachable(BalancePhase phase, ISet<string> blocked = null) =>
            StaticReachable(phase, blocked, out _);

        // Như trên, trả thêm các trigger Lever đã gạt được ở điểm cố định.
        public static HashSet<string> StaticReachable(BalancePhase phase, ISet<string> blocked, out HashSet<int> triggers)
        {
            var state = new BalancePhaseState(phase) { GoalDone = true };
            var reached = new HashSet<string> { phase.StartNodeId };
            bool changed = true;

            while (changed)
            {
                changed = false;
                var queue = new Queue<string>(reached);
                while (queue.Count > 0)
                {
                    var node = phase.Nodes[queue.Dequeue()];
                    foreach (var id in node.Neighbors)
                    {
                        if (reached.Contains(id) || !phase.Nodes.TryGetValue(id, out var next)) continue;
                        if (blocked != null && blocked.Contains(id)) continue;
                        if (state.IsFogged(next) || state.IsDoorClosed(next)) continue;

                        reached.Add(id);
                        queue.Enqueue(id);

                        var exit = next.Has(BalanceEntityKind.Teleport) ? TeleportPartner(phase, next) : null;
                        if (exit != null && (blocked == null || !blocked.Contains(exit)) && reached.Add(exit))
                            queue.Enqueue(exit);
                    }
                }

                foreach (var id in reached)
                {
                    foreach (var entity in phase.Nodes[id].Entities)
                    {
                        if (entity.Kind == BalanceEntityKind.Lever && state.ActiveTriggers.Add(entity.LeverTriggerId))
                            changed = true;
                    }
                }
            }

            triggers = state.ActiveTriggers;
            return reached;
        }

        // TeleportGateEntity.FindPartner: cổng khác cùng Pair Id trong phase; null = không có đối tác (player đứng lại ở cổng).
        public static string TeleportPartner(BalancePhase phase, BalanceNode node)
        {
            var gate = node.Entities.Find(e => e.Kind == BalanceEntityKind.Teleport);
            if (gate == null || gate.TeleportPairId < 0) return null;

            foreach (var other in phase.Nodes.Values)
            {
                if (other != node && other.Entities.Exists(e => e.Kind == BalanceEntityKind.Teleport && e.TeleportPairId == gate.TeleportPairId))
                    return other.Id;
            }

            return null;
        }

        // Node trống / chỉ có Ignored, Teleport (đi qua cổng, không tương tác) hoặc Door đã mở thì đi xuyên.
        internal static bool IsInteractable(BalanceNode node)
        {
            foreach (var entity in node.Entities)
            {
                if (entity.Kind is not (BalanceEntityKind.Ignored or BalanceEntityKind.Teleport or BalanceEntityKind.Door))
                    return true;
            }

            return false;
        }

        private bool AllActive(List<int> triggers)
        {
            foreach (var trigger in triggers)
            {
                if (!ActiveTriggers.Contains(trigger))
                    return false;
            }

            return true;
        }
    }
}
