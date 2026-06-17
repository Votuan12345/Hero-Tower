using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Entities
{
    [CreateAssetMenu(fileName = "Enemy_", menuName = "HeroTower/Entities/Enemy")]
    public class EnemyDataSO : EntityDataSO
    {
        [Header("Combat")]
        [Min(1)]
        public int power = 1;

        [Tooltip("Cac moc enemy gay hurt cho player trong mot animation attack.")]
        public List<AttackHitEvent> attackHitEvents = new();

        [Tooltip("VFX attack sinh vao EnemyEntity vfxSlot, bat theo delay khi enemy attack.")]
        public List<EnemyAttackVFXConfig> attackVFXs = new();
    }
    
    [System.Serializable]
    public class EnemyAttackVFXConfig
    {
        [Tooltip("Dung cho EnemyDataSO: prefab se duoc sinh vao vfxSlot mot lan.")]
        public GameObject vfxPrefab;

        [Tooltip("Local position cua VFX khi sinh vao vfxSlot.")]
        public Vector3 offset;
        public float delay;
        public Vector3 rotation;
        public Vector3 localScale = Vector3.one;
    }
}
