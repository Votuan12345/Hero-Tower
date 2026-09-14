using UnityEngine;
using HeroTower.Player;
using HeroTower.Shared;

namespace HeroTower.Entities
{
    [CreateAssetMenu(fileName = "RangeEnemy_", menuName = "HeroTower/Entities/Range Enemy")]
    public class RangeEnemyDataSO : EnemyDataSO
    {
        [Header("Range Attack")]
        [Min(1)]
        [Tooltip("Pham vi (so Node, tinh theo hop-distance thuan tren graph, khong quan tam IsBlocked) de Range Enemy Awake va tan cong Player.")]
        public int awakeAttackRadius = 2;

        [Tooltip("Projectile bay ve phia Player khi tan cong (mui ten/chuong luc). De trong = khong co visual bay, van tinh sat thuong ngay sau khi anim attack chay xong.")]
        public ArrowProjectile rangeProjectilePrefab;

        [Tooltip("Kieu quy dao bay cua projectile.")]
        public ProjectileTrajectoryType trajectoryType = ProjectileTrajectoryType.Straight;

        [Min(0f)]
        [Tooltip("0 = tu tinh duration theo flySpeed cua projectile prefab (giong ArrowProjectile.FlyToAsync mac dinh).")]
        public float projectileFlightDurationOverride = 0f;
    }
}