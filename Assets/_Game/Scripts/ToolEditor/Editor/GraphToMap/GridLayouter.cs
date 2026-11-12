using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;

namespace HeroTower.Editor.GraphToMap
{
    public sealed class LayoutOptions
    {
        public int Seed;
        public int Attempts = 300;
        public bool FillFloors = true;
        public int TimeBudgetMs = 4000;
        public int TargetSuccesses = 12;
        public int FloorRows = 2;
    }

    public sealed class LayoutResult
    {
        public TerrainPlan Plan;
        public List<string> Errors = new();
        public float Score;
        public bool Ok => Errors.Count == 0 && Plan != null;
    }

    // Sắp node lên lưới thô + vạch đường (spec §7). Thử nhiều bố cục có seed, giữ bố cục điểm thấp nhất.
    public static class GridLayouter
    {
        private const int Gap = 3;
        private const int MaxDegreeSingleCell = 4;
        private const int Margin = 5;

        private static readonly Vector2Int[] Dirs = { new(1, 0), new(0, 1), new(-1, 0), new(0, -1) };

        public static Dictionary<string, Vector2Int> InitialCells(GraphSpec spec, FloorResult floors) =>
            Place(spec, floors, null, Gap, null);

        public static LayoutResult Layout(GraphSpec spec, FloorResult floors, LayoutOptions options)
        {
            var result = new LayoutResult();
            var rng = new System.Random(options.Seed);
            var sw = Stopwatch.StartNew();
            var edgeFails = new Dictionary<(string, string), int>();
            string lastViolation = null;
            TerrainPlan best = null;
            float bestScore = float.MaxValue;
            int successes = 0, attempts = 0;
            var baseEdges = spec.Edges.ToList();
            var initial = InitialCells(spec, floors);
            var pinned = initial?.Where(kv => spec.Node(kv.Key).Pinned).ToDictionary(kv => kv.Key, kv => kv.Value);

            for (; attempts < options.Attempts && successes < options.TargetSuccesses && sw.ElapsedMilliseconds < options.TimeBudgetMs; attempts++)
            {
                int gap = attempts == 0 ? Gap : Gap + rng.Next(0, 2);
                var anchors = attempts == 0 ? initial : Place(spec, floors, rng, gap, pinned);
                if (anchors == null) continue;
                var plan = NewPlan(spec, floors, anchors);
                plan.FloorRows = options.FloorRows;
                var order = OrderEdges(baseEdges, plan, attempts == 0 ? null : rng);
                (string, string)? failed = null;
                foreach (var edge in order)
                {
                    if (Route(plan, edge.a, edge.b, floors)) continue;
                    failed = edge;
                    break;
                }

                if (failed is { } f)
                {
                    edgeFails[f] = edgeFails.TryGetValue(f, out int n) ? n + 1 : 1;
                    continue;
                }

                if (options.FillFloors) plan.FillFloors();
                var violations = plan.Validate();
                if (violations.Count > 0)
                {
                    lastViolation = violations[0];
                    continue;
                }

                successes++;
                float score = Score(spec, plan);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = plan;
                }
            }

            if (best != null)
            {
                result.Plan = best;
                result.Score = bestScore;
                return result;
            }

            if (edgeFails.Count > 0)
            {
                var worst = edgeFails.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key.Item1 + "-" + kv.Key.Item2, StringComparer.Ordinal).First().Key;
                result.Errors.Add($"Không xếp được cạnh {worst.Item1}–{worst.Item2} sau {attempts} lần thử");
            }
            else if (lastViolation != null) result.Errors.Add($"Bố cục vi phạm luật sau {attempts} lần thử: {lastViolation}");
            else result.Errors.Add($"Không đặt được node sau {attempts} lần thử");

