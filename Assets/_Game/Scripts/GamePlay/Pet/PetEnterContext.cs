using System.Collections.Generic;
using HeroTower.Camera;
using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Player;
using UnityEngine;

namespace HeroTower.Pet
{
    public sealed class PetEnterContext
    {
        public PetEnterContext(
            PlayerController player,
            int phaseIndex,
            IReadOnlyList<EnemyEntity> enemies,
            IReadOnlyList<TrapEntity> traps,
            CameraController camera = null)
        {
            Player = player;
            PhaseIndex = phaseIndex;
            Enemies = enemies;
            Traps = traps;
            Camera = camera;
        }

        public static PetEnterContext FromMap(MapController map, PlayerController player, int phaseIndex,
            CameraController camera = null)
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

            return new PetEnterContext(player, phaseIndex, enemies, traps, camera);
        }

        public PlayerController Player { get; }
        public int PhaseIndex { get; }
        public bool IsFirstPhase => PhaseIndex == 0;
        public IReadOnlyList<EnemyEntity> Enemies { get; }
        public IReadOnlyList<TrapEntity> Traps { get; }
        public CameraController Camera { get; }
    }

    public sealed class PetReviveContext
    {
        public PetReviveContext(PlayerController player, CameraController camera, Vector3 followPosition)
        {
            Player = player;
            Camera = camera;
            FollowPosition = followPosition;
        }

        public PlayerController Player { get; }
        public CameraController Camera { get; }
        public Vector3 FollowPosition { get; }
    }
}
