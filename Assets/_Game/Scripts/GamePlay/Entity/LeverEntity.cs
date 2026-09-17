using Cysharp.Threading.Tasks;
using Game.Core;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using Spine.Unity;
using System.Threading;
using UnityEngine;

namespace HeroTower.Entities
{
    public class LeverEntity : BaseEntity
    {
        [SerializeField] private SkeletonAnimation skeletonAnimation;

        protected const string ANIM_OFF = "off";
        protected const string ANIM_ON = "on";

        public override EntityType EntityType => EntityType.Lever;
        public override int Power => 0;

        public int TriggerId { get; private set; }
        public bool IsActivated { get; private set; }

        public override bool IsBlocked => base.IsBlocked && !IsActivated;

        public void Initialize(EntityDataSO data, MapNode node, int triggerId, float stopOffsetOverride = -1f)
        {
            base.Initialize(data, stopOffsetOverride);

            TriggerId = triggerId;
            IsActivated = false;

            MapController.Current?.RegisterEntity(node, this);
            PlayOffVisual();
        }

        public async UniTask ActivateAsync(CancellationToken ct)
        {
            if (IsActivated) return;
            IsActivated = true;

            await PlayActivateVisualAsync(ct);

            EventBus<LeverActivatedEvent>.Raise(new LeverActivatedEvent
            {
                TriggerId = TriggerId,
                NodeId = OccupiedNode?.NodeId
            });
        }

        public virtual UniTask PlayActivateVisualAsync(CancellationToken ct) 
            => SpineAnimationUtility.PlayOneShotAsync(skeletonAnimation, ANIM_ON, ct);

        public virtual void PlayOffVisual()
        {
            SpineAnimationUtility.TryPlayLoop(skeletonAnimation, ANIM_OFF);
        }
    }
}