            if (spec.Edges.Count > 3 * spec.Nodes.Count - 6)
                result.Errors.Add("Sơ đồ không phẳng: không thể vẽ mà không cắt nhau");
            return result;
        }

        private static bool IsRoom(GraphSpec spec, string label) => spec.Neighbors(label).Count() > MaxDegreeSingleCell;

        private static IEnumerable<Vector2Int> Footprint(Vector2Int anchor, bool room)
        {
            yield return anchor;
            if (!room) yield break;
            yield return anchor + new Vector2Int(1, 0);
            yield return anchor + new Vector2Int(0, 1);
            yield return anchor + new Vector2Int(1, 1);
        }

        private static Dictionary<string, Vector2Int> Place(GraphSpec spec, FloorResult floors, System.Random rng, int gap, Dictionary<string, Vector2Int> pinned)
        {
            var dist = new Dictionary<string, int> { [spec.Start.Label] = 0 };
            var bfs = new Queue<string>();
            bfs.Enqueue(spec.Start.Label);
            var discovery = new List<string>();
            while (bfs.Count > 0)
            {
                string cur = bfs.Dequeue();
                discovery.Add(cur);
                foreach (var n in spec.Neighbors(cur).OrderBy(x => x, StringComparer.Ordinal))
                    if (!dist.ContainsKey(n)) { dist[n] = dist[cur] + 1; bfs.Enqueue(n); }
            }

            var diag = new Dictionary<string, Vector2>();
            foreach (var node in spec.Nodes)
            {
                if (node.Diagram is Vector2 d) diag[node.Label] = d;
                else
                {
                    int x = dist[node.Label];
                    int y = discovery.Where(l => dist[l] == x).ToList().IndexOf(node.Label);
                    diag[node.Label] = new Vector2(x, y);
                }
            }

            string goal = spec.Goal.Label;
            float maxX = diag.Values.Max(v => v.x);
            diag[goal] = new Vector2(Math.Max(diag[goal].x, maxX + (spec.Goal.Diagram == null ? 1 : 0)), diag[goal].y);

            var depth = new Dictionary<string, int>();
            int floorBase = 0;
            for (int f = 0; f < floors.FloorCount; f++)
            {
                var inFloor = spec.Nodes.Where(n => floors.Floor[n.Label] == f).Select(n => n.Label).ToList();
                var cols = inFloor.Select(l => diag[l].x).Distinct().OrderBy(x => x).ToList();
                foreach (var l in inFloor) depth[l] = floorBase + gap * cols.IndexOf(diag[l].x);
                floorBase += gap * Math.Max(1, cols.Count);
            }

            var ys = diag.Values.Select(v => v.y).Distinct().OrderBy(y => y).ToList();
            var side = spec.Nodes.ToDictionary(n => n.Label, n => (int)Math.Round(gap * (ys.IndexOf(diag[n.Label].y) - (ys.Count - 1) / 2f)));

            var anchors = new Dictionary<string, Vector2Int>();
            var taken = new HashSet<Vector2Int>();
            int goalDepth = depth[goal];
            foreach (var node in spec.Nodes.OrderBy(n => n.Label == goal ? 0 : n.Pinned ? 1 : 2).ThenBy(n => depth[n.Label]).ThenBy(n => side[n.Label]))
            {
                string l = node.Label;
                int d = depth[l], s = side[l];
                if (rng != null && !node.Pinned && l != goal && rng.NextDouble() < 0.35)
                {
                    d = Math.Min(goalDepth, d + rng.Next(-1, 2));
                    s += rng.Next(-2, 3);
                }

                bool room = IsRoom(spec, l);
                Vector2Int? cell = pinned != null && pinned.TryGetValue(l, out var fixedCell) ? fixedCell : null;
                if (cell != null && Footprint(cell.Value, room).Any(taken.Contains)) return null;
                for (int r = 0; r <= 12 && cell == null; r++)
                    foreach (int ds in r == 0 ? new[] { 0 } : new[] { r, -r })
                    {
                        var c = ToCell(d, s + ds);
                        if (Footprint(c, room).Any(taken.Contains)) continue;
                        if (l != goal && Footprint(c, room).Max(TerrainPlan.Depth) > goalDepth) continue;
                        cell = c;
                        break;
                    }

                if (cell == null) return null;
                anchors[l] = cell.Value;
                if (l == goal) goalDepth = Footprint(cell.Value, room).Max(TerrainPlan.Depth);
                foreach (var c in Footprint(cell.Value, room))
                {
                    taken.Add(c);
                    foreach (var dir in Dirs) taken.Add(c + dir);
                }
            }

            return anchors;
        }

        private static Vector2Int ToCell(int depth, int side)
        {
            int u = (int)Math.Floor((depth + side) / 2f + 0.5f);
            return new Vector2Int(u, depth - u);
        }

        private static TerrainPlan NewPlan(GraphSpec spec, FloorResult floors, Dictionary<string, Vector2Int> anchors)
        {
            var plan = new TerrainPlan();
            foreach (var node in spec.Nodes)
            {
                var cells = Footprint(anchors[node.Label], IsRoom(spec, node.Label)).ToList();
                plan.NodeCells[node.Label] = cells;
                foreach (var c in cells)
                    plan.Cells[c] = new PlanCell { Floor = floors.Floor[node.Label], Kind = PlanCellKind.Node, NodeLabel = node.Label };
            }

            return plan;
        }

        private static List<(string a, string b)> OrderEdges(List<(string a, string b)> edges, TerrainPlan plan, System.Random rng)
        {
            int Len((string a, string b) e)
            {
                var x = plan.NodeCells[e.a][0];
                var y = plan.NodeCells[e.b][0];
                return Math.Abs(x.x - y.x) + Math.Abs(x.y - y.y);
            }

            var ordered = edges.OrderBy(Len).ThenBy(e => e.a, StringComparer.Ordinal).ThenBy(e => e.b, StringComparer.Ordinal).ToList();
            if (rng != null)
                for (int i = 0; i < ordered.Count - 1; i++)
                    if (rng.NextDouble() < 0.3)
                        (ordered[i], ordered[i + 1]) = (ordered[i + 1], ordered[i]);
            return ordered;
        }

        private readonly struct State : IEquatable<State>
        {
            public readonly Vector2Int Cell;
            public readonly int Floor;
            public readonly int Dir;
            public readonly bool AfterStair;

            public State(Vector2Int cell, int floor, int dir, bool afterStair)
            {
                Cell = cell;
                Floor = floor;
                Dir = dir;
                AfterStair = afterStair;
            }

            public bool Equals(State o) => Cell == o.Cell && Floor == o.Floor && Dir == o.Dir && AfterStair == o.AfterStair;
            public override bool Equals(object obj) => obj is State s && Equals(s);
            public override int GetHashCode() => HashCode.Combine(Cell, Floor, Dir, AfterStair);
        }

        // Dijkstra trên (ô, tầng, hướng, vừa qua thang). Ô Stair: đi lên chỉ theo hướng "sau", sau thang bắt buộc đi thẳng 1 ô (chiếu nghỉ).
        private static bool Route(TerrainPlan plan, string a, string b, FloorResult floors)
        {
            int fa = floors.Floor[a], fb = floors.Floor[b];
            var targets = new HashSet<Vector2Int>(plan.NodeCells[b]);
            var all = plan.Cells.Keys.ToList();
            int minX = all.Min(c => c.x) - Margin, maxX = all.Max(c => c.x) + Margin;
            int minY = all.Min(c => c.y) - Margin, maxY = all.Max(c => c.y) + Margin;

            var costs = new Dictionary<State, float>();
            var parent = new Dictionary<State, State>();
            var heap = new MinHeap();
            foreach (var c in plan.NodeCells[a])
            {
                var s = new State(c, fa, -1, false);
                costs[s] = 0;
                heap.Push(0, s);
            }

            State? end = null;
            Vector2Int endCell = default;
            while (heap.Count > 0)
            {
                var (cost, s) = heap.Pop();
                if (cost > costs[s]) continue;
                for (int di = 0; di < 4; di++)
                {
                    if (s.AfterStair && di != s.Dir) continue;
                    var d = Dirs[di];
                    var n = s.Cell + d;
                    if (targets.Contains(n))
                    {
                        if (s.Floor != fb) continue;
                        end = s;
                        endCell = n;
                        break;
                    }

                    if (n.x < minX || n.x > maxX || n.y < minY || n.y > maxY || plan.Cells.ContainsKey(n)) continue;
                    float turn = s.Dir >= 0 && s.Dir != di ? 0.5f : 0f;
                    Relax(new State(n, s.Floor, di, false), cost + 1 + turn + Hidden(plan, n, s.Floor), s);

                    if (s.AfterStair) continue;
                    if (s.Floor < fb && di <= 1)
                        Relax(new State(n, s.Floor + 1, di, true), cost + 1.5f + turn, s);
                    else if (s.Floor > fb && di >= 2)
                        Relax(new State(n, s.Floor - 1, di, true), cost + 1.5f + turn, s);
                }

                if (end != null) break;
            }

            if (end == null) return false;

            var steps = new List<(Vector2Int cell, PlanCell data)>();
            for (var s = end.Value; s.Dir >= 0; s = parent[s])
            {
                var prev = parent[s];
                if (s.AfterStair)
                {
                    var up = s.Floor > prev.Floor ? Dirs[s.Dir] : -Dirs[s.Dir];
                    steps.Add((s.Cell, new PlanCell { Floor = Math.Min(s.Floor, prev.Floor), Kind = PlanCellKind.Stair, StairUp = up }));
                }
                else steps.Add((s.Cell, new PlanCell { Floor = s.Floor, Kind = PlanCellKind.Floor }));
            }

            steps.Reverse();
            if (steps.Select(x => x.cell).Distinct().Count() != steps.Count) return false;

            var route = new List<Vector2Int> { StartCellOf(end.Value, parent) };
            foreach (var (cell, data) in steps)
            {
                plan.Cells[cell] = data;
                route.Add(cell);
            }

            route.Add(endCell);
            plan.Routes[(a, b)] = route;
            return true;

            void Relax(State next, float c, State from)
            {
                if (costs.TryGetValue(next, out float old) && old <= c) return;
                costs[next] = c;
                parent[next] = from;
                heap.Push(c, next);
            }
        }

        private static Vector2Int StartCellOf(State end, Dictionary<State, State> parent)
        {
            var s = end;
            while (s.Dir >= 0) s = parent[s];
            return s.Cell;
        }

        private static float Hidden(TerrainPlan plan, Vector2Int n, int floor)
        {
            float p = 0;
            if (plan.Cells.TryGetValue(n + Dirs[0], out var b0) && b0.Floor < floor) p += 1;
            if (plan.Cells.TryGetValue(n + Dirs[1], out var b1) && b1.Floor < floor) p += 1;
            if (plan.Cells.TryGetValue(n + Dirs[2], out var f0) && f0.Floor > floor) p += 1;
            if (plan.Cells.TryGetValue(n + Dirs[3], out var f1) && f1.Floor > floor) p += 1;
            return p;
        }

        internal static float Score(GraphSpec spec, TerrainPlan plan)
        {
            float length = plan.Routes.Values.Sum(r => r.Count);
            int turns = 0;
            foreach (var r in plan.Routes.Values)
                for (int i = 2; i < r.Count; i++)
                    if (r[i] - r[i - 1] != r[i - 1] - r[i - 2]) turns++;

            int inversions = 0;
            var withY = spec.Nodes.Where(n => n.Diagram != null).ToList();
            for (int i = 0; i < withY.Count; i++)
                for (int j = i + 1; j < withY.Count; j++)
                {
                    var p = withY[i];
                    var q = withY[j];
                    if (plan.NodeFloor(p.Label) != plan.NodeFloor(q.Label) || Mathf.Approximately(p.Diagram.Value.y, q.Diagram.Value.y)) continue;
                    int sp = TerrainPlan.Side(plan.NodeCells[p.Label][0]), sq = TerrainPlan.Side(plan.NodeCells[q.Label][0]);
                    if ((p.Diagram.Value.y < q.Diagram.Value.y) != (sp < sq)) inversions++;
                }

            var cells = plan.Cells.Keys.ToList();
            float area = (cells.Max(c => c.x) - cells.Min(c => c.x) + 1) * (cells.Max(c => c.y) - cells.Min(c => c.y) + 1);
            return length + 2 * turns + 3 * inversions + 0.2f * area + 5 * plan.Warnings.Count;
        }

        private sealed class MinHeap
        {
            private readonly List<(float cost, long seq, State state)> _items = new();
            private long _seq;

            public int Count => _items.Count;

            public void Push(float cost, State state)
            {
                _items.Add((cost, _seq++, state));
                int i = _items.Count - 1;
                while (i > 0)
                {
                    int p = (i - 1) / 2;
                    if (Less(_items[p], _items[i])) break;
                    (_items[p], _items[i]) = (_items[i], _items[p]);
                    i = p;
                }
            }

            public (float cost, State state) Pop()
            {
                var top = _items[0];
                _items[0] = _items[^1];
                _items.RemoveAt(_items.Count - 1);
                int i = 0;
                while (true)
                {
                    int l = 2 * i + 1, r = l + 1, m = i;
                    if (l < _items.Count && Less(_items[l], _items[m])) m = l;
                    if (r < _items.Count && Less(_items[r], _items[m])) m = r;
                    if (m == i) break;
                    (_items[m], _items[i]) = (_items[i], _items[m]);
                    i = m;
                }

                return (top.cost, top.state);
            }

            private static bool Less((float cost, long seq, State s) x, (float cost, long seq, State s) y) =>
                x.cost < y.cost || (x.cost == y.cost && x.seq < y.seq);
        }
    }
}
