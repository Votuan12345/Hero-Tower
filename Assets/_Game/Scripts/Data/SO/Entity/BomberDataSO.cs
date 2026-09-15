using UnityEngine;

namespace HeroTower.Entities
{
    [CreateAssetMenu(fileName = "Bomber_", menuName = "HeroTower/Entities/Bomber")]
    public class BomberDataSO : EnemyDataSO
    {
        [Header("Bomb")]
        [Tooltip("Thoi gian dem nguoc truoc khi bomb no (giay).")]
        [Min(0.1f)]
        public float explosionDelaySeconds = 15f;

        [Tooltip("Ban kinh gay damage khi bomb no (world unit, mac dinh). Co the override rieng tung Bomber qua EntityEntry.")]
        [Min(0.1f)]
        public float explosionRadius = 3f;
    }
}