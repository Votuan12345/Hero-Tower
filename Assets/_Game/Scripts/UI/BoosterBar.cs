using System;
using System.Collections.Generic;
using DG.Tweening;
using HeroTower.Booster;
using HeroTower.Core;
using HeroTower.Events;
using UnityEngine;
using UnityEngine.UI;

public class BoosterBar : MonoBehaviour
{
    [SerializeField] private BoosterDatabaseSO database;
    [SerializeField] private List<BoosterSlot> slots;
    [SerializeField] private BoosterManager boosterManager;

    [Header("Enter Tween")]
    [SerializeField] private float enterOffsetY = 120f;
    [SerializeField] private float enterDuration = 0.28f;
    [SerializeField] private float enterStagger = 0.06f;
    [SerializeField] private Ease enterEase = Ease.OutSine;

    [Header("Use Hide Tween")]
    [SerializeField] private float usedHideDuration = 0.18f;
    [SerializeField] private Ease usedHideEase = Ease.InBack;

    private RectTransform _rectTransform;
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
        CacheLayout();
        KillEnterTween();

        var allBoosters = database.GetAll();
        for (int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            if (slot == null)
                continue;

            if (i >= allBoosters.Count)
            {
                slot.gameObject.SetActive(false);
                continue;
            }

            slot.gameObject.SetActive(true);
            slot.Setup(allBoosters[i], evt.LevelId, boosterManager);
            slot.PrepareEnterTweenHidden(enterOffsetY);
        }

        RebuildLayout();
        SlotsRebuilt?.Invoke();
    }

    // Slot.Setup reset cờ interactable ngoài → chủ BoosterBar phải áp lại trạng thái khoá.
    public event Action SlotsRebuilt;

    public void SetInteractable(bool interactable, int indexSlots = 0)
    {
        if (indexSlots < 0 || indexSlots >= slots.Count) return;
        if (slots[indexSlots] == null) return;
        
        slots[indexSlots].SetExternalInteractable(interactable);
    }
    
    public void SetAllInteractable(bool interactable)
    {
        foreach (var slot in slots)
        {
            if (slot != null)
                slot.SetExternalInteractable(interactable);
        }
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

        foreach (var slot in slots)
        {
            if (slot == null || !slot.HasData || slot.IsUsed)
                continue;

            slot.PrepareEnterTweenHidden(enterOffsetY);

            if (hidden)
                slot.gameObject.SetActive(false);
        }

        RebuildLayout();
    }

    public void ShowImmediate()
    {
        CacheLayout();
        KillEnterTween();

        foreach (var slot in slots)
        {
            if (slot == null || !slot.HasData || slot.IsUsed)
                continue;

            slot.gameObject.SetActive(true);
            slot.ShowImmediate();
        }

        RebuildLayout();
    }

    public Tween PlayEnterTween()
    {
        CacheLayout();
        PrepareEnterTweenHidden(false);
        
        _enterSequence = DOTween.Sequence()
            .SetUpdate(true)
            .SetLink(gameObject);
        var visibleIndex = 0;

        foreach (var slot in slots)
        {
            if (slot == null || !slot.HasData || slot.IsUsed)
                continue;
            
            if (!slot.gameObject.activeSelf)
                slot.gameObject.SetActive(true);
            
            var delay = visibleIndex * enterStagger;
            var tween = slot.PlayEnterTween(enterOffsetY, enterDuration, enterEase);
            if (tween != null)
                _enterSequence.Insert(delay, tween);

            visibleIndex++;
        }

        _enterSequence.OnComplete(ShowImmediate);
        return _enterSequence;
    }

    private void CacheLayout()
    {
        if (_layoutCached) return;

        _rectTransform = GetComponent<RectTransform>();

        foreach (var slot in slots)
        {
            if (slot == null)
                continue;

            slot.Used -= HandleSlotUsed;
            slot.Used += HandleSlotUsed;
        }

        _layoutCached = true;
    }

    private void KillEnterTween()
    {
        _enterSequence?.Kill();
        _enterSequence = null;
    }

    private void HandleSlotUsed(BoosterSlot slot)
    {
        if (slot == null)
            return;

        var hideTween = slot.PlayUsedHideTween(usedHideDuration, usedHideEase);
        if (hideTween == null)
        {
            HideUsedSlotImmediate(slot);
            return;
        }

        hideTween.OnComplete(() => HideUsedSlotImmediate(slot));
    }

    private void HideUsedSlotImmediate(BoosterSlot slot)
    {
        if (slot == null)
            return;

        slot.gameObject.SetActive(false);
        RebuildLayout();
    }

    private void RebuildLayout()
    {
        if (_rectTransform != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(_rectTransform);
    }

    private void OnDestroy()
    {
        KillEnterTween();

        foreach (var slot in slots)
            if (slot != null)
                slot.Used -= HandleSlotUsed;
    }
}
