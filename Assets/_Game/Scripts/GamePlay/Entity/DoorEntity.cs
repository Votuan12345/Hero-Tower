using System.Collections.Generic;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Map;
using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine;
using Spine.Unity;
using Game.Core;

public class DoorEntity : BaseEntity, ILeverTriggerable
{
    [SerializeField] private SkeletonAnimation skeletonAnimation;

    private const string ANIM_CLOSED = "cua_dong";
    private const string ANIM_OPENED = "cua_mo";

    public override EntityType EntityType => EntityType.Door;
    public override int Power => 0;

    public bool IsOpened { get; private set; }
    public override bool IsBlocked => base.IsBlocked && !IsOpened;
    public override bool IsHardBlocking => IsBlocked;

    private LeverTriggerGroup _triggerGroup;
    private bool _isSubscribed;

    public void Initialize(EntityDataSO data, MapNode node, List<int> requiredTriggerIds, float stopOffsetOverride = -1f)
    {
        base.Initialize(data, stopOffsetOverride);

        IsOpened = false;
        _triggerGroup = new LeverTriggerGroup(requiredTriggerIds);

        if (!_isSubscribed)
        {
            EventBus<LeverActivatedEvent>.Subscribe(HandleLeverActivated);
            _isSubscribed = true;
        }

        MapController.Current?.RegisterEntity(node, this);
        PlayClosedVisual();
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        if (_isSubscribed)
        {
            EventBus<LeverActivatedEvent>.Unsubscribe(HandleLeverActivated);
            _isSubscribed = false;
        }
    }

    private void HandleLeverActivated(LeverActivatedEvent evt) => OnLeverActivated(evt.TriggerId);

    public void OnLeverActivated(int triggerId)
    {
        if (IsOpened) return;
        if (_triggerGroup != null && _triggerGroup.RegisterActivation(triggerId))
            Open();
    }

    public void Open()
    {
        if (IsOpened) return;
        IsOpened = true;
    }

    public virtual UniTask PlayOpenVisualAsync(CancellationToken ct)
        => SpineAnimationUtility.PlayOneShotAsync(skeletonAnimation, ANIM_OPENED, ct);

    public virtual void PlayClosedVisual() => SpineAnimationUtility.TryPlayLoop(skeletonAnimation, ANIM_CLOSED);
}