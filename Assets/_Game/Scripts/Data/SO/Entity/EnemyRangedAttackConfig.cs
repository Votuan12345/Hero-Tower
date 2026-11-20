using System;
using HeroTower.Player;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Entities
{
    public enum EnemyAttackStyle
    {
        Melee,
        Ranged
    }

    [Serializable]
    public class EnemyRangedAttackConfig
    {
        public RangeAttackMode attackMode = RangeAttackMode.Projectile;

        [ShowIf(nameof(IsProjectileMode))]
        public ArrowProjectile projectilePrefab;

        [ShowIf(nameof(IsProjectileMode))]
        public ProjectileTrajectoryType trajectoryType = ProjectileTrajectoryType.Straight;

        [ShowIf(nameof(IsProjectileMode)), Min(0f)]
        public float flightDurationOverride;

        [Tooltip("VFX tại vị trí mục tiêu: WorldTargetVFX = hiệu ứng chính; Projectile/CastProjectile = hiệu ứng phụ lúc trúng (để trống = không có).")]
        public RangeEnemyWorldVFXAttack worldTargetVfx = new();

        public bool IsProjectileMode => attackMode is RangeAttackMode.Projectile or RangeAttackMode.CastProjectile;
    }
}
