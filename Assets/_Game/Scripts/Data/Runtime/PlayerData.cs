using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class PlayerData
{
    [SerializeField] private bool isSoundOn;
    [SerializeField] private bool isMusicOn;
    [SerializeField] private bool isVibrateOn;
    
    [SerializeField] private int currentLevelId;
    [SerializeField] private int currency;
    [SerializeField] private bool isTutorialDone;
    [SerializeField] private List<BoosterInventoryEntry> boosterInventory;
    [SerializeField] private int keyCollected;
    
    public bool IsSoundOn
    {
        get => isSoundOn;
        set => isSoundOn = value;
    }

    public bool IsMusicOn
    {
        get => isMusicOn;
        set => isMusicOn = value;
    }

    public bool IsVibrateOn
    {
        get => isVibrateOn;
        set => isVibrateOn = value;
    }
    
    public int CurrentLevelId => currentLevelId;
    
    public int Currency => currency;
    public int KeyCollected => keyCollected;
    public bool HasEnoughKeys() => keyCollected >= 3;
    public bool IsTutorialDone
    {
        get => isTutorialDone;
        set => isTutorialDone = value;
    }
    
    public PlayerData()
    {
        isSoundOn = true;
        isMusicOn = true;
        isVibrateOn = true;
        currentLevelId = 0;
        currency = 0;
        isTutorialDone = false;
        boosterInventory = new List<BoosterInventoryEntry>();
        keyCollected = 0;
    }
    
    public void SetCurrentLevel(int levelId)
    {
        currentLevelId = Mathf.Max(0, levelId);
    }
    
    public void AddCurrency(int amount)
    {
        currency = Mathf.Max(0, currency + amount);
    }

    public bool SpendCurrency(int amount)
    {
        if (currency < amount) return false;
        currency -= amount;
        return true;
    }
    
    // ─── Booster Inventory ───────────────────────────────────────────────────
    public int GetBoosterCount(string boosterId)
    {
        var entry = boosterInventory.Find(e => e.boosterId == boosterId);
        return entry?.count ?? 0;
    }

    public bool HasBooster(string boosterId) => GetBoosterCount(boosterId) > 0;

    public void AddBooster(string boosterId, int amount = 1)
    {
        var entry = boosterInventory.Find(e => e.boosterId == boosterId);
        if (entry != null)
            entry.count = Mathf.Max(0, entry.count + amount);
        else
            boosterInventory.Add(new BoosterInventoryEntry { boosterId = boosterId, count = Mathf.Max(0, amount) });
    }

    public bool UseBooster(string boosterId)
    {
        var entry = boosterInventory.Find(e => e.boosterId == boosterId);
        if (entry == null || entry.count <= 0) return false;
        entry.count--;
        return true;
    }

    public void AddKeyCollected(int amount)
    {
        keyCollected = Mathf.Max(0, keyCollected + amount);
    }
    
    public bool UseKeyCollected()
    {
        if (keyCollected < 3) return false;
        keyCollected -= 3;
        return true;
    }
}