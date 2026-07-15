using UnityEngine;

namespace HeroTower.Entities
{
    [CreateAssetMenu(fileName = "TeleportGate_", menuName = "HeroTower/Entities/Teleport Gate Data")]
    public class TeleportGateDataSO : EntityDataSO
    {
        public int teleportPairId;
    }
}