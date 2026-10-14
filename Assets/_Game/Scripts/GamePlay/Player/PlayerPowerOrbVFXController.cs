using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Entities;
using UnityEngine;

namespace HeroTower.Player
{
    public class PlayerPowerOrbVFXController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TrailRenderer orbPrefab;
        [SerializeField] private Transform orbParent;
        [SerializeField] private Transform targetOverride;

        [Header("Motion")]
        [SerializeField, Min(0f)] private float sourceOffsetY = 0.35f;
        [SerializeField, Min(0f)] private float liftOffsetY = 6.5f;
        [SerializeField, Min(0f)] private float riseDuration = 0.22f;
        [SerializeField, Min(0f)] private float holdDelay = 0.1f;
        [SerializeField, Min(0f)] private float flyDuration = 0.42f;
        [SerializeField, Min(0f)] private float targetOffsetY = 2f;
        [SerializeField, Min(0f)] private float curveDropY = 0.85f;
        [SerializeField, Min(0f)] private float curveSideOffset = 0.25f;
        [SerializeField, Min(0f)] private float orbSpacing = 0.18f;

        [Header("Ease")]
        [SerializeField] private Ease riseEase = Ease.OutCubic;
        [SerializeField] private Ease flyEase = Ease.InCubic;

        private bool _isInitialized;
        private ObjectPool<TrailRenderer> _pool;

        private void Start()
        {
            InitObjectPool();
        }

        private void InitObjectPool()
        {
            if (!_isInitialized)
            {
                _isInitialized = true;
                _pool = new ObjectPool<TrailRenderer>(orbPrefab, orbParent, 3);
            }
        }

        public async UniTask PlayCollectAsync(
            EnemyEntity source,
            Transform fallbackTarget,
            CancellationToken ct)
        {
            if (source == null)
                return;

            var orbCount = source.PowerOrbCount;
            if (orbCount <= 0)
                return;

            if (orbPrefab == null)
            {
                GameLogger.LogWarning("[PlayerPowerOrbVFXController] Missing orbPrefab.");
                return;
            }

            var tasks = new List<UniTask>(orbCount);
            var sourcePosition = source.PowerOrbSpawnPosition + Vector3.up * sourceOffsetY;

            for (var i = 0; i < orbCount; i++)
                tasks.Add(PlayOrbAsync(sourcePosition, fallbackTarget, null, i, orbCount, ct));

            await UniTask.WhenAll(tasks);
        }

        // Hạt bay từ vị trí cho trước tới đích cố định (Last Resort: số Power → kiếm đỏ), không cộng targetOffsetY.
        public async UniTask PlayTransferAsync(Vector3 from, Vector3 to, int orbCount, CancellationToken ct)
        {
            if (orbCount <= 0)
                return;

            if (orbPrefab == null)
            {
                GameLogger.LogWarning("[PlayerPowerOrbVFXController] Missing orbPrefab.");
                return;
            }

            var tasks = new List<UniTask>(orbCount);
            for (var i = 0; i < orbCount; i++)
                tasks.Add(PlayOrbAsync(from, null, to, i, orbCount, ct));

            await UniTask.WhenAll(tasks);
        }

        public async UniTask PlayCollectAsync(
            IReadOnlyList<EnemyEntity> sources,
            Transform fallbackTarget,
            CancellationToken ct)
        {
            if (sources == null || sources.Count == 0)
                return;

            var tasks = new List<UniTask>();

            for (var i = 0; i < sources.Count; i++)
            {
                var source = sources[i];
                if (source == null)
                    continue;

                tasks.Add(PlayCollectAsync(source, fallbackTarget, ct));
            }

            if (tasks.Count > 0)
                await UniTask.WhenAll(tasks);
        }

        private async UniTask PlayOrbAsync(
            Vector3 sourcePosition,
            Transform fallbackTarget,
            Vector3? fixedTarget,
            int orbIndex,
            int orbCount,
            CancellationToken ct)
        {
            var parent = orbParent != null ? orbParent : transform.parent;
            var instance = GetTrailObj();
            var instanceTransform = instance.transform;
            var initialScale = instanceTransform.localScale;
            var startPosition = sourcePosition + GetOrbSpreadOffset(orbIndex, orbCount);
            var liftedPosition = startPosition + Vector3.up * liftOffsetY;
            Tween activeTween = null;
            
            try
            {
                instanceTransform.position = startPosition;
                instanceTransform.localScale = initialScale;

                SetTrailEmission(instance, false, clear: true);
                instance.gameObject.SetActive(true);
                SetTrailEmission(instance, true, clear: true);

                activeTween = instanceTransform
                    .DOMove(liftedPosition, riseDuration)
                    .SetEase(riseEase);
                await activeTween.ToUniTask(cancellationToken: ct);
                activeTween = null;

                if (holdDelay > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(holdDelay), cancellationToken: ct);

                var targetPosition = fixedTarget ?? GetTargetPosition(fallbackTarget);
                var path = BuildFlyPath(liftedPosition, targetPosition);

                activeTween = instanceTransform
                    .DOPath(path, flyDuration, PathType.CatmullRom)
                    .SetEase(flyEase);
                await activeTween.ToUniTask(cancellationToken: ct);
                activeTween = null;

                SetTrailEmission(instance, false, clear: false);
            }
            catch (OperationCanceledException)
            {
                activeTween?.Kill();
                throw;
            }
            finally
            {
                if (instance != null)
                {
                    _pool.Release(instance);
                }
            }
        }

        private TrailRenderer GetTrailObj()
        {
            if(_pool == null) InitObjectPool();

            if (_pool == null) return null;
            return _pool.Get();
        }

        private Vector3 GetTargetPosition(Transform fallbackTarget)
        {
            var target = targetOverride != null ? targetOverride : fallbackTarget;
            if (target == null)
                return transform.position;

            return target.position + Vector3.up * targetOffsetY;
        }

        private Vector3[] BuildFlyPath(Vector3 startPosition, Vector3 targetPosition)
        {
            var mid = Vector3.Lerp(startPosition, targetPosition, 0.55f);
            var side = targetPosition.x >= startPosition.x ? 1f : -1f;
            mid.x += side * curveSideOffset;
            mid.y -= curveDropY;

            return new[]
            {
                startPosition,
                mid,
                targetPosition
            };
        }

        private Vector3 GetOrbSpreadOffset(int orbIndex, int orbCount)
        {
            if (orbCount <= 1 || orbSpacing <= 0f)
                return Vector3.zero;

            var centeredIndex = orbIndex - (orbCount - 1) * 0.5f;
            return new Vector3(centeredIndex * orbSpacing, Mathf.Abs(centeredIndex) * orbSpacing * 0.25f, 0f);
        }

        private static void SetTrailEmission(TrailRenderer trail, bool emitting, bool clear)
        {
            if (trail == null)
                return;

            trail.emitting = emitting;
            if (clear)
                trail.Clear();
        }
    }
}
