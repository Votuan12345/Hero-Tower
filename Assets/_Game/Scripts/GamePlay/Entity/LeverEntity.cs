using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using System.Threading;

namespace HeroTower.Entities
{
    public class LeverEntity : BaseEntity
    {
        public override EntityType EntityType => EntityType.Lever;
        public override int Power => 0;

        public int TriggerId { get; private set; }
        public bool IsActivated { get; private set; }

        /// <summary>Sau khi activate, node hết bị block — path phía sau tự mở lại
        /// qua MapReachability/GodGuidesPathfinder mà không cần sửa gì ở 2 hệ đó.</summary>
        public override bool IsBlocked => base.IsBlocked && !IsActivated;

        public void Initialize(EntityDataSO data, MapNode node, int triggerId, float stopOffsetOverride = -1f)
        {
            base.Initialize(data, stopOffsetOverride);

            TriggerId = triggerId;
            IsActivated = false;

            MapController.Current?.RegisterEntity(node, this);
        }

        public void Activate()
        {
            if (IsActivated) return;
            IsActivated = true;

            EventBus<LeverActivatedEvent>.Raise(new LeverActivatedEvent
            {
                TriggerId = TriggerId,
                NodeId = OccupiedNode?.NodeId
            });
        }

        /// <summary>Hook cho animation Off→On (Spine/Animator). No-op cho tới khi wiring visual thật.</summary>
        public virtual UniTask PlayActivateVisualAsync(CancellationToken ct) => UniTask.CompletedTask;
    }
}