using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using UnityEngine;

namespace HeroTower.Entities
{
    public class PrincessEntity : BaseEntity
    {
        public override EntityType EntityType => EntityType.Princess;
        public override int Power => 0;

        [Header("Anim Duration (Phase 1 stub)")]
        [SerializeField] private float scaredDuration = 0.5f;

        // ─── Init ────────────────────────────────────────────────────────────────
        public void Initialize(PrincessDataSO data, MapNode node)
        {
            base.Initialize(data);
            MapController.Current?.RegisterEntity(node, this);
            PlayScaredLoop();
        }

        // ─── Rescue ──────────────────────────────────────────────────────────────
        public void Rescue()
        {
            if (!IsActive) return;

            EventBus<PrincessRescuedEvent>.Raise(new PrincessRescuedEvent
            {
                NodeId = OccupiedNode?.NodeId
            });

            OnRemoved();
        }

        // ─── Async Anim Stubs ─────────────────────────────────────────────────────
        public void PlayScaredLoop()
        {
            // TODO Phase 2: Spine SetAnimation("scared", false)
            GameLogger.Log("[Princess] PlayScaredAsync stub");
            //await UniTask.Delay(TimeSpan.FromSeconds(scaredDuration), cancellationToken: ct);
        }

        public void PlayDanceLoop()
        {
            // TODO Phase 2: Spine SetAnimation("dance", true)
            GameLogger.Log("[Princess] PlayDanceLoop stub");
        }
    }
}