using System.Collections.Generic;
using System.Linq;
using HeroTower.Editor.PowerBalancer;

namespace HeroTower.Editor.LevelGenerator
{
    // Vai trò enemy theo graph (spec §8.1). Ưu tiên: Wall > Bait > Blocker > Gate > Deep.
    public static class GenRoles
    {
        public static void Assign(GenMap map, BalancePhase phase)
        {
            foreach (var node in map.Nodes.Values)
                node.Role = GenRole.None;

            var combat = map.Nodes.Values.Where(n => n.IsCombat).ToList();
            var mandatory = BalanceProgression.MandatoryEnemyNodes(phase);

            string wall = map.Nodes[map.GoalId].IsCombat ? map.GoalId : mandatory.LastOrDefault();
            if (wall != null) map.Nodes[wall].Role = GenRole.Wall;

            foreach (var id in BalanceProgression.OpeningEnemies(phase))
                SetIfFree(map, id, GenRole.Bait);

            if (wall != null)
            {
                foreach (var id in BalanceProgression.Predecessors(phase, wall))
                    SetIfFree(map, id, GenRole.Blocker);
            }

            var dist = GenGraphBuilder.Distances(map, false);
            foreach (var node in combat.Where(n => n.Role == GenRole.None))
            {
                bool afterHub = node.Neighbors.Any(h => map.Nodes[h].Neighbors.Count >= 3
                                                        && dist.TryGetValue(h, out int dh) && dist.TryGetValue(node.Id, out int dn) && dh < dn);
                node.Role = afterHub ? GenRole.Gate : GenRole.Deep;
            }
        }

        private static void SetIfFree(GenMap map, string id, GenRole role)
        {
            if (map.Nodes.TryGetValue(id, out var node) && node.IsCombat && node.Role == GenRole.None)
                node.Role = role;
        }
    }
}
