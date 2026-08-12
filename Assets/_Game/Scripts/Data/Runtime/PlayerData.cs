using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class PlayerData
{
    [SerializeField] private bool isSoundOn;
    [SerializeField] private bool isMusicOn;
    [SerializeField] private bool isVibrateOn;
    [SerializeField] private float soundVolume;
    [SerializeField] private float musicVolume;
    
    [SerializeField] private int currentLevelId;
    [SerializeField] private int currency;
    [SerializeField] private bool isTutorialDone;
    [SerializeField] private bool isTeleportTutorialDone;
    [SerializeField] private bool isWeaponTrapTutorialDone;
    [SerializeField] private bool isAmbushTutorialDone;
    [SerializeField] private List<BoosterInventoryEntry> boosterInventory;
    [SerializeField] private int keyCollected;
    
    public bool IsSoundOn
    {
        get => SoundVolume > 0f;
        set => SoundVolume = value ? 1f : 0f;
    }

    public bool IsMusicOn
    {
        get => MusicVolume > 0f;
        set => MusicVolume = value ? 1f : 0f;
    }

    public float SoundVolume
    {
        get => Mathf.Clamp01(soundVolume);
        set
        {
            soundVolume = Mathf.Clamp01(value);
            isSoundOn = soundVolume > 0f;
        }
    }

    public float MusicVolume
    {
        get => Mathf.Clamp01(musicVolume);
        set
        {
            musicVolume = Mathf.Clamp01(value);
            isMusicOn = musicVolume > 0f;
        }
    }

    public bool IsVibrateOn
    {
        get => isVibrateOn;
        set => isVibrateOn = value;
    }
    
    public int CurrentLevelId => currentLevelId;
    
    public int Currency => currency;
    public int KeyCollected => keyCollected;
    public bool HasAnyKey() => keyCollected > 0;
    public bool HasEnoughKeys() => keyCollected >= 3;
    public bool IsTutorialDone
    {
        get => isTutorialDone;
        set => isTutorialDone = value;
    }

    public bool IsTeleportTutorialDone
    {
        get => isTeleportTutorialDone;
        set => isTeleportTutorialDone = value;
    }
    public bool IsWeaponTrapTutorialDone 
    { 
        get => isWeaponTrapTutorialDone; 
        set => isWeaponTrapTutorialDone = value; 
    }
    public bool IsAmbushTutorialDone 
    { 
        get => isAmbushTutorialDone; 
        set => isAmbushTutorialDone = value; 
    }

    public PlayerData()
    {
        isSoundOn = true;
        isMusicOn = true;
        isVibrateOn = true;
        soundVolume = 1f;
        musicVolume = 1f;
        currentLevelId = 0;
        currency = 0;
        isTutorialDone = false;
        isTeleportTutorialDone = false;
        isWeaponTrapTutorialDone = false;
        isAmbushTutorialDone = false;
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
        if (amount <= 0)
            return false;

        if (currency < amount)
            return false;

        currency -= amount;
        return true;
    }

    public void SetCurrency(int amount)
    {
        currency = Mathf.Max(0, amount);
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

    public void SetKeyCollected(int amount)
    {
        keyCollected = Mathf.Max(0, amount);
    }

    public bool UseKeyCollected()
    {
        return UseKeyCollected(3);
    }

    public bool UseKeyCollected(int amount)
    {
        amount = Mathf.Max(1, amount);
        if (keyCollected < amount) return false;
        keyCollected -= amount;
        return true;
    }
}
