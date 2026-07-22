using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using DOTweenIso;
using HeroTower.Entities;
using HeroTower.Map;
using Sirenix.OdinInspector;
using UnityEngine;

public class PharaohChest : RewardRoomEntity
{
    [SerializeField] private Transform target;
    [SerializeField] private GameObject vfxOpenChest;
    
    private Vector3 _originLocalPosition;
    private bool _isCacheLocalPosition = false;

    private Tween _moveTween;
    
    public Transform Target => target != null ?  target : transform;
    
    private void Awake()
    {
        CacheLocalPosition();
    }

    public override void Initialize(RewardRoomDataSO data, MapNode node, float stopOffsetOverride = -1)
    {
        base.Initialize(data, node, stopOffsetOverride);
        CacheLocalPosition();
        ResetLocalPosition();
    }

    public override async UniTask PlayOpenAsync(
        IReadOnlyList<RewardRoomRewardEntry> rewards,
        CancellationToken ct,
        System.Action<RewardRoomRewardEntry> onRewardShown = null,
        System.Action<RewardRoomRewardEntry> onRewardHidden = null)
    {
        AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxOpenChest);
        SetPowerTextVisible(false);
        _isSetPowerDisplay = false;
            
        ShowVfxOpenChest(true);
        await Animation(IsoDirection.Right, 5f, 1f).ToUniTask(cancellationToken: ct);

        if (visual != null)
        {
            await visual.PlayOpenAsync(rewards, ct, onRewardShown, onRewardHidden);
            ShowVfxOpenChest(false);
            return;
        }

        if (openDelay > 0f)
            await UniTask.Delay(System.TimeSpan.FromSeconds(openDelay), cancellationToken: ct);

        ShowVfxOpenChest(false);
    }
    
    public virtual void ShowVfxOpenChest(bool show)
    {
        if(vfxOpenChest != null) vfxOpenChest.SetActive(show);
    }
    
    [Button("Tween ISO")]
    public Tween Animation(IsoDirection dir = IsoDirection.Down, float distance = 5f, float duration = 0.5f,
        Ease ease = Ease.OutQuad, Action callback = null)
    {
        CacheLocalPosition();
        StopTween();
        
        _moveTween = Target.DOIsoMoveLocal(dir, distance, duration, ease)
            .OnComplete(() => callback?.Invoke());

        return _moveTween;
    }

    [Button]
    public void ResetLocalPosition()
    {
        Target.localPosition = _originLocalPosition;
    }

    public void StopTween()
    {
        if (_moveTween != null)
        {
            _moveTween.Kill();
            _moveTween = null;
        }
    }

    private void CacheLocalPosition()
    {
        if (_isCacheLocalPosition) return;
        _isCacheLocalPosition = true;

        _originLocalPosition = Target.localPosition;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        StopTween();
        ResetLocalPosition();
    }
}