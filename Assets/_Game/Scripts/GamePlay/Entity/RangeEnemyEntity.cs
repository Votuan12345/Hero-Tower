using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Map;
using HeroTower.Player;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Entities
{
    public class RangeEnemyEntity : EnemyEntity
    {
        [Header("Range Attack")]
        [SerializeField] private Transform projectileSpawnPoint;

        public override EntityType EntityType => EntityType.RangeEnemy;
        public bool IsAwake { get; private set; }

        private static readonly List<RangeEnemyEntity> _active = new();

        private RangeEnemyDataSO _rangeData;
        private ObjectPool<ArrowProjectile> _projectilePool;

        private RangeEnemySpineAnimator RangeAnimator => _spineAnimator as RangeEnemySpineAnimator;

        private Vector3 ProjectileSpawnPosition =>
            projectileSpawnPoint != null ? projectileSpawnPoint.position : transform.position;

        private int AwakeAttackRadius =>
            _rangeData != null ? Mathf.Max(1, _rangeData.awakeAttackRadius) : 2;

        // ─── Init ────────────────────────────────────────────────────────────────
        public override void Initialize(EnemyDataSO data, MapNode node, int overridePower = -1, int order = 0, float stopOffsetOverride = -1f)
        {
            base.Initialize(data, node, overridePower, order, stopOffsetOverride);

            _rangeData = data as RangeEnemyDataSO;
            if (_rangeData == null)
                GameLogger.LogError($"RangeEnemyEntity '{data.entityId}' requires a RangeEnemyDataSO (got {data.GetType().Name}).");

            IsAwake = false;

            if (!_active.Contains(this))
                _active.Add(this);

            RangeAnimator?.PlaySleep();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            _active.Remove(this);
            IsAwake = false;
        }

        // ─── Detection (static, called from PlayerMovementController tren moi lan Player den node) ─
        public static List<RangeEnemyEntity> ResolveAttackersOnArrival(MapNode playerNode)
        {
            List<RangeEnemyEntity> attackers = null;

            foreach (var enemy in _active)
            {
                if (enemy == null || !enemy.IsActive) continue;

                var radius = enemy.AwakeAttackRadius;
                var hopDistance = GetHopDistance(enemy.OccupiedNode, playerNode, radius);
                var inRange = hopDistance >= 1 && hopDistance <= radius;

                if (inRange)
                {
                    enemy.IsAwake = true;
                    attackers ??= new List<RangeEnemyEntity>();
                    attackers.Add(enemy);
                }
                else if (enemy.IsAwake)
                {
                    enemy.SetSleep();
                }
            }

            return attackers;
        }

        private void SetSleep()
        {
            if (!IsAwake) return;
            IsAwake = false;
            RangeAnimator?.PlaySleep();
        }

        /// <summary>BFS hop-distance thuan tren MapNode.Neighbors, khong quan tam IsBlocked. Tra ve int.MaxValue neu vuot maxDepth.</summary>
        private static int GetHopDistance(MapNode from, MapNode to, int maxDepth)
        {
            if (from == null || to == null) return int.MaxValue;
            if (from == to) return 0;

            var visited = new HashSet<MapNode> { from };
            var frontier = new List<MapNode> { from };

            for (var depth = 1; depth <= maxDepth; depth++)
            {
                var next = new List<MapNode>();
                foreach (var node in frontier)
                {
                    if (node == null) continue;

                    foreach (var neighbor in node.Neighbors)
                    {
                        if (neighbor == null || !visited.Add(neighbor)) continue;
                        if (neighbor == to) return depth;
                        next.Add(neighbor);
                    }
                }
                frontier = next;
            }

            return int.MaxValue;
        }

        // ─── Attack ──────────────────────────────────────────────────────────────
        /// <summary>Chay song song anim attack (tai dung EnemyEntity.PlayAttackAsync) va projectile bay toi targetPosition. onHit duoc goi dung luc projectile den dich.</summary>
        public async UniTask PlayRangeAttackAsync(
            Vector3 targetPosition,
            Func<RangeEnemyEntity, CancellationToken, UniTask> onHit,
            CancellationToken ct)
        {
            FaceTarget(targetPosition);

            UniTask HandleArrivedAsync(CancellationToken hitCt) =>
                onHit != null ? onHit(this, hitCt) : UniTask.CompletedTask;

            await UniTask.WhenAll(
                PlayAttackAsync(ct),
                FireProjectileAsync(targetPosition, HandleArrivedAsync, ct));
        }

        private async UniTask FireProjectileAsync(
            Vector3 targetPosition,
            Func<CancellationToken, UniTask> onArrived,
            CancellationToken ct)
        {
            var prefab = _rangeData?.rangeProjectilePrefab;

            if (prefab != null)
            {
                var pool = GetOrCreateProjectilePool(prefab);
                var projectile = pool.Get();
                projectile.transform.position = ProjectileSpawnPosition;
                projectile.gameObject.SetActive(true);

                try
                {
                    await projectile.FlyToAsync(
                        targetPosition,
                        _rangeData.trajectoryType,
                        _rangeData.projectileFlightDurationOverride,
                        ct);
                }
                finally
                {
                    pool.Release(projectile);
                }
            }

            if (onArrived != null)
                await onArrived(ct);
        }

        private ObjectPool<ArrowProjectile> GetOrCreateProjectilePool(ArrowProjectile prefab)
        {
            if (_projectilePool == null)
            {
                var parent = projectileSpawnPoint != null ? projectileSpawnPoint : transform;
                _projectilePool = new ObjectPool<ArrowProjectile>(prefab, parent, prewarm: 1);
            }

            return _projectilePool;
        }
    }
}