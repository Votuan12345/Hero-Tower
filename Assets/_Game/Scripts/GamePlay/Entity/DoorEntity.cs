using UnityEngine;
using HeroTower.Core;
using Spine.Unity;
using HeroTower.Entities;
using HeroTower.Map;
using System.Collections.Generic;
using HeroTower.Events;
using Cysharp.Threading.Tasks;
using Game.Core;
using System.Threading;
using DG.Tweening;

public class DoorEntity : BaseEntity, ILeverTriggerable
{
    [SerializeField] private SkeletonAnimation skeletonAnimation;
    [SerializeField, Min(0.1f)] private float gateSortingCrossoverRadius = 1f;

    [Header("Phase Exit Portal")]
    // Cửa < Portal < Khung trái. KHÔNG kéo portal/khung vào renderers hay effectFloorRenderers — order đặt trong SetOrderSorting.
    [SerializeField] private Renderer portalRenderer;
    [SerializeField] private Renderer frameRenderer;
    [SerializeField, Min(0f)] private float portalRevealDuration = 0.6f;

    private const int PortalOrderOffset = 1;
    private const int FrameOrderOffset = 2;

    private const string ANIM_CLOSED = "cua_dong";
    private const string ANIM_OPENED = "cua_mo";
    private static readonly int PortalRevealId = Shader.PropertyToID("_Reveal");

    public float GateSortingCrossoverRadius => gateSortingCrossoverRadius;
    public override EntityType EntityType => EntityType.Door;
    public override int Power => 0;

    public bool IsOpened { get; private set; }
    public bool IsPhaseExit { get; private set; }
    public override bool IsBlocked => base.IsBlocked && !IsOpened;
    public override bool IsHardBlocking => IsBlocked;
    // Cửa thoát phase đã mở thì chạm được để chuyển phase; cửa thường luôn là cổng đi xuyên.
    public override bool DisablesNodeSelection => !(IsPhaseExit && IsOpened);
    public IReadOnlyList<int> RequiredTriggerIds => _requiredTriggerIds;

    private UniTaskCompletionSource _openCompletionSource = new();

    private LeverTriggerGroup _triggerGroup;
    private List<int> _requiredTriggerIds;
    private bool _isSubscribed;
    private MaterialPropertyBlock _portalBlock;
    private Tween _portalTween;

    public void Initialize(EntityDataSO data, MapNode node, List<int> requiredTriggerIds, float stopOffsetOverride = -1f)
    {
        base.Initialize(data, stopOffsetOverride);

        IsOpened = false;
        IsPhaseExit = data is DoorDataSO { isPhaseExit: true };
        _openCompletionSource = new UniTaskCompletionSource();

        // Cửa thoát phase chỉ mở bằng Open() khi xong goal phase — bỏ qua lever (spec Multi-Phase §8.1).
        if (IsPhaseExit)
        {
            _requiredTriggerIds = new List<int>();
            _triggerGroup = null;
            UnsubscribeLever();
        }
        else
        {
            _requiredTriggerIds = requiredTriggerIds ?? new List<int>();
            _triggerGroup = new LeverTriggerGroup(_requiredTriggerIds);

            if (!_isSubscribed)
            {
                EventBus<LeverActivatedEvent>.Subscribe(HandleLeverActivated);
                _isSubscribed = true;
            }
        }

        MapController.Current?.RegisterEntity(node, this);
        PlayClosedVisual();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        UnsubscribeLever();
    }

    private void UnsubscribeLever()
    {
        if (!_isSubscribed) return;

        EventBus<LeverActivatedEvent>.Unsubscribe(HandleLeverActivated);
        _isSubscribed = false;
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

        // Cửa thoát phase mở → DisablesNodeSelection đổi sang false → bật lại collider node để chạm được.
        if (IsPhaseExit)
            OccupiedNode?.RefreshSelectionCollider();

        OpenAsync().Forget();
    }

    private async UniTaskVoid OpenAsync()
    {
        try
        {
            await PlayOpenVisualAsync(CancellationToken.None);
        }
        finally
        {
            _openCompletionSource.TrySetResult();
        }
    }

    public virtual UniTask PlayOpenVisualAsync(CancellationToken ct)
    {
        var audio = AudioManager.Instance;
        audio?.PlaySFX(audio.sfxDoorOpen);

        // Khung hiện ngay lúc mở, portal hiện dần sau.
        SetFrameVisible(true);
        PlayPortalReveal();
        return SpineAnimationUtility.PlayOneShotAsync(skeletonAnimation, ANIM_OPENED, ct);
    }

    public virtual void PlayClosedVisual()
    {
        SpineAnimationUtility.TryPlayLoop(skeletonAnimation, ANIM_CLOSED);
        _portalTween?.Kill();
        SetPortalReveal(0f);
        SetFrameVisible(false);
    }

    public override void SetOrderSorting(int order)
    {
        base.SetOrderSorting(order);

        // Player ở node cửa = order + SortingPlayerOffset (10) → vẫn đè lên portal và khung.
        ApplyOverlaySorting(portalRenderer, order + PortalOrderOffset);
        ApplyOverlaySorting(frameRenderer, order + FrameOrderOffset);
    }

    private static void ApplyOverlaySorting(Renderer overlay, int order)
    {
        if (overlay == null) return;

        overlay.sortingLayerName = GameConst.EntitySortingLayer;
        overlay.sortingOrder = order;
    }

    private void SetFrameVisible(bool visible)
    {
        if (frameRenderer != null)
            frameRenderer.enabled = visible;
    }

    // Portal hiện dần song song anim mở cửa (cánh cửa che phần chưa mở).
    private void PlayPortalReveal()
    {
        if (portalRenderer == null) return;

        _portalTween?.Kill();
        SetPortalReveal(0f);
        _portalTween = DOTween.To(() => 0f, SetPortalReveal, 1f, portalRevealDuration)
            .SetEase(Ease.OutSine)
            .SetLink(gameObject);
    }

    private void SetPortalReveal(float value)
    {
        if (portalRenderer == null) return;

        // Cửa đóng (Reveal 0) → tắt hẳn renderer, không tốn draw call / pixel suốt phase.
        portalRenderer.enabled = value > 0f;

        _portalBlock ??= new MaterialPropertyBlock();
        portalRenderer.GetPropertyBlock(_portalBlock); // giữ _MainTex SpriteRenderer tự set
        _portalBlock.SetFloat(PortalRevealId, value);
        portalRenderer.SetPropertyBlock(_portalBlock);
    }

    public bool WouldOpenOnTrigger(int triggerId) =>
    !IsOpened && _triggerGroup != null && _triggerGroup.WouldSatisfy(triggerId);

    public UniTask WaitForOpenAsync() => _openCompletionSource.Task;

    private static void ApplyGateSorting(SkeletonAnimation skeleton)
    {
        if (skeleton == null) return;

        var renderer = skeleton.GetComponent<MeshRenderer>();
        if (renderer == null) return;

        renderer.sortingLayerName = GameConst.EntitySortingLayer;
        renderer.sortingOrder = MapNode.GetWorldSortingOrder(skeleton.transform.position);
    }
}