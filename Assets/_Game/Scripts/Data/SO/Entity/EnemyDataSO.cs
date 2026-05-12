using Sirenix.OdinInspector;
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
        [Header("Boss Tracking")]
        [InfoBox("bossId phải unique across toàn bộ game. Dùng để track defeat và demotion.")]
        public string bossId;

        [Header("Demotion")]
        [Min(1)]
        [Tooltip("Power khi boss bị demote thành normal bot ở level sau.")]
        public int demotedPower = 1;

        [Tooltip("Animation clip riêng cho death khi đang ở dạng demoted.")]
        public AnimationClip demotedDeathAnimation;

        [Tooltip("Sprite khác khi ở dạng demoted (optional).")]
        public Sprite demotedIcon;
    }
}
