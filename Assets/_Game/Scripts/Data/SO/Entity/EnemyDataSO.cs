using UnityEngine;

namespace HeroTower.Entities
{
    [CreateAssetMenu(fileName = "Enemy_", menuName = "HeroTower/Entities/Enemy")]
    public class EnemyDataSO : EntityDataSO
    {
        [Header("Combat")]
        [Min(1)]
        public int power = 1;
    }

    [CreateAssetMenu(fileName = "Boss_", menuName = "HeroTower/Entities/Boss")]
    public class BossEntityDataSO : EnemyDataSO
    {
    }
}
