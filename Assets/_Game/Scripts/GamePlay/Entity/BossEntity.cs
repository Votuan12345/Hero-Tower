using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using UnityEngine;

namespace HeroTower.Entities
{
    public class BossEntity : EnemyEntity
    {
        public override EntityType EntityType => EntityType.Boss;

        [Header("Boss Anim Duration (Phase 1 stub)")]
        [SerializeField] private float roarDuration  = 1f;
        [SerializeField] private float chestDuration = 1.5f;

        private BossEntityDataSO _bossData;

        public void Initialize(BossEntityDataSO data, MapNode node, int overridePower = -1)
        {
            base.Initialize(data, node, overridePower);
            _bossData = data;
        }

        public override void OnDefeated()
        {
            EventBus<BossDefeatedEvent>.Raise(new BossDefeatedEvent
            {
                BossId      = _bossData != null ? _bossData.entityId : string.Empty,
                NodeId      = OccupiedNode?.NodeId,
                PowerGained = _power
            });

            OnRemoved();
            PlayDeathAnimation();
        }

        // ─── Boss-only Async Anim Stubs ───────────────────────────────────────────

        public async UniTask PlayRoarAsync(CancellationToken ct)
        {
            // TODO Phase 2: animator.SetTrigger("Roar"), await AnimationEventReceiver
            GameLogger.Log($"[BossEntity] PlayRoarAsync stub — {name}");
            await UniTask.Delay(TimeSpan.FromSeconds(roarDuration), cancellationToken: ct);
        }

        public async UniTask PlayChestAsync(CancellationToken ct)
        {
            // TODO Phase 2: animator.SetTrigger("Chest"), await AnimationEventReceiver
            GameLogger.Log($"[BossEntity] PlayChestAsync stub — {name}");
            await UniTask.Delay(TimeSpan.FromSeconds(chestDuration), cancellationToken: ct);
        }
    }
}