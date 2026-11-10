using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HeroTower.Editor.GraphToMap
{
    public enum PlanCellKind { Floor, Node, Stair }

    public sealed class PlanCell
    {
        public int Floor;
        public PlanCellKind Kind;
        public int Zone = -1;
        public string NodeLabel;
        // Chỉ cho Stair: hướng đi lên (1,0) hoặc (0,1). Floor = tầng chân thang.
        public Vector2Int StairUp;
    }

    // Lưới thô (u,v): "sau" = u+v tăng. Luật: spec §7.
    public sealed class TerrainPlan
    {
        private static readonly Vector2Int[] Dirs = { new(1, 0), new(-1, 0), new(0, 1), new(0, -1) };
        private static readonly Vector2Int[] BackDirs = { new(1, 0), new(0, 1) };

        public Dictionary<Vector2Int, PlanCell> Cells = new();
        public Dictionary<string, List<Vector2Int>> NodeCells = new();
        public Dictionary<(string a, string b), List<Vector2Int>> Routes = new();
        public List<(Vector2Int a, Vector2Int b)> FenceEdges = new();
        public List<string> Warnings = new();
        // Số hàng Depth mà một tầng nâng lên trên màn hình (FloorHeight / PlateStepY).
        public int FloorRows = 2;

        private readonly List<string> _zoneConflicts = new();

        public static int Depth(Vector2Int c) => c.x + c.y;

        public static int Side(Vector2Int c) => c.x - c.y;

        public int NodeFloor(string label) => Cells[NodeCells[label][0]].Floor;

        public void BuildZones()
        {
            _zoneConflicts.Clear();
            foreach (var cell in Cells.Values) cell.Zone = -1;

            var labels = NodeCells.Keys.ToList();
            var parent = labels.ToDictionary(l => l, l => l);
            string Find(string x) => parent[x] == x ? x : parent[x] = Find(parent[x]);
            foreach (var (key, route) in Routes)
                if (NodeCells.ContainsKey(key.a) && NodeCells.ContainsKey(key.b) && route.All(c => !IsStair(c)) && NodeFloor(key.a) == NodeFloor(key.b))
                    parent[Find(key.a)] = Find(key.b);

            var zoneOf = new Dictionary<string, int>();
            int next = 0;
            foreach (var l in labels)
            {
                string root = Find(l);
                if (!zoneOf.TryGetValue(root, out int z)) zoneOf[root] = z = next++;
                foreach (var c in NodeCells[l])
                    if (Cells.TryGetValue(c, out var cell)) cell.Zone = z;
            }

            foreach (var (key, route) in Routes)
            {
                if (!NodeCells.ContainsKey(key.a) || !NodeCells.ContainsKey(key.b)) continue;
                var segments = new List<List<Vector2Int>> { new() };
                foreach (var c in route)
                {
                    if (!Cells.ContainsKey(c)) continue;
                    if (IsStair(c)) segments.Add(new List<Vector2Int>());
                    else segments[^1].Add(c);
                }

                for (int i = 0; i < segments.Count; i++)
                {
                    int zone = i == 0 ? zoneOf[Find(key.a)] : i == segments.Count - 1 ? zoneOf[Find(key.b)] : next++;
                    foreach (var c in segments[i])
                    {
                        var cell = Cells[c];
                        if (cell.Kind == PlanCellKind.Node) continue;
                        if (cell.Zone >= 0 && cell.Zone != zone) _zoneConflicts.Add($"Ô {Fmt(c)} bị hai khu khác nhau dùng chung (đường {key.a}–{key.b})");
                        else cell.Zone = zone;
                    }
                }
            }

            var spread = new Queue<Vector2Int>(Cells.Where(kv => kv.Value.Zone >= 0).Select(kv => kv.Key).OrderBy(c => c.x).ThenBy(c => c.y));
            while (spread.Count > 0)
            {
                var cur = spread.Dequeue();
                foreach (var d in Dirs)
                    if (Cells.TryGetValue(cur + d, out var n) && n.Zone < 0 && n.Kind != PlanCellKind.Stair && n.Floor == Cells[cur].Floor)
                    {
                        n.Zone = Cells[cur].Zone;
                        spread.Enqueue(cur + d);
                    }
            }

            foreach (var c in Cells.Keys.ToList())
            {
                var cell = Cells[c];
                if (cell.Zone >= 0 || cell.Kind == PlanCellKind.Stair) continue;
                int zone = next++;
                var queue = new Queue<Vector2Int>();
                cell.Zone = zone;
                queue.Enqueue(c);
                while (queue.Count > 0)
                {
                    var cur = queue.Dequeue();
                    foreach (var d in Dirs)
                        if (Cells.TryGetValue(cur + d, out var n) && n.Zone < 0 && n.Kind != PlanCellKind.Stair && n.Floor == Cells[cur].Floor)
                        {
                            n.Zone = zone;
                            queue.Enqueue(cur + d);
                        }
                }
            }

            FenceEdges.Clear();
            foreach (var (c, cell) in Cells)
            {
                if (cell.Kind == PlanCellKind.Stair) continue;
                foreach (var d in BackDirs)
                    if (Cells.TryGetValue(c + d, out var n) && n.Kind != PlanCellKind.Stair && n.Floor == cell.Floor && n.Zone != cell.Zone)
                        FenceEdges.Add((c, c + d));
            }
        }

        public void FillFloors()
        {
            bool changed = true;
            while (changed)
            {
                changed = false;
                var candidates = new HashSet<Vector2Int>();
                foreach (var c in Cells.Keys)
                    foreach (var d in Dirs)
                        if (!Cells.ContainsKey(c + d)) candidates.Add(c + d);

                foreach (var e in candidates.OrderBy(x => x.x).ThenBy(x => x.y))
                {
                    var around = Dirs.Select(d => Cells.TryGetValue(e + d, out var n) ? n : null)
                        .Where(n => n != null && n.Kind != PlanCellKind.Stair).ToList();
                    var zones = around.Select(n => (n.Zone, n.Floor)).Distinct().ToList();
                    if (zones.Count != 1 || around.Count < 2) continue;
                    if (Dirs.Any(d => Cells.TryGetValue(e + d, out var n) && n.Kind == PlanCellKind.Stair)) continue;
                    Cells[e] = new PlanCell { Floor = zones[0].Floor, Kind = PlanCellKind.Floor, Zone = zones[0].Zone };
                    changed = true;
                }
            }

            BuildZones();
        }

        public List<string> Validate()
        {
            var v = new List<string>();
            Warnings.Clear();
            BuildZones();

            var owner = new Dictionary<Vector2Int, string>();
            foreach (var (label, cells) in NodeCells)
                foreach (var c in cells)
                {
                    if (owner.TryGetValue(c, out var other)) v.Add($"Ô {Fmt(c)} thuộc cả node {other} và {label}");
                    else owner[c] = label;
                    if (!Cells.ContainsKey(c)) v.Add($"Node {label}: ô {Fmt(c)} không có trong lưới");
                }

            var consecutive = new HashSet<(Vector2Int, Vector2Int)>();
            foreach (var (key, route) in Routes)
            {
                string name = $"{key.a}–{key.b}";
                if (route.Count < 2) { v.Add($"Đường {name} quá ngắn"); continue; }
                if (!NodeCells.TryGetValue(key.a, out var ca) || !ca.Contains(route[0])) v.Add($"Đường {name} không bắt đầu ở ô của {key.a}");
                if (!NodeCells.TryGetValue(key.b, out var cb) || !cb.Contains(route[^1])) v.Add($"Đường {name} không kết thúc ở ô của {key.b}");
                for (int i = 0; i < route.Count; i++)
                {
                    var c = route[i];
                    if (!Cells.ContainsKey(c)) { v.Add($"Đường {name}: ô {Fmt(c)} không có trong lưới"); continue; }
                    if (owner.TryGetValue(c, out var o) && o != key.a && o != key.b) v.Add($"Đường {name} đi xuyên node {o} tại {Fmt(c)}");
                    if (i == 0) continue;
                    var p = route[i - 1];
                    consecutive.Add((p, c));
                    consecutive.Add((c, p));
                    if (!Cells.ContainsKey(p)) continue;
                    var step = c - p;
                    if (System.Math.Abs(step.x) + System.Math.Abs(step.y) != 1) { v.Add($"Đường {name}: bước {Fmt(p)}→{Fmt(c)} không theo trục"); continue; }
                    CheckStep(name, p, c, v);
                }
            }

            foreach (var (c, cell) in Cells)
            {
                if (cell.Kind == PlanCellKind.Stair && cell.StairUp != BackDirs[0] && cell.StairUp != BackDirs[1])
                    v.Add($"Cầu thang {Fmt(c)} phải đi lên về phía sau");
                foreach (var d in BackDirs)
                {
                    if (!Cells.TryGetValue(c + d, out var back) || back.Floor >= cell.Floor) continue;
                    bool linked = consecutive.Contains((c, c + d)) || (back.Zone == cell.Zone && back.Zone >= 0);
                    if (linked) v.Add($"Ô {Fmt(c)} tầng {cell.Floor} có ô phía sau {Fmt(c + d)} thấp hơn (tầng {back.Floor})");
                    else Warnings.Add($"Ô {Fmt(c)} tầng {cell.Floor} che ô phía sau thấp hơn {Fmt(c + d)}");
                }
            }

            var screen = new Dictionary<(int, int), Vector2Int>();
            foreach (var (c, cell) in Cells.OrderBy(kv => kv.Key.x).ThenBy(kv => kv.Key.y))
            {
                var key = (Side(c), 2 * Depth(c) + 2 * FloorRows * cell.Floor + (cell.Kind == PlanCellKind.Stair ? FloorRows : 0));
                if (screen.TryGetValue(key, out var other)) v.Add($"Ô {Fmt(c)} trùng chỗ trên màn hình với ô {Fmt(other)}");
                else screen[key] = c;
            }

            v.AddRange(_zoneConflicts);
            return v;
        }

        private void CheckStep(string name, Vector2Int p, Vector2Int c, List<string> v)
        {
            var a = Cells[p];
            var b = Cells[c];
            var step = c - p;
            if (a.Kind == PlanCellKind.Stair && b.Kind == PlanCellKind.Stair)
            {
                v.Add($"Đường {name}: hai cầu thang liền nhau {Fmt(p)}, {Fmt(c)} (cần chiếu nghỉ)");
                return;
            }

            if (b.Kind == PlanCellKind.Stair)
            {
                if (step == b.StairUp) { if (a.Floor != b.Floor) v.Add($"Đường {name}: vào chân thang {Fmt(c)} từ tầng sai"); }
                else if (step == -b.StairUp) { if (a.Floor != b.Floor + 1) v.Add($"Đường {name}: vào đỉnh thang {Fmt(c)} từ tầng sai"); }
                else v.Add($"Đường {name}: vào cầu thang {Fmt(c)} từ bên hông");
                return;
            }

            if (a.Kind == PlanCellKind.Stair)
            {
                if (step == a.StairUp) { if (b.Floor != a.Floor + 1) v.Add($"Đường {name}: ra đỉnh thang {Fmt(p)} sai tầng"); }
                else if (step == -a.StairUp) { if (b.Floor != a.Floor) v.Add($"Đường {name}: ra chân thang {Fmt(p)} sai tầng"); }
                else v.Add($"Đường {name}: ra khỏi cầu thang {Fmt(p)} từ bên hông");
                return;
            }

            if (a.Floor != b.Floor) v.Add($"Đường {name}: đổi tầng {Fmt(p)}→{Fmt(c)} không qua cầu thang");
        }

        private bool IsStair(Vector2Int c) => Cells.TryGetValue(c, out var cell) && cell.Kind == PlanCellKind.Stair;

        private static string Fmt(Vector2Int c) => $"({c.x},{c.y})";
    }
}
