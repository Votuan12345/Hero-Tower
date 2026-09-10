using System.Collections.Generic;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Map;
using Cysharp.Threading.Tasks;
using System.Threading;

public class DoorEntity : BaseEntity, ILeverTriggerable
{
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

    /// <summary>Hook cho animation Closed→Opened. No-op cho tới khi wiring visual thật.</summary>
    public virtual UniTask PlayOpenVisualAsync(CancellationToken ct) => UniTask.CompletedTask;
}