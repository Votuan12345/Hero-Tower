using UnityEngine;
using HeroTower.Player;
using HeroTower.Shared;
using Sirenix.OdinInspector;

namespace HeroTower.Entities
{
    public enum RangeAttackMode
    {
        Projectile,
        WorldTargetVFX,
        CastProjectile
    }

    [CreateAssetMenu(fileName = "RangeEnemy_", menuName = "HeroTower/Entities/Range Enemy")]
    public class RangeEnemyDataSO : EnemyDataSO
    {
        [Header("Range Attack")]
        [Min(1)]
        public int awakeAttackRadius = 2;

        [Tooltip("Sát thương gây ra khi bắn ranged attack. -1 = dùng Power làm sát thương (giữ behavior cũ).")]
        public int rangeAttackDamage = -1;

        public RangeAttackMode attackMode = RangeAttackMode.Projectile;

        [Header("Projectile Mode (VD: cung ten)")]
        [ShowIf(nameof(IsProjectileMode))]
        public ArrowProjectile rangeProjectilePrefab;
        [ShowIf(nameof(IsProjectileMode))]
        public ProjectileTrajectoryType trajectoryType = ProjectileTrajectoryType.Straight;
        [ShowIf(nameof(IsProjectileMode))]
        [Min(0f)]
        public float projectileFlightDurationOverride = 0f;

        [Header("Impact VFX (dung chung ca 2 mode)")]
        [Tooltip("VFX tai vi tri Player luc don tan cong 'tram tro': WorldTargetVFX mode = chinh hieu ung chinh (thien thach); Projectile mode = hieu ung phu luc mui ten cam trung (de trong = khong co).")]
        public RangeEnemyWorldVFXAttack worldTargetVfx = new();

        private bool IsProjectileMode => attackMode == RangeAttackMode.Projectile || attackMode == RangeAttackMode.CastProjectile; // NEW — CastProjectile cũng cần prefab/trajectory/duration
        private bool IsWorldTargetMode => attackMode == RangeAttackMode.WorldTargetVFX;
    }

    [System.Serializable]
    public class RangeEnemyWorldVFXAttack
    {
        [Tooltip("VFX spawn dung vi tri hien tai cua Player, khong phai offset theo Enemy.")]
        public GameObject vfxPrefab;

        public Vector3 worldOffset;
        public Vector3 localRotation;
        public Vector3 localScale = Vector3.one;

        [Tooltip("0 = khong tu Destroy - VFX tu lo vong doi cua no (Stop Action). > 0 = tu Destroy sau tung nay giay.")]
        public float autoDestroyAfter = 0f;
    }
}