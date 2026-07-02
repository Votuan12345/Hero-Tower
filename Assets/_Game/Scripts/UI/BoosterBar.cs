using System.Collections.Generic;
using DG.Tweening;
using HeroTower.Booster;
using HeroTower.Core;
using HeroTower.Events;
using UnityEngine;

public class BoosterBar : MonoBehaviour
{
    [SerializeField] private BoosterDatabaseSO database;
    [SerializeField] private List<BoosterSlot> slots;

    [Header("Enter Tween")]
    [SerializeField] private float enterOffsetY = 120f;
    [SerializeField] private float enterDuration = 0.28f;
    [SerializeField] private float enterStagger = 0.06f;
    [SerializeField] private Ease enterEase = Ease.OutSine;

    private readonly List<RectTransform> _slotRects = new();
    private readonly List<Vector2> _slotPositions = new();
    private Sequence _enterSequence;
    private bool _layoutCached;

    private void Awake()
    {
        CacheLayout();
    }

    private void OnEnable()
    {
        EventBus<LevelStartedEvent>.Subscribe(OnLevelStarted);
    }

    private void OnDisable()
    {
        EventBus<LevelStartedEvent>.Unsubscribe(OnLevelStarted);
    }
    
    private void OnLevelStarted(LevelStartedEvent evt)
    {
        var allBoosters = database.GetAll();
        for (int i = 0; i < slots.Count; i++)
        {
            if (i >= allBoosters.Count) { slots[i].gameObject.SetActive(false); continue; }
            slots[i].gameObject.SetActive(true);
            slots[i].Setup(allBoosters[i], evt.LevelId);
        }
    }

    public void SetInteractable(bool interactable, int indexSlots = 0)
    {
        if (indexSlots >= slots.Count) return;
        
        slots[indexSlots].SetExternalInteractable(interactable);
    }

    public BoosterSlot GetSlot(string boosterId)
    {
        if (string.IsNullOrEmpty(boosterId))
            return null;

        foreach (var slot in slots)
        {
            if (slot != null && slot.BoosterId == boosterId)
                return slot;
        }

        return null;
    }

    public void PrepareEnterTweenHidden(bool hidden = true)
    {
        CacheLayout();
        KillEnterTween();

        for (int i = 0; i < _slotRects.Count; i++)
        {
            var rect = _slotRects[i];
            if (rect == null) continue;

            rect.DOKill();
            rect.anchoredPosition = _slotPositions[i] + Vector2.down * enterOffsetY;
            
            if(hidden) rect.gameObject.SetActive(false);
        }
    }

    public void ShowImmediate()
    {
        CacheLayout();
        KillEnterTween();

        for (int i = 0; i < _slotRects.Count; i++)
        {
            var rect = _slotRects[i];
            if (rect == null) continue;

            rect.DOKill();
            rect.anchoredPosition = _slotPositions[i];
        }
    }

    public Tween PlayEnterTween()
    {
        CacheLayout();
        PrepareEnterTweenHidden(false);
        
        _enterSequence = DOTween.Sequence()
            .SetUpdate(true)
            .SetLink(gameObject);
        var visibleIndex = 0;

        for (int i = 0; i < _slotRects.Count; i++)
        {
            var slot = slots[i];
            var rect = _slotRects[i];
            if (slot == null || rect == null)
                continue;
            
            if(!slot.gameObject.activeSelf) slot.gameObject.SetActive(true);
            
            var delay = visibleIndex * enterStagger;
            _enterSequence.Insert(delay, rect
                .DOAnchorPos(_slotPositions[i], enterDuration)
                .SetEase(enterEase)
                .SetUpdate(true));

            visibleIndex++;
        }

        _enterSequence.OnComplete(ShowImmediate);
        return _enterSequence;
    }

    private void CacheLayout()
    {
        if (_layoutCached) return;

        _slotRects.Clear();
        _slotPositions.Clear();

        foreach (var slot in slots)
        {
            var rect = slot != null ? slot.GetComponent<RectTransform>() : null;

            _slotRects.Add(rect);
            _slotPositions.Add(rect != null ? rect.anchoredPosition : Vector2.zero);
        }

        _layoutCached = true;
    }

    private void KillEnterTween()
    {
        _enterSequence?.Kill();
        _enterSequence = null;
    }

    private void OnDestroy()
    {
        KillEnterTween();
    }
}
