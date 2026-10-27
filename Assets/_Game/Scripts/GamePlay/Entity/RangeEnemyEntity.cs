using Cysharp.Threading.Tasks;
using Game.Core;
using HeroTower.Core;
using HeroTower.Map;
using HeroTower.Player;
using HeroTower.Shared;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.Serialization;

namespace HeroTower.Entities
{
    public class RangeEnemyEntity : EnemyEntity
    {
        [Header("Bow Visual (Projectile mode)")]
        [SerializeField] private GameObject idleArrow;
        [SerializeField] private Transform moveArrow;
        [SerializeField] private Vector3 flyArrowPos;

        [Header("Aim (Projectile / CastProjectile mode)")]
        [SerializeField] private SpineAimController aimController;

        private CancellationTokenSource _visualCts;
        private GameObject _worldTargetVfxInstance;
        private int _rangeAttackDamageOverride = -1;
        private UniTask _wakeVisualTask = UniTask.CompletedTask;

        public override EntityType EntityType => EntityType.RangeEnemy;
        public bool IsAwake { get; private set; }

        private static readonly List<RangeEnemyEntity> _active = new();

        private RangeEnemyDataSO _rangeData;
        private ObjectPool<ArrowProjectile> _projectilePool;

        private RangeEnemySpineAnimator RangeAnimator => _spineAnimator as RangeEnemySpineAnimator;

        private Vector3 ProjectileSpawnPosition =>
            moveArrow != null ? moveArrow.position : transform.position;

        internal int AwakeAttackRadius =>
            _rangeData != null ? Mathf.Max(1, _rangeData.awakeAttackRadius) : 2;
        public void SetRangeAttackDamageOverride(int value) => _rangeAttackDamageOverride = value;

        public int RangeAttackDamage
        {
            get
            {
                if (_rangeAttackDamageOverride >= 0) return _rangeAttackDamageOverride;
                if (_rangeData != null && _rangeData.rangeAttackDamage >= 0) return _rangeData.rangeAttackDamage;
                return Power;
            }
        }
        public override void Initialize(EnemyDataSO data, MapNode node, int overridePower = -1, int order = 0, float stopOffsetOverride = -1f)
        {
            base.Initialize(data, node, overridePower, order, stopOffsetOverride);

            _rangeData = data as RangeEnemyDataSO;
            if (_rangeData == null)
                GameLogger.LogError($"RangeEnemyEntity '{data.entityId}' requires a RangeEnemyDataSO (got {data.GetType().Name}).");

            IsAwake = false;
            _wakeVisualTask = UniTask.CompletedTask;
            _rangeAttackDamageOverride = -1;
            _visualCts?.Cancel();
            _visualCts?.Dispose();
            _visualCts = new CancellationTokenSource();

            ShowIdleArrow(false);
            ShowFlyArrow(false);

            if (!_active.Contains(this))
                _active.Add(this);

            RangeAnimator?.PlaySleep();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            _active.Remove(this);
            IsAwake = false;
            _visualCts?.Cancel();
            _visualCts?.Dispose();
            _visualCts = null;

            if (_worldTargetVfxInstance != null)
                _worldTargetVfxInstance.SetActive(false);
        }

