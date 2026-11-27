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
        private CancellationTokenSource _visualCts;
        private int _rangeAttackDamageOverride = -1;
        private UniTask _wakeVisualTask = UniTask.CompletedTask;

        public override EntityType EntityType => EntityType.RangeEnemy;
        public bool IsAwake { get; private set; }

        private static readonly List<RangeEnemyEntity> _active = new();

        private RangeEnemyDataSO _rangeData;

        private RangeEnemySpineAnimator RangeAnimator => _spineAnimator as RangeEnemySpineAnimator;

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

        public UniTask PlayRangeAttackAsync(
            Vector3 groundPosition,
            Vector3 aimPosition,
            Func<RangeEnemyEntity, CancellationToken, UniTask> onHit,
            CancellationToken ct)
        {
            return PlayRangedAttackAsync(groundPosition, aimPosition,
                (_, hitCt) => onHit != null ? onHit(this, hitCt) : UniTask.CompletedTask, ct);
        }

        public override async UniTask PlayRangedAttackAsync(
            Vector3 groundPosition,
            Vector3 aimPosition,
            Func<EnemyEntity, CancellationToken, UniTask> onHit,
            CancellationToken ct)
        {
            FaceTarget(groundPosition);
            await _wakeVisualTask;
            await base.PlayRangedAttackAsync(groundPosition, aimPosition, onHit, ct);
        }
    }
}