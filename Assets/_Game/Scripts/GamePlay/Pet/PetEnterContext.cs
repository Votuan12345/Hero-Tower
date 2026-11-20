using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Player;

namespace HeroTower.Pet
{
    public sealed class PetEnterContext
    {
        public PetEnterContext(
            PlayerController player,
            int phaseIndex,
            IReadOnlyList<EnemyEntity> enemies,
            IReadOnlyList<TrapEntity> traps)
        {
            Player = player;
            PhaseIndex = phaseIndex;
            Enemies = enemies;
            Traps = traps;
        }

        public static PetEnterContext FromMap(MapController map, PlayerController player, int phaseIndex)
        {
            var enemies = new List<EnemyEntity>();
            var traps = new List<TrapEntity>();

            if (map != null)
            {
                foreach (var node in map.GetAllNodes())
                {
                    if (node == null) continue;

                    foreach (var entity in node.Entities)
                    {
                        if (entity is EnemyEntity { IsActive: true } enemy) enemies.Add(enemy);
                        else if (entity is TrapEntity { IsActive: true } trap) traps.Add(trap);
                    }
                }
            }

            return new PetEnterContext(player, phaseIndex, enemies, traps);
        }

        public PlayerController Player { get; }
        public int PhaseIndex { get; }
        public bool IsFirstPhase => PhaseIndex == 0;
        public IReadOnlyList<EnemyEntity> Enemies { get; }
        public IReadOnlyList<TrapEntity> Traps { get; }
    }
}
