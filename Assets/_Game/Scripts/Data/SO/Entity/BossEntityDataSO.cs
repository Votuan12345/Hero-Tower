using UnityEngine;

namespace HeroTower.Entities
{
    [CreateAssetMenu(fileName = "Boss_", menuName = "HeroTower/Entities/Boss")]
    public class BossEntityDataSO : EnemyDataSO
    {
        public bool isMale = true;
    }
}