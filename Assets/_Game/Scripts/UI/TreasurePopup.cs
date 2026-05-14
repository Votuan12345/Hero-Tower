using System;
using System.Collections.Generic;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TreasurePopup : PopupUI
{
    [Header("Item Display")]
    [SerializeField] private Transform itemContainer;  // parent của item slots
    [SerializeField] private TreasureItemSlot itemSlotPrefab;

    [Header("Buttons")]
    [SerializeField] private Button closeButton;

    private Action _onClosed;
    private readonly List<TreasureItemSlot> _spawnedSlots = new();

    private new void Start()
    {
        base.Start();
        closeButton.onClick.AddListener(OnClickClose);
    }

    public void Setup(TreasureData data, Action onClosed = null)
    {
        _onClosed = onClosed;
        BuildItemSlots(data.UnlockedItems);
    }

    private void BuildItemSlots(List<ItemDataSO> items)
    {
        // Clear slots cũ
        foreach (var slot in _spawnedSlots)
            if (slot != null) Destroy(slot.gameObject);
        _spawnedSlots.Clear();

        if (items == null) return;

        foreach (var item in items)
        {
            var slot = Instantiate(itemSlotPrefab, itemContainer);
            slot.Setup(item);
            _spawnedSlots.Add(slot);
        }
    }

    private void OnClickClose()
    {
        if (!canClick) return;
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
        Hide(() => _onClosed?.Invoke());
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        closeButton.onClick.RemoveListener(OnClickClose);
    }
}