        public static List<RangeEnemyEntity> ResolveAttackersOnArrival(MapNode playerNode)
        {
            List<RangeEnemyEntity> attackers = null;

            foreach (var enemy in _active)
            {
                if (enemy == null || !enemy.IsActive) continue;

                var radius = enemy.AwakeAttackRadius;
                var hopDistance = GetHopDistance(enemy.OccupiedNode, playerNode, radius);

                var withinEngagementZone = hopDistance <= radius;             
                var isAttackTrigger = hopDistance >= 1 && hopDistance <= radius; 

                if (isAttackTrigger)
                {
                    if (!enemy.IsAwake)
                    {
                        enemy.IsAwake = true;
                        enemy.BeginWakeVisual();
                    }
                    attackers ??= new List<RangeEnemyEntity>();
                    attackers.Add(enemy);
                }
                else if (!withinEngagementZone && enemy.IsAwake)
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
            PlayResleepAsync().Forget();
        }

        private async UniTaskVoid PlayResleepAsync()
        {
            var token = _visualCts?.Token ?? CancellationToken.None;
            try
            {
                if (RangeAnimator != null)
                    await RangeAnimator.PlayResleepAsync(token);
                else
                    RangeAnimator?.PlaySleep();
            }
            catch (OperationCanceledException)
            {
            }
        }

        // Player vào thẳng node của Range Enemy (hop 0 → ResolveAttackersOnArrival không đánh thức):
        // đang ngủ thì dậy trước rồi mới xoay theo player / vào combat.
        public UniTask EnsureAwakeAsync()
        {
            if (!IsAwake)
            {
                IsAwake = true;
                BeginWakeVisual();
            }

            return _wakeVisualTask;
        }

        private void BeginWakeVisual()
        {
            var token = _visualCts?.Token ?? CancellationToken.None;
            _wakeVisualTask = PlayWakeupVisualAsync(token).Preserve();
        }

        private async UniTask PlayWakeupVisualAsync(CancellationToken token)
        {
            try
            {
                if (RangeAnimator != null)
                    await RangeAnimator.PlayWakeupAsync(token);
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>BFS hop-distance thuan tren MapNode.Neighbors, khong quan tam IsBlocked. Tra ve int.MaxValue neu vuot maxDepth.</summary>
        internal static int GetHopDistance(MapNode from, MapNode to, int maxDepth)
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

        /// <param name="groundPosition">Vi tri chan target - dung cho FaceTarget va WorldTargetVFX.</param>
        /// <param name="aimPosition">Diem ngam/diem projectile bay toi (center cua target).</param>
        public async UniTask PlayRangeAttackAsync(
            Vector3 groundPosition,
            Vector3 aimPosition,
            Func<RangeEnemyEntity, CancellationToken, UniTask> onHit,
            CancellationToken ct)
        {
            FaceTarget(groundPosition);

            try
            {
                await _wakeVisualTask;

                UniTask HandleArrivedAsync(CancellationToken hitCt) =>
                    onHit != null ? onHit(this, hitCt) : UniTask.CompletedTask;

                if (_rangeData != null && _rangeData.attackMode == RangeAttackMode.WorldTargetVFX)
                {
                    await PlayCastAttackAsync(groundPosition, HandleArrivedAsync, ct);
                }
                else if (_rangeData != null && _rangeData.attackMode == RangeAttackMode.CastProjectile)
                {
                    aimController?.BeginAim(aimPosition);
                    await PlayCastProjectileAttackAsync(aimPosition, HandleArrivedAsync, ct);
                }
                else
                {
                    aimController?.BeginAim(aimPosition);
                    await PlayArcherAttackAsync(aimPosition, HandleArrivedAsync, ct);
                }
            }
            catch (OperationCanceledException)
            {
                RangeAnimator?.PlayIdle();
                ShowIdleArrow(false);
                ShowFlyArrow(false);
                throw;
            }
            finally
            {
                aimController?.EndAim();
            }
        }

        private async UniTask PlayArcherAttackAsync(
            Vector3 targetPosition,
            Func<CancellationToken, UniTask> onArrived,
            CancellationToken ct)
        {
            AudioManager.Instance?.PlayEnemyAttack(AudioProfileId);
            PlayAttackVFX(ct); // attackVFXs local trong vfxSlot (neu GD co config them), chay song song

            ShowIdleArrow(false);
            ShowFlyArrow(false);

            var animator = RangeAnimator;
            var flightStarted = false;
            UniTask flightTask = UniTask.CompletedTask;

            void OnArrowAppear() => ShowIdleArrow(true);

            void OnArrowReleased()
            {
                if (flightStarted) return;
                flightStarted = true;

                ShowIdleArrow(false);
                ShowFlyArrow(true);
                flightTask = FireArrowAndImpactAsync(targetPosition, onArrived, ct);
            }

            if (animator != null)
                await animator.PlayBowAttackAsync(ct, OnArrowAppear, OnArrowReleased);
            else
                await PlayAttackAsync(ct); // fallback neu khong co RangeEnemySpineAnimator

            // Fallback: Spine asset chua duoc setup event "arrow_release" -> tu ban sau khi anim xong,
            // tranh im lang khong bao gio kich hoat
            if (!flightStarted)
                OnArrowReleased();

            await flightTask;
        }

        private void ShowIdleArrow(bool show)
        {
            if (idleArrow != null) idleArrow.SetActive(show);
        }

        private void ShowFlyArrow(bool show)
        {
            if (moveArrow != null) moveArrow.gameObject.SetActive(show);
        }

        private async UniTask PlayCastAttackAsync(
            Vector3 targetPosition,
            Func<CancellationToken, UniTask> onArrived,
            CancellationToken ct)
        {
            var animator = RangeAnimator;

            AudioManager.Instance?.PlayEnemyAttack(AudioProfileId);
            PlayAttackVFX(ct);

            if (animator != null)
                await animator.PlayCastHoldAsync(ct);
            else
                await PlayAttackAsync(ct);

            await PlayWorldTargetVfxAttackAsync(targetPosition, onArrived, ct);

            if (animator != null)
                animator.PlayIdle();
        }

        private async UniTask PlayCastProjectileAttackAsync(
            Vector3 targetPosition,
            Func<CancellationToken, UniTask> onArrived,
            CancellationToken ct)
        {
            var animator = RangeAnimator;

            AudioManager.Instance?.PlayEnemyAttack(AudioProfileId);
            PlayAttackVFX(ct);

            if (animator != null)
                await animator.PlayCastHoldAsync(ct); // giữ pose giơ trượng, không cần spine event như bow
            else
                await PlayAttackAsync(ct);

            ShowIdleArrow(false);
            ShowFlyArrow(true);

            await FireArrowAndImpactAsync(targetPosition, onArrived, ct); // reuse y hệt Projectile mode: pool, FlyToAsync, impact VFX

            if (animator != null)
                animator.PlayIdle();
        }

        private float ResolveImpactDelay()
        {
            var hitEvents = GetAttackHitEvents();
            return hitEvents != null && hitEvents.Count > 0
                ? Mathf.Max(0f, hitEvents[0]?.delay ?? AttackHitEvent.DefaultDelay)
                : AttackHitEvent.DefaultDelay;
        }

        private GameObject GetOrCreateWorldTargetVfxInstance(RangeEnemyWorldVFXAttack config)
        {
            if (config?.vfxPrefab == null)
                return null;

            if (_worldTargetVfxInstance == null)
            {
                _worldTargetVfxInstance = Instantiate(config.vfxPrefab, null);
                _worldTargetVfxInstance.SetActive(false);
            }

            return _worldTargetVfxInstance;
        }

        private async UniTask FireArrowAndImpactAsync(
            Vector3 targetPosition,
            Func<CancellationToken, UniTask> onArrived,
            CancellationToken ct)
        {
            var prefab = _rangeData?.rangeProjectilePrefab;

            if (prefab != null)
            {
                var pool = GetOrCreateProjectilePool(prefab);
                var projectile = pool.Get();

                projectile.transform.localPosition = flyArrowPos;
                projectile.transform.localScale = idleArrow.transform.localScale;
                projectile.transform.localRotation = Quaternion.identity;

                moveArrow.transform.position = idleArrow.transform.position;
                moveArrow.transform.rotation = idleArrow.transform.rotation;

                // Qua sat: bo duong bay, hit ngay luc tha (tranh mui ten quay dau bay nguoc).
                if (projectile.IsPointBlank(transform.position, targetPosition))
                {
                    pool.Release(projectile);
                }
                else
                {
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
            }

            PlayImpactVfxAt(targetPosition); 

            if (onArrived != null)
                await onArrived(ct);
        }

        private ObjectPool<ArrowProjectile> GetOrCreateProjectilePool(ArrowProjectile prefab)
        {
            if (_projectilePool == null)
            {
                var parent = moveArrow != null ? moveArrow : transform;
                _projectilePool = new ObjectPool<ArrowProjectile>(prefab, parent, prewarm: 1);
            }
            return _projectilePool;
        }

        private void PlayImpactVfxAt(Vector3 targetPosition)
        {
            var config = _rangeData?.worldTargetVfx;
            var instance = GetOrCreateWorldTargetVfxInstance(config);
            if (instance == null) return;

            var spawnPosition = targetPosition + config.worldOffset;
            instance.transform.SetPositionAndRotation(spawnPosition, Quaternion.Euler(config.localRotation));
            instance.transform.localScale = config.localScale;

            instance.SetActive(false);
            instance.SetActive(true);
        }

        private async UniTask PlayWorldTargetVfxAttackAsync(
            Vector3 targetPosition,
            Func<CancellationToken, UniTask> onArrived,
            CancellationToken ct)
        {
            PlayImpactVfxAt(targetPosition);

            var impactDelay = ResolveImpactDelay();
            if (impactDelay > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(impactDelay), cancellationToken: ct);

            ct.ThrowIfCancellationRequested();

            if (onArrived != null)
                await onArrived(ct);
        }
    }
}