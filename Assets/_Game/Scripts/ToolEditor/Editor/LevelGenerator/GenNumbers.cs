using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HeroTower.Editor.LevelGenerator
{
    // Xếp số theo vai trò (spec §8, luật bậc thang Summary 46 §3.2).
    // Initial "chơi" một lượt mẫu: enemy được gán số theo Power lúc đánh nó, nên anh em chưa đánh tự lớn hơn Power lúc chúng lộ ra.
    // Refine chỉnh tường / BuffRV theo Power tới của người chơi khôn trong mô phỏng.
    public static class GenNumbers
    {
        public static List<string> Initial(GenMap map, int powerIn, GenKnobs k, System.Random rng)
        {
            var ordered = map.Nodes.Values.OrderBy(n => GenGraphBuilder.Number(n.Id)).ToList();
            foreach (var node in ordered)
            {
                node.Jitter = (float)rng.NextDouble();
                node.Value = 0;
            }

            long power = powerIn;
            var visited = new HashSet<string> { map.StartId };
            var triggers = new HashSet<int>();
            var shot = new HashSet<string>();
            bool firstFight = true;
            var wall = ordered.FirstOrDefault(n => n.Role == GenRole.Wall);

            while (true)
            {
                // 1. Nhặt hết node không combat đang tới được (trừ đích): item, lever, teleport, cửa đã mở.
                bool took;
                do
                {
                    took = false;
                    foreach (var node in Available(map, visited, triggers).Where(n => !n.IsCombat && n.Id != map.GoalId))
                    {
                        if (node.Kind == GenEntityKind.Door && !node.RequiredTriggerIds.All(triggers.Contains)) continue;
                        visited.Add(node.Id);
                        took = true;
                        switch (node.Kind)
                        {
                            case GenEntityKind.Buff:
                            case GenEntityKind.RewardRoom:
                                node.Value = Int(k.buff * power);
                                power += node.Value;
                                break;
                            case GenEntityKind.BombTrap:
                            case GenEntityKind.Ambush:
                                node.Value = Int(Trap(k, node.Jitter) * power);
                                power = System.Math.Max(1, power - node.Value);
                                break;
                            case GenEntityKind.BuffRv:
                                node.Value = Int(1.4f * k.buff * power);
                                break;
                            case GenEntityKind.Lever:
                                triggers.Add(node.LeverTriggerId);
                                break;
                        }
                    }
                } while (took);

                // Range bắn khi vừa lộ ra: trừ sát thương một lần (ước lượng, mô phỏng sẽ đo thật).
                foreach (var range in Available(map, visited, triggers).Where(n => n.Kind == GenEntityKind.Range && shot.Add(n.Id)))
                {
                    range.Damage = Int(Trap(k, range.Jitter) * power);
                    power = System.Math.Max(1, power - range.Damage);
                }

                // 2. Chọn enemy kế tiếp; chắn Boss / tường để cuối.
                var fights = Available(map, visited, triggers).Where(n => n.IsCombat && n != wall).ToList();
                var normal = fights.Where(n => n.Role != GenRole.Blocker).ToList();
                var pool = normal.Count > 0 ? normal : fights;
                if (pool.Count == 0)
                {
                    // Hết enemy khác thì đánh tường ngay tại đây rồi đi tiếp: tường có thể nằm giữa map (EndRoom / Princess có nhiều lối vào đích).
                    if (wall == null || visited.Contains(wall.Id) || !Available(map, visited, triggers).Contains(wall)) break;
                    int atWall = (int)System.Math.Min(int.MaxValue / 4, power);
                    wall.Value = Beatable(atWall / k.margin, atWall);
                    power += wall.Value;
                    visited.Add(wall.Id);
                    continue;
                }

                var next = pool[rng.Next(pool.Count)];
                int p = (int)System.Math.Min(int.MaxValue / 4, power);
                // Mồi luôn 50–90% Power vào phase (spec §8.1), kể cả mồi đánh sau.
                if (firstFight || next.Role == GenRole.Bait)
                {
                    next.Value = Beatable((0.5f + 0.4f * next.Jitter) * powerIn, powerIn);
                }
                else
                {
                    float f = next.Role == GenRole.Blocker ? 0.95f
                        : next.Jitter < k.aboveEntryRatio ? Mathf.Lerp(k.gate - 0.3f, k.gate, next.Jitter / Mathf.Max(0.01f, k.aboveEntryRatio))
                        : Mathf.Lerp(0.10f, 0.40f, next.Jitter);
                    next.Value = Beatable(f * p, p);
                }
                if (next.Kind != GenEntityKind.Bomber) power += next.Value;
                visited.Add(next.Id);
                firstFight = false;
            }

            // Node không tới được trong lượt mẫu: để Power vào, trả về để LevelGenerator ghi lý do KHÔNG ĐẠT.
            var unvisited = ordered.Where(n => n.Id != map.GoalId && !visited.Contains(n.Id)).Select(n => n.Id).ToList();
            foreach (var id in unvisited.Where(id => map.Nodes[id].IsCombat))
                map.Nodes[id].Value = powerIn;

            BuffRv(map, k, powerIn);
            return unvisited;
        }

        // Tường = Power tới ở lượt kém nhất của người chơi khôn / độ dư; enemy khác ≥ Power tới thật thì hạ về 95%.
        // Trả true nếu có node đổi > 5%.
        public static bool Refine(GenMap map, GenScore s, int powerIn, GenKnobs k)
        {
            var old = map.Nodes.Values.ToDictionary(n => n.Id, n => n.Value);
            foreach (var n in map.Nodes.Values.Where(n => n.IsCombat))
            {
                if (!s.ArrivalMin.TryGetValue("0:" + n.Id, out int a)) continue;
                if (n.Role == GenRole.Wall)
                    n.Value = Beatable(a / k.margin, a);
                else if (n.Value >= a)
                    n.Value = Beatable(0.95f * a, a);
            }

            BuffRv(map, k, powerIn);
            return map.Nodes.Values.Any(n => Mathf.Abs(n.Value - old[n.Id]) > Mathf.Max(1, 0.05f * old[n.Id]));
        }

        // BuffRV ~×1,4 Buff thường, luôn > Buff lớn nhất và ≤ ×1,6 ([[rv-buff-above-normal]]).
        private static void BuffRv(GenMap map, GenKnobs k, int powerIn)
        {
            var buffs = map.Nodes.Values.Where(n => n.Kind == GenEntityKind.Buff).ToList();
            if (buffs.Count == 0) return;
            int maxBuff = buffs.Max(n => n.Value);
            float avg = (float)buffs.Average(n => n.Value);
            int lo = maxBuff + 1;
            int hi = Mathf.Max(lo, Mathf.FloorToInt(1.6f * maxBuff));
            foreach (var n in map.Nodes.Values.Where(n => n.Kind == GenEntityKind.BuffRv))
                n.Value = Mathf.Clamp(Int(1.4f * avg), lo, hi);
        }

        // Node chưa đi, kề node đã đi (hoặc cổng teleport cùng cặp), không bị sương che khi chưa có trigger.
        private static IEnumerable<GenNode> Available(GenMap map, HashSet<string> visited, HashSet<int> triggers)
        {
            var fogged = new HashSet<string>(map.Fogs.Where(f => !triggers.Contains(f.TriggerId)).SelectMany(f => f.NodeIds));
            var result = new List<GenNode>();
            foreach (var id in visited.ToList())
            {
                var node = map.Nodes[id];
                var links = new List<string>(node.Neighbors);
                if (node.Kind == GenEntityKind.Teleport)
                    links.AddRange(map.Nodes.Values.Where(o => o != node && o.Kind == GenEntityKind.Teleport && o.TeleportPairId == node.TeleportPairId).Select(o => o.Id));
                foreach (var other in links)
                {
                    if (visited.Contains(other) || fogged.Contains(other)) continue;
                    var n = map.Nodes[other];
                    if (!result.Contains(n)) result.Add(n);
                }
            }

            return result.OrderBy(n => GenGraphBuilder.Number(n.Id));
        }

        private static float Trap(GenKnobs k, float jitter) => Mathf.Lerp(k.trap.x, k.trap.y, jitter);

        private static int Int(float v) => Mathf.Max(1, Mathf.RoundToInt(v));

        // Thắng khi Power > enemy: luôn < Power lúc đánh.
        private static int Beatable(float v, int power) => Mathf.Clamp(Int(v), 1, Mathf.Max(1, power - 1));
    }
}
