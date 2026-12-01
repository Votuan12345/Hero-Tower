using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using HeroTower.Player;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Entities
{
    // Phần hình ảnh của đòn đánh xa (anim bắn, đạn, VFX trúng). Luật đánh nằm ở EnemyEntity / PlayerAttackState.
    public class EnemyRangedAttack : MonoBehaviour
    {
        [Header("Projectile")]
        [Tooltip("Mũi tên lắp sẵn trên tay, hiện từ event arrow_appear tới lúc bắn. Súng/trượng để trống.")]
        [SerializeField] private GameObject idleArrow;
        [Tooltip("Gốc bay của đạn (parent của pool projectile).")]
        [SerializeField] private Transform moveArrow;
        [SerializeField] private Vector3 flyArrowPos;

        [Header("Aim (Projectile / CastProjectile)")]
        [SerializeField] private SpineAimController aimController;

        private ObjectPool<ArrowProjectile> _projectilePool;
        private ArrowProjectile _poolPrefab;
        private GameObject _worldTargetVfxInstance;

        public void ResetVisuals()
        {
            ShowIdleArrow(false);
            ShowFlyArrow(false);
        }

        private void OnDisable()
        {
            if (_worldTargetVfxInstance != null)
                _worldTargetVfxInstance.SetActive(false);
        }

        public async UniTask PlayAsync(
            EnemySpineAnimator animator,
            EnemyRangedAttackConfig config,
            Vector3 groundPosition,
            Vector3 aimPosition,
            float impactDelay,
            Func<CancellationToken, UniTask> onArrived,
            CancellationToken ct)
        {
            try
            {
                switch (config.attackMode)
                {
                    case RangeAttackMode.WorldTargetVFX:
                        await PlayCastAsync(animator, config, groundPosition, impactDelay, onArrived, ct);
                        break;
                    case RangeAttackMode.CastProjectile:
                        aimController?.BeginAim(aimPosition);
                        await PlayCastProjectileAsync(animator, config, aimPosition, onArrived, ct);
                        break;
                    default:
                        aimController?.BeginAim(aimPosition);
                        await PlayShootAsync(animator, config, aimPosition, onArrived, ct);
                        break;
                }
            }
            catch (OperationCanceledException)
            {
                animator?.PlayIdle();
                ResetVisuals();
                throw;
            }
            finally
            {
                aimController?.EndAim();
            }
        }

        private async UniTask PlayShootAsync(
            EnemySpineAnimator animator,
            EnemyRangedAttackConfig config,
            Vector3 targetPosition,
            Func<CancellationToken, UniTask> onArrived,
            CancellationToken ct)
        {
            ResetVisuals();

            var flightStarted = false;
            var flightTask = UniTask.CompletedTask;

            void OnArrowAppear() => ShowIdleArrow(true);

            void OnArrowReleased()
            {
                if (flightStarted) return;
                flightStarted = true;
                aimController?.HoldAim();

                ShowIdleArrow(false);
                ShowFlyArrow(true);
                flightTask = FireAndImpactAsync(config, targetPosition, onArrived, ct);
            }

            var animTask = animator != null
                ? animator.PlayShootAsync(ct, OnArrowAppear, OnArrowReleased)
                : UniTask.CompletedTask;

            if (config.fallbackReleaseDelay > 0f)
                await UniTask.WhenAll(animTask, ReleaseAfterAsync(config.fallbackReleaseDelay, OnArrowReleased, ct));
            else
                await animTask;

            // Spine chưa có event arrow_release và không đặt fallbackReleaseDelay → bắn sau khi anim xong.
            if (!flightStarted)
                OnArrowReleased();

            await flightTask;
        }

        private static async UniTask ReleaseAfterAsync(float delay, Action release, CancellationToken ct)
        {
            await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: ct);
            release();
        }

        private async UniTask PlayCastAsync(
            EnemySpineAnimator animator,
            EnemyRangedAttackConfig config,
            Vector3 targetPosition,
            float impactDelay,
            Func<CancellationToken, UniTask> onArrived,
            CancellationToken ct)
        {
            if (animator != null)
                await animator.PlayCastHoldAsync(ct);

            PlayImpactVfxAt(config, targetPosition);

            if (impactDelay > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(impactDelay), cancellationToken: ct);

            ct.ThrowIfCancellationRequested();

            if (onArrived != null)
                await onArrived(ct);

            animator?.PlayIdle();
        }

        private async UniTask PlayCastProjectileAsync(
            EnemySpineAnimator animator,
            EnemyRangedAttackConfig config,
            Vector3 targetPosition,
            Func<CancellationToken, UniTask> onArrived,
            CancellationToken ct)
        {
            if (animator != null)
                await animator.PlayCastHoldAsync(ct);

            ShowIdleArrow(false);
            ShowFlyArrow(true);

            await FireAndImpactAsync(config, targetPosition, onArrived, ct);

            animator?.PlayIdle();
        }

        private async UniTask FireAndImpactAsync(
            EnemyRangedAttackConfig config,
            Vector3 targetPosition,
            Func<CancellationToken, UniTask> onArrived,
            CancellationToken ct)
        {
            var prefab = config.projectilePrefab;

            if (prefab != null)
            {
                var pool = GetOrCreateProjectilePool(prefab);

                // Đặt gốc bay trước khi Get() bật đạn: đạn bật ở chỗ cũ rồi bị dời đi trong cùng khung
                // thì particle world-space (rateOverDistance) phun cả vệt sáng dọc quãng dịch chuyển.
                if (moveArrow != null && idleArrow != null)
                {
                    moveArrow.position = idleArrow.transform.position;
                    moveArrow.rotation = idleArrow.transform.rotation;
                }

                var projectile = pool.Get();
                PlaceAtLaunch(projectile);

                // Quá sát: bỏ đường bay, trúng ngay lúc nhả (tránh mũi tên quay đầu bay ngược).
                if (projectile.IsPointBlank(transform.position, targetPosition))
                {
                    pool.Release(projectile);
                }
                else
                {
                    projectile.gameObject.SetActive(true);

                    // Gốc đạn bám bone (vd. nòng súng) thì tách ra lúc bay, không thì cú giật súng kéo lệch đường bay.
                    var poolParent = projectile.transform.parent;
                    var flightParent = GetFlightParent(poolParent);
                    if (flightParent != poolParent)
                        projectile.transform.SetParent(flightParent, true);

                    try
                    {
                        await projectile.FlyToAsync(targetPosition, config.trajectoryType,
                            config.flightDurationOverride, ct);
                    }
                    finally
                    {
                        if (flightParent != poolParent)
                            projectile.transform.SetParent(poolParent, false);
                        PlaceAtLaunch(projectile);
                        pool.Release(projectile);
                    }
                }
            }

            PlayImpactVfxAt(config, targetPosition);

            if (onArrived != null)
                await onArrived(ct);
        }

        private void PlaceAtLaunch(ArrowProjectile projectile)
        {
            projectile.transform.localPosition = flyArrowPos;
            projectile.transform.localScale = idleArrow != null ? idleArrow.transform.localScale : Vector3.one;
            projectile.transform.localRotation = Quaternion.identity;
        }

        private Transform GetFlightParent(Transform poolParent)
        {
            var result = poolParent;
            for (var t = poolParent; t != null && t != transform; t = t.parent)
            {
                if (t.GetComponent<BoneFollower>() != null)
                    result = t.parent;
            }

            return result;
        }

        private ObjectPool<ArrowProjectile> GetOrCreateProjectilePool(ArrowProjectile prefab)
        {
            if (_projectilePool == null || _poolPrefab != prefab)
            {
                _poolPrefab = prefab;
                _projectilePool = new ObjectPool<ArrowProjectile>(prefab, moveArrow != null ? moveArrow : transform,
                    prewarm: 1);
            }

            return _projectilePool;
        }

        private void PlayImpactVfxAt(EnemyRangedAttackConfig config, Vector3 targetPosition)
        {
            var vfx = config.worldTargetVfx;
            if (vfx?.vfxPrefab == null) return;

            if (_worldTargetVfxInstance == null)
            {
                _worldTargetVfxInstance = Instantiate(vfx.vfxPrefab, null);
                _worldTargetVfxInstance.SetActive(false);
            }

            _worldTargetVfxInstance.transform.SetPositionAndRotation(targetPosition + vfx.worldOffset,
                Quaternion.Euler(vfx.localRotation));
            _worldTargetVfxInstance.transform.localScale = vfx.localScale;

            _worldTargetVfxInstance.SetActive(false);
            _worldTargetVfxInstance.SetActive(true);
        }

        private void ShowIdleArrow(bool show)
        {
            if (idleArrow != null) idleArrow.SetActive(show);
        }

        private void ShowFlyArrow(bool show)
        {
            if (moveArrow != null) moveArrow.gameObject.SetActive(show);
        }
    }
}
