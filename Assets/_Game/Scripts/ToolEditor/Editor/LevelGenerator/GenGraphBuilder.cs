using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HeroTower.Editor.LevelGenerator
{
    // Sinh sơ đồ trên lưới chéo (spec §6): ô có x + y chẵn, bước chéo (±1, ±1) hoặc ngang (±2, 0).
    public static class GenGraphBuilder
    {
        // GD: cạnh chéo ~2,7 lần cạnh ngang → lặp hướng chéo 2 lần.
        private static readonly Vector2Int[] Steps =
        {
            new(1, 1), new(1, -1), new(-1, 1), new(-1, -1),
            new(1, 1), new(1, -1), new(-1, 1), new(-1, -1),
            new(2, 0), new(-2, 0)
        };

        private static readonly Vector2Int[] UniqueSteps = Steps.Distinct().ToArray();

        public static GenMap Build(GenRequest request, System.Random rng)
        {
            int n = Mathf.Max(2, request.NodeCount);
            for (int attempt = 0; attempt < 50; attempt++)
            {
                var cells = TryBuild(request.Shape, n, rng, out var edges);
                if (cells != null)
                    return ToMap(cells, edges);
            }

            throw new InvalidOperationException($"Không sinh được sơ đồ {n} node.");
        }

        public static Vector3 Position(Vector2Int cell, LevelGeneratorConfigSO cfg) =>
            new(cell.x * cfg.cellStepX, cell.y * cfg.cellStepY, 0f);

        public static int Cycles(GenMap m) => m.Nodes.Values.Sum(x => x.Neighbors.Count) / 2 - m.Nodes.Count + 1;

        public static int Leaves(GenMap m) => m.Nodes.Values.Count(x => x.Neighbors.Count == 1);

        // BFS từ Start; viaTeleports nối hai đầu Teleport cùng TeleportPairId.
        public static Dictionary<string, int> Distances(GenMap m, bool viaTeleports) => DistancesFrom(m, m.StartId, viaTeleports, null);

        public static Dictionary<string, int> DistancesFrom(GenMap m, string from, bool viaTeleports, ICollection<string> blocked)
        {
            var dist = new Dictionary<string, int> { [from] = 0 };
            var queue = new Queue<string>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var id = queue.Dequeue();
                var node = m.Nodes[id];
                foreach (var next in Links(m, node, viaTeleports))
                {
                    if (dist.ContainsKey(next) || (blocked != null && blocked.Contains(next))) continue;
                    dist[next] = dist[id] + 1;
                    queue.Enqueue(next);
                }
            }

            return dist;
        }

        private static IEnumerable<string> Links(GenMap m, GenNode node, bool viaTeleports)
        {
            foreach (var id in node.Neighbors)
                yield return id;
            if (!viaTeleports || node.TeleportPairId < 0) yield break;
            foreach (var other in m.Nodes.Values)
            {
                if (other != node && other.TeleportPairId == node.TeleportPairId)
                    yield return other.Id;
            }
        }

        // Giao nhau thực sự giữa hai đoạn (kể cả chạm vào thân đoạn kia); chung đầu mút thì caller tự bỏ qua.
        public static bool SegmentsCross(Vector2Int a, Vector2Int b, Vector2Int c, Vector2Int d)
        {
            long d1 = Cross(c, d, a), d2 = Cross(c, d, b), d3 = Cross(a, b, c), d4 = Cross(a, b, d);
            if (((d1 > 0 && d2 < 0) || (d1 < 0 && d2 > 0)) && ((d3 > 0 && d4 < 0) || (d3 < 0 && d4 > 0)))
                return true;
            return (d1 == 0 && OnSegment(c, d, a)) || (d2 == 0 && OnSegment(c, d, b))
                || (d3 == 0 && OnSegment(a, b, c)) || (d4 == 0 && OnSegment(a, b, d));
        }

        private static long Cross(Vector2Int o, Vector2Int p, Vector2Int q) =>
            (long)(p.x - o.x) * (q.y - o.y) - (long)(p.y - o.y) * (q.x - o.x);

        private static bool OnSegment(Vector2Int p, Vector2Int q, Vector2Int r) =>
            Mathf.Min(p.x, q.x) <= r.x && r.x <= Mathf.Max(p.x, q.x) && Mathf.Min(p.y, q.y) <= r.y && r.y <= Mathf.Max(p.y, q.y);

        private static List<Vector2Int> TryBuild(GenShape shape, int n, System.Random rng, out List<(int a, int b)> edges)
        {
            var cells = new List<Vector2Int> { Vector2Int.zero };
            var index = new Dictionary<Vector2Int, int> { [Vector2Int.zero] = 0 };
            edges = new List<(int, int)>();

            float spineRatio = shape switch { GenShape.Straight => 0.6f, GenShape.Medium => 0.5f, _ => 0.4f };
            int spine = Mathf.Clamp(Mathf.RoundToInt(n * spineRatio), 2, n);

            // 1. Đường chính: random walk tự tránh, ưu tiên đi sang phải để map trải ngang như GD.
            while (cells.Count < spine)
            {
                int last = cells.Count - 1;
                var options = FreeSteps(cells[last], index, cells, edges)
                    .OrderByDescending(s => s.x > 0 ? 2 : s.x == 0 ? 1 : 0).ToList();
                if (options.Count == 0) return null;
                var step = rng.NextDouble() < 0.75 ? options[0] : options[rng.Next(options.Count)];
                // Sau sắp xếp, options[0] thuộc nhóm hướng phải; bốc ngẫu nhiên trong nhóm đó.
                var best = options.Where(s => (s.x > 0) == (step.x > 0)).ToList();
                step = best[rng.Next(best.Count)];
                Add(cells[last] + step, last, cells, index, edges);
            }

            // 2. Mọc nhánh tới đủ n node.
            while (cells.Count < n)
            {
                var candidates = new List<(int parent, Vector2Int cell, float weight)>();
                for (int p = 0; p < cells.Count; p++)
                {
                    int degree = edges.Count(e => e.a == p || e.b == p);
                    foreach (var s in FreeSteps(cells[p], index, cells, edges))
                    {
                        var cell = cells[p] + s;
                        int crowd = UniqueSteps.Count(u => index.ContainsKey(cell + u));
                        float w = shape switch
                        {
                            GenShape.Straight => degree == 1 ? 6f : degree == 2 ? 1f : 0.2f,
                            GenShape.Branchy => 1f + crowd * 2f,
                            _ => 1f + crowd * 0.5f
                        };
                        if (degree >= 4) w *= 0.1f;
                        candidates.Add((p, cell, w));
                    }
                }

                if (candidates.Count == 0) return null;
                var pick = Weighted(candidates, c => c.weight, rng);
                Add(pick.cell, pick.parent, cells, index, edges);
            }

            // 3. Thêm vòng.
            int target = shape switch
            {
                GenShape.Straight => rng.Next(0, 2),
                GenShape.Medium => rng.Next(2, 6),
                _ => rng.Next(6, 13)
            };
            var extra = new List<(int a, int b)>();
            for (int a = 0; a < cells.Count; a++)
            {
                foreach (var s in UniqueSteps)
                {
                    if (!index.TryGetValue(cells[a] + s, out int b) || b <= a) continue;
                    if (edges.Contains((a, b)) || edges.Contains((b, a))) continue;
                    extra.Add((a, b));
                }
            }

            int added = 0;
            while (added < target && extra.Count > 0)
            {
                int k = rng.Next(extra.Count);
                var (a, b) = extra[k];
                extra.RemoveAt(k);
                if (Crosses(cells[a], cells[b], cells, edges)) continue;
                edges.Add((a, b));
                added++;
            }

            return cells;
        }

        private static List<Vector2Int> FreeSteps(Vector2Int from, Dictionary<Vector2Int, int> index, List<Vector2Int> cells, List<(int a, int b)> edges)
        {
            var result = new List<Vector2Int>();
            foreach (var s in Steps)
            {
                var to = from + s;
                if (index.ContainsKey(to) || result.Contains(s)) continue;
                if (Crosses(from, to, cells, edges)) continue;
                result.Add(s);
            }

            return result;
        }

        private static bool Crosses(Vector2Int a, Vector2Int b, List<Vector2Int> cells, List<(int a, int b)> edges)
        {
            foreach (var e in edges)
            {
                var c = cells[e.a];
                var d = cells[e.b];
                if (c == a || c == b || d == a || d == b) continue;
                if (SegmentsCross(a, b, c, d)) return true;
            }

            // Cạnh mới không được đi xuyên qua node khác.
            foreach (var c in cells)
            {
                if (c == a || c == b) continue;
                if (Cross(a, b, c) == 0 && OnSegment(a, b, c)) return true;
            }

            return false;
        }

        private static void Add(Vector2Int cell, int parent, List<Vector2Int> cells, Dictionary<Vector2Int, int> index, List<(int a, int b)> edges)
        {
            index[cell] = cells.Count;
            cells.Add(cell);
            edges.Add((parent, cells.Count - 1));
        }

        private static T Weighted<T>(List<T> items, Func<T, float> weight, System.Random rng)
        {
            double total = items.Sum(i => weight(i));
            double roll = rng.NextDouble() * total;
            foreach (var item in items)
            {
                roll -= weight(item);
                if (roll <= 0) return item;
            }

            return items[^1];
        }

        // Đánh số lại theo BFS từ ô xuất phát: Node_1 = start.
        private static GenMap ToMap(List<Vector2Int> cells, List<(int a, int b)> edges)
        {
            var adjacency = cells.Select(_ => new List<int>()).ToList();
            foreach (var (a, b) in edges)
            {
                adjacency[a].Add(b);
                adjacency[b].Add(a);
            }

            var order = new List<int> { 0 };
            var seen = new HashSet<int> { 0 };
            for (int i = 0; i < order.Count; i++)
            {
                foreach (var next in adjacency[order[i]].OrderBy(j => cells[j].x).ThenBy(j => cells[j].y))
                {
                    if (seen.Add(next)) order.Add(next);
                }
            }

            var ids = new Dictionary<int, string>();
            for (int i = 0; i < order.Count; i++)
                ids[order[i]] = "Node_" + (i + 1);

            var map = new GenMap();
            foreach (int c in order)
            {
                map.Nodes[ids[c]] = new GenNode
                {
                    Id = ids[c],
                    Cell = cells[c],
                    Neighbors = adjacency[c].Select(j => ids[j]).OrderBy(Number).ToList()
                };
            }

            var dist = Distances(map, false);
            int max = dist.Values.Max();
            map.GoalId = dist.Where(p => p.Value == max)
                .OrderBy(p => map.Nodes[p.Key].Neighbors.Count).ThenBy(p => Number(p.Key)).First().Key;
            return map;
        }

        public static int Number(string id) => int.Parse(id.Substring(id.IndexOf('_') + 1));
    }
}
