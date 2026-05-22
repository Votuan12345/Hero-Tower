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

        [Header("Anim Duration (Phase 1 stub)")]
        [SerializeField] protected float attackDuration = 0.5f;
        [SerializeField] protected float hurtDuration   = 0.3f;
        [SerializeField] protected float dieDuration    = 0.6f;

        protected int _power;
        protected EnemyDataSO _enemyData;

        // ─── Init ────────────────────────────────────────────────────────────────

        public virtual void Initialize(EnemyDataSO data, MapNode node, int overridePower = -1)
        {
            base.Initialize(data);
            _enemyData = data;
            _power     = overridePower > 0 ? overridePower : data.power;

            UpdateCurrentPowerText();
            MapController.Current?.RegisterEntity(node, this);
        }

        // ─── Combat ──────────────────────────────────────────────────────────────
        
        public void FaceTarget(Vector3 targetPosition)
        {
            bool targetIsRight = targetPosition.x <= transform.position.x;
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
            PlayDeathAnimation();
        }

        protected virtual void PlayDeathAnimation()
        {
            // TODO Phase 2: play anim → callback → pool release
            gameObject.SetActive(false);
        }

        // ─── Async Anim Stubs (Phase 1) ──────────────────────────────────────────

        public virtual async UniTask PlayAttackAsync(CancellationToken ct)
        {
            // TODO Phase 2: animator.SetTrigger("Attack"), await AnimationEventReceiver
            GameLogger.Log($"[EnemyEntity] PlayAttackAsync stub — {name}");
            await UniTask.Delay(TimeSpan.FromSeconds(attackDuration), cancellationToken: ct);
        }

        public virtual async UniTask PlayHurtAsync(CancellationToken ct)
        {
            // TODO Phase 2: animator.SetTrigger("Hurt"), await AnimationEventReceiver
            GameLogger.Log($"[EnemyEntity] PlayHurtAsync stub — {name}");
            await UniTask.Delay(TimeSpan.FromSeconds(hurtDuration), cancellationToken: ct);
        }

        public virtual async UniTask PlayDieAsync(CancellationToken ct)
        {
            // TODO Phase 2: animator.SetTrigger("Die"), await AnimationEventReceiver
            GameLogger.Log($"[EnemyEntity] PlayDieAsync stub — {name}");
            await UniTask.Delay(TimeSpan.FromSeconds(dieDuration), cancellationToken: ct);
        }
    }
}