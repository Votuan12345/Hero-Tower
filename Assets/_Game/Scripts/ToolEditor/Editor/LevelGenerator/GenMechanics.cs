using System;
using System.Collections.Generic;
using System.Linq;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Editor.LevelGenerator
{
    // Đặt đích, cơ chế và loại entity cho từng node (spec §7). Không xếp được thì ghi Failures, không throw.
    public static class GenMechanics
    {
        private enum Mech { Teleport, Fog, Door, Range, Bomber, BombTrap, RewardRoom, BuffRv }

        public static void Place(GenMap map, GenRequest request, LevelGeneratorConfigSO cfg, System.Random rng)
        {
            var goal = request.Goal != GenGoal.Auto ? request.Goal
                : rng.NextDouble() is var g && g < 0.5 ? GenGoal.Boss : g < 0.8 ? GenGoal.EndRoom : GenGoal.Princess;
            map.LevelType = goal switch { GenGoal.Boss => LevelType.Boss, GenGoal.Princess => LevelType.SaveTheGirl, _ => LevelType.Normal };
            map.Theme = request.Theme ?? (EnemyTheme)rng.Next(3);
            map.Nodes[map.GoalId].Kind = goal switch { GenGoal.Boss => GenEntityKind.Boss, GenGoal.Princess => GenEntityKind.Princess, _ => GenEntityKind.EndRoom };

            // Đích không phải Boss: enemy chắn ngay trước đích (vai trò tường ở GenRoles).
            if (goal != GenGoal.Boss)
            {
                foreach (var id in map.Nodes[map.GoalId].Neighbors)
                {
                    if (id != map.StartId) map.Nodes[id].Kind = GenEntityKind.Enemy;
                }
            }

            int n = map.Nodes.Count;
            var counts = new Dictionary<Mech, (int count, bool forced)>();
            foreach (Mech m in Enum.GetValues(typeof(Mech)))
                counts[m] = Resolve(m, Requested(request, m), cfg, rng, n);

            // Ngân sách: luôn chừa enemy ≥ 30% số node.
            // Quá ngân sách: bỏ bớt cơ chế Tự động trước (tốn node nhất trước), cơ chế bật cứng thì giữ nguyên.
            int minEnemies = Mathf.Max(2, Mathf.RoundToInt(0.3f * (n - 1)));
            foreach (var m in new[] { Mech.Teleport, Mech.Door, Mech.Fog, Mech.RewardRoom, Mech.Bomber, Mech.BuffRv, Mech.BombTrap, Mech.Range })
            {
                while (!counts[m].forced && counts[m].count > 0 && Budget(counts) + minEnemies > Free(map).Count)
                    counts[m] = (counts[m].count - 1, false);
            }

            if (Budget(counts) + minEnemies > Free(map).Count)
            {
                map.Failures.Add($"Không đủ node cho cơ chế đã bật: cần {Budget(counts)} node cơ chế + {minEnemies} enemy, chỉ có {Free(map).Count} node trống.");
                return;
            }

            int trigger = 1;
            Repeat(map, counts[Mech.Teleport], "Teleport", k => PlaceTeleport(map, k, rng));
            Repeat(map, counts[Mech.Door], "Cửa + Cần gạt", _ => PlaceDoor(map, trigger++, rng));
            Repeat(map, counts[Mech.Fog], "Sương mù", _ => PlaceFog(map, trigger++, rng));
            Repeat(map, counts[Mech.Range], "Range", _ => PlaceOn(map, GenEntityKind.Range, NotLeaf, rng));
            Repeat(map, counts[Mech.Bomber], "Bomber", _ => PlaceOn(map, GenEntityKind.Bomber, NotLeaf, rng));
            Repeat(map, counts[Mech.BombTrap], "Bomb trap", _ => PlaceOn(map, GenEntityKind.BombTrap, NotLeaf, rng));
            var depth = GenGraphBuilder.Distances(map, false);
            float maxDepth = Mathf.Max(1, depth.Values.Max());
            Repeat(map, counts[Mech.RewardRoom], "RewardRoom", _ =>
                PlaceOn(map, rng.NextDouble() < 1 / 3.0 ? GenEntityKind.Ambush : GenEntityKind.RewardRoom,
                    node => depth[node.Id] / maxDepth >= 0.6f, rng) || PlaceOn(map, GenEntityKind.RewardRoom, _ => true, rng));
            Repeat(map, counts[Mech.BuffRv], "BuffRV", _ => PlaceOn(map, GenEntityKind.BuffRv, _ => true, rng));
            if (map.Failed) return;

            int buffs = Mathf.RoundToInt(0.16f * n);
            for (int i = 0; i < buffs && Free(map).Count > minEnemies; i++)
                PlaceOn(map, GenEntityKind.Buff, _ => true, rng);

            foreach (var node in Free(map))
                node.Kind = GenEntityKind.Enemy;
        }

        private static int Budget(Dictionary<Mech, (int count, bool forced)> c) =>
            c[Mech.Teleport].count * 2 + c[Mech.Door].count * 2 + c[Mech.Fog].count + c[Mech.Range].count + c[Mech.Bomber].count
            + c[Mech.BombTrap].count + c[Mech.RewardRoom].count + c[Mech.BuffRv].count;

        private static int Requested(GenRequest r, Mech m) => m switch
        {
            Mech.Teleport => r.Teleports,
            Mech.Fog => r.Fogs,
            Mech.Door => r.Doors,
            Mech.Range => r.Ranges,
            Mech.Bomber => r.Bombers,
            Mech.BombTrap => r.BombTraps,
            Mech.RewardRoom => r.RewardRooms,
            _ => r.BuffRvs
        };

        // -1 = Tự động: bốc theo autoChance rồi lấy lượng thường gặp của GD (spec §7.1).
        private static (int, bool) Resolve(Mech m, int requested, LevelGeneratorConfigSO cfg, System.Random rng, int n)
        {
            if (requested >= 0) return (requested, requested > 0);
            if (rng.NextDouble() >= cfg.autoChance[(int)m]) return (0, false);
            if (n < 10 && m is Mech.Teleport or Mech.Fog or Mech.Door) return (0, false);
            return m switch
            {
                Mech.Teleport => (rng.Next(1, 3), false),
                Mech.Bomber => (2, false),
                Mech.RewardRoom => (rng.Next(1, 3), false),
                _ => (1, false)
            };
        }

        private static void Repeat(GenMap map, (int count, bool forced) c, string label, Func<int, bool> place)
        {
            for (int k = 1; k <= c.count; k++)
            {
                if (place(k)) continue;
                if (c.forced) map.Failures.Add($"Không đặt được {label} thứ {k}.");
                return;
            }
        }

        private static List<GenNode> Free(GenMap map) =>
            map.Nodes.Values.Where(x => x.Id != map.StartId && x.Kind == GenEntityKind.None)
                .OrderBy(x => GenGraphBuilder.Number(x.Id)).ToList();

        private static bool NotLeaf(GenNode node) => node.Neighbors.Count > 1;

        private static bool PlaceOn(GenMap map, GenEntityKind kind, Func<GenNode, bool> filter, System.Random rng)
        {
            var options = Free(map).Where(filter).ToList();
            if (options.Count == 0) return false;
            options[rng.Next(options.Count)].Kind = kind;
            return true;
        }

        // Ít nhất 1 đầu ở ngõ cụt, hai đầu cách nhau ≥ 3 bước.
        private static bool PlaceTeleport(GenMap map, int pair, System.Random rng)
        {
            var free = Free(map);
            var leaves = free.Where(x => x.Neighbors.Count == 1).ToList();
            while (leaves.Count > 0)
            {
                var a = leaves[rng.Next(leaves.Count)];
                leaves.Remove(a);
                var dist = GenGraphBuilder.DistancesFrom(map, a.Id, false, null);
                var far = free.Where(x => x != a && dist.TryGetValue(x.Id, out int d) && d >= 3).ToList();
                if (far.Count == 0) continue;
                var leafFar = far.Where(x => x.Neighbors.Count == 1).ToList();
                var b = leafFar.Count > 0 && rng.NextDouble() < 0.5 ? leafFar[rng.Next(leafFar.Count)] : far[rng.Next(far.Count)];
                foreach (var end in new[] { a, b })
                {
                    end.Kind = GenEntityKind.Teleport;
                    end.TeleportPairId = pair;
                }

                return true;
            }

            return false;
        }

        // Cửa đặt trên node bắt buộc; Lever tới được khi cửa còn đóng (spec §7.2).
        private static bool PlaceDoor(GenMap map, int trigger, System.Random rng)
        {
            var depth = GenGraphBuilder.Distances(map, true);
            float maxDepth = Mathf.Max(1, depth.Values.Max());
            var mandatory = Free(map).Where(x => !GenGraphBuilder.DistancesFrom(map, map.StartId, true, new[] { x.Id }).ContainsKey(map.GoalId)).ToList();
            var deep = mandatory.Where(x => depth.TryGetValue(x.Id, out int d) && d / maxDepth >= 0.5f).ToList();
            foreach (var door in (deep.Count > 0 ? deep : mandatory).OrderBy(_ => rng.Next()))
            {
                var reach = GenGraphBuilder.DistancesFrom(map, map.StartId, true, new[] { door.Id });
                var levers = Free(map).Where(x => x != door && reach.ContainsKey(x.Id) && reach[x.Id] >= 2).ToList();
                if (levers.Count == 0) continue;
                var leafLevers = levers.Where(x => x.Neighbors.Count == 1).ToList();
                var lever = leafLevers.Count > 0 ? leafLevers[rng.Next(leafLevers.Count)] : levers[rng.Next(levers.Count)];
                door.Kind = GenEntityKind.Door;
                door.RequiredTriggerIds.Add(trigger);
                lever.Kind = GenEntityKind.Lever;
                lever.LeverTriggerId = trigger;
                return true;
            }

            return false;
        }

        // Cụm 2–3 node liền nhau; Lever tới được khi cả sương lẫn mọi cửa còn đóng.
        private static bool PlaceFog(GenMap map, int trigger, System.Random rng)
        {
            var doors = map.Nodes.Values.Where(x => x.Kind == GenEntityKind.Door).Select(x => x.Id).ToList();
            var seeds = Free(map).OrderBy(_ => rng.Next()).ToList();
            foreach (var seed in seeds)
            {
                int size = rng.Next(2, 4);
                var cluster = new List<string> { seed.Id };
                foreach (var id in seed.Neighbors.OrderBy(_ => rng.Next()))
                {
                    var other = map.Nodes[id];
                    if (cluster.Count >= size) break;
                    if (other.Id == map.StartId || other.Id == map.GoalId || map.Fogs.Any(f => f.NodeIds.Contains(id))) continue;
                    if (other.Kind is GenEntityKind.Door or GenEntityKind.Lever or GenEntityKind.Teleport) continue;
                    cluster.Add(id);
                }

                if (cluster.Count < 2 || map.Fogs.Any(f => f.NodeIds.Contains(seed.Id))) continue;
                // Không khoá chéo: lever của mọi vùng sương phải tới được khi tất cả sương + cửa đều đóng.
                var closed = cluster.Concat(doors).Concat(map.Fogs.SelectMany(f => f.NodeIds)).ToList();
                var reach = GenGraphBuilder.DistancesFrom(map, map.StartId, true, closed);
                bool oldLeversOk = map.Fogs.All(f => map.Nodes.Values.Any(x => x.Kind == GenEntityKind.Lever && x.LeverTriggerId == f.TriggerId && reach.ContainsKey(x.Id)));
                if (!oldLeversOk) continue;
                var levers = Free(map).Where(x => !cluster.Contains(x.Id) && reach.ContainsKey(x.Id) && reach[x.Id] >= 1).ToList();
                if (levers.Count == 0) continue;
                var lever = levers[rng.Next(levers.Count)];
                lever.Kind = GenEntityKind.Lever;
                lever.LeverTriggerId = trigger;
                map.Fogs.Add(new GenFog { NodeIds = cluster, TriggerId = trigger });
                return true;
            }

            return false;
        }
    }
}
