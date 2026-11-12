using System;
using System.Collections.Generic;
using System.Linq;

namespace HeroTower.Editor.GraphToMap
{
    public sealed class FloorResult
    {
        public Dictionary<string, int> Floor = new();
        public int FloorCount;
        public List<string> Errors = new();
        public List<string> Warnings = new();
        public bool Ok => Errors.Count == 0;
    }

    // Luật gán tầng: spec §6.
    public static class FloorAssigner
    {
        public const int MaxStep = 2;
        private const int RepairRounds = 50;

        public static FloorResult Assign(GraphSpec spec)
        {
            var result = new FloorResult();
            string start = spec.Start.Label, goal = spec.Goal.Label;
            var fromStart = Distances(spec, start);
            var toGoal = Distances(spec, goal);

            int floors = spec.Floors ?? (fromStart[goal] >= 4 ? 3 : 2);
            floors = Math.Clamp(floors, 2, 4);
            result.FloorCount = floors;
            int top = floors - 1;

            var fixedNodes = new HashSet<string> { start, goal };
            foreach (var node in spec.Nodes)
            {
                string id = node.Label;
                if (node.ForcedFloor is int forced)
                {
                    if (id == start || id == goal) result.Errors.Add($"{id}: không được ép tầng cho Start / đích");
                    else if (forced < 0 || forced > top) result.Errors.Add($"{id}: floor={forced} ngoài khoảng 0..{top}");
                    else
                    {
                        result.Floor[id] = forced;
                        fixedNodes.Add(id);
                        continue;
                    }
                }

                if (id == start) result.Floor[id] = 0;
                else if (id == goal) result.Floor[id] = top;
                else
                {
                    int a = fromStart[id], b = toGoal[id];
                    result.Floor[id] = (int)Math.Round(top * a / (double)(a + b), MidpointRounding.AwayFromZero);
                }
            }

            if (!result.Ok) return result;

            for (int round = 0; round < RepairRounds; round++)
            {
                bool changed = false;
                foreach (var (a, b) in spec.Edges)
                {
                    int fa = result.Floor[a], fb = result.Floor[b];
                    if (Math.Abs(fa - fb) <= MaxStep) continue;
                    string move = !fixedNodes.Contains(a) ? a : !fixedNodes.Contains(b) ? b : null;
                    if (move == null) continue;
                    string other = move == a ? b : a;
                    int target = result.Floor[other];
                    result.Floor[move] = result.Floor[move] > target ? target + MaxStep : target - MaxStep;
                    changed = true;
                }

                if (!changed) break;
            }

            foreach (var (a, b) in spec.Edges)
            {
                int diff = Math.Abs(result.Floor[a] - result.Floor[b]);
                if (diff > MaxStep) result.Errors.Add($"{a}–{b} lệch {diff} tầng (tối đa {MaxStep})");
            }

            if (result.Ok) WarnWeakerAbove(spec, result);
            return result;
        }

        private static void WarnWeakerAbove(GraphSpec spec, FloorResult result)
        {
            var warned = new HashSet<(string, string)>();
            foreach (var u in spec.Nodes.Where(n => n.IsCombat))
            {
                int fu = result.Floor[u.Label];
                var seen = new HashSet<string> { u.Label };
                var queue = new Queue<string>();
                queue.Enqueue(u.Label);
                while (queue.Count > 0)
                {
                    string cur = queue.Dequeue();
                    foreach (var next in spec.Neighbors(cur))
                    {
                        if (!seen.Add(next) || result.Floor[next] < result.Floor[cur]) continue;
                        var v = spec.Node(next);
                        if (!v.IsCombat)
                        {
                            queue.Enqueue(next);
                            continue;
                        }

                        int fv = result.Floor[next];
                        if (fv == fu + 1 && v.Value < u.Value && warned.Add((u.Label, v.Label)))
                            result.Warnings.Add($"{v.Label} (tầng {fv}, {v.Value}) yếu hơn {u.Label} (tầng {fu}, {u.Value})");
                    }
                }
            }
        }

        private static Dictionary<string, int> Distances(GraphSpec spec, string from)
        {
            var dist = new Dictionary<string, int> { [from] = 0 };
            var queue = new Queue<string>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                string cur = queue.Dequeue();
                foreach (var next in spec.Neighbors(cur))
                {
                    if (dist.ContainsKey(next)) continue;
                    dist[next] = dist[cur] + 1;
                    queue.Enqueue(next);
                }
            }

            return dist;
        }
    }
}
