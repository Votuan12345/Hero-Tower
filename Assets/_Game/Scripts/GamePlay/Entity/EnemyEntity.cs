using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Entities
{
    public class EnemyEntity : BaseEntity
    {
        public override EntityType EntityType => EntityType.Enemy;
        public override int Power => _power;

        protected int _power;
        protected EnemyDataSO _enemyData;
        protected EnemySpineAnimator _spineAnimator;

        // ─── Init ────────────────────────────────────────────────────────────────
        public virtual void Initialize(EnemyDataSO data, MapNode node, int overridePower = -1)
        {
            base.Initialize(data);
            _enemyData     = data;
            _power         = overridePower > 0 ? overridePower : data.power;
            _spineAnimator = GetComponent<EnemySpineAnimator>();

            _spineAnimator?.ResetToIdle();
            UpdateCurrentPowerText();
            MapController.Current?.RegisterEntity(node, this);
        }

        // ─── Combat ──────────────────────────────────────────────────────────────
        public void FaceTarget(Vector3 targetPosition)
        {
            bool targetIsRight = targetPosition.x >= transform.position.x;
            SetFacing(targetIsRight);
        }

        [Button("Test Enemy Dead")]
        public virtual void OnDefeated()
        {
            EventBus<EnemyDefeatedEvent>.Raise(new EnemyDefeatedEvent
            {
                NodeId      = OccupiedNode?.NodeId,
                PowerGained = _power
            });
            
            OnRemoved();
            DiableGameObject();
        }

        protected virtual void DiableGameObject()
        {
            gameObject.SetActive(false);
        }

        public override void SetFacing(bool faceRight)
        {
            base.SetFacing(faceRight);
            
            _spineAnimator?.SetFaceRight(faceRight);
        }

        // ─── Async Anim ──────────────────────────────────────────────────────────
        public virtual UniTask PlayAttackAsync(CancellationToken ct) =>
            _spineAnimator != null
                ? _spineAnimator.PlayAttackAsync(ct)
                : UniTask.Delay(TimeSpan.FromSeconds(0.5f), cancellationToken: ct);

        public virtual UniTask PlayHurtAsync(CancellationToken ct) =>
            _spineAnimator != null
                ? _spineAnimator.PlayHurtAsync(ct)
                : UniTask.Delay(TimeSpan.FromSeconds(0.3f), cancellationToken: ct);

        public virtual async UniTask PlayDieAsync(CancellationToken ct)
        {
            if (_spineAnimator != null)
                await _spineAnimator.PlayDieAsync(ct);
            else
                await UniTask.Delay(TimeSpan.FromSeconds(0.6f), cancellationToken: ct);
        }
    }
}