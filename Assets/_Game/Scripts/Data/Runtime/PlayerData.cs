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
    [SerializeField] private bool isLeverTutorialDone;
    [SerializeField] private List<BoosterInventoryEntry> boosterInventory;
    [SerializeField] private int keyCollected;
    [SerializeField] private bool isFirstTreasurePopupDone;

    [SerializeField] private bool hasRemoveAds;
    [SerializeField] private string dailyAdsCounterDate;
    [SerializeField] private int dailyInterstitialShownCount;
    [SerializeField] private bool hasShownRemoveAdsOfferToday;
    [SerializeField] private bool hasShownVideoMeterOfferToday;
    [SerializeField] private int videoMeterAdsWatchedTowardBatch;
    [SerializeField] private long videoMeterExpiryUtcTicks;

    [SerializeField] private bool hasRatedApp;
    [SerializeField] private int lastRatePopupShownLevel;

    [SerializeField] private List<string> discoveredRelicIds;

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

    public bool IsLeverTutorialDone
    {
        get => isLeverTutorialDone;
        set => isLeverTutorialDone = value;
    }

    public bool IsFirstTreasurePopupDone
    {
        get => isFirstTreasurePopupDone;
        set => isFirstTreasurePopupDone = value;
    }

    public bool HasRemoveAds => hasRemoveAds;
    public int DailyInterstitialShownCount => dailyInterstitialShownCount;
    public bool HasShownRemoveAdsOfferToday => hasShownRemoveAdsOfferToday;
    public bool HasShownVideoMeterOfferToday => hasShownVideoMeterOfferToday;
    public int VideoMeterAdsWatchedTowardBatch => videoMeterAdsWatchedTowardBatch;
    public bool HasRatedApp => hasRatedApp;
    public int LastRatePopupShownLevel => lastRatePopupShownLevel;

    public double VideoMeterSecondsRemaining
    {
        get
        {
            if (videoMeterExpiryUtcTicks <= 0) return 0;
            var remaining = new System.DateTime(videoMeterExpiryUtcTicks, System.DateTimeKind.Utc) - System.DateTime.UtcNow;
            return remaining.TotalSeconds > 0 ? remaining.TotalSeconds : 0;
        }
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
        isLeverTutorialDone = false;
        boosterInventory = new List<BoosterInventoryEntry>();
        keyCollected = 0;
        hasRemoveAds = false;
        dailyAdsCounterDate = string.Empty;
        dailyInterstitialShownCount = 0;
        hasShownRemoveAdsOfferToday = false;
        hasShownVideoMeterOfferToday = false;
        videoMeterAdsWatchedTowardBatch = 0;
        videoMeterExpiryUtcTicks = 0;
        hasRatedApp = false;
        lastRatePopupShownLevel = 0;
        discoveredRelicIds = new List<string>();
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

    // ─── Relic Book ──────────────────────────────────────────────────────────
    public int DiscoveredRelicCount => (discoveredRelicIds ??= new List<string>()).Count;

    public bool IsRelicDiscovered(string relicId)
    {
        discoveredRelicIds ??= new List<string>();
        return !string.IsNullOrEmpty(relicId) && discoveredRelicIds.Contains(relicId);
    }

    public bool DiscoverRelic(string relicId)
    {
        discoveredRelicIds ??= new List<string>();
        if (string.IsNullOrEmpty(relicId) || discoveredRelicIds.Contains(relicId))
            return false;

        discoveredRelicIds.Add(relicId);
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

    // ─── Ads Offer (Remove Ads / Video Meter) ───────────────────────────────
    private const int VideoMeterAdsPerBatch = 3;
    private const int VideoMeterMinutesPerBatch = 3;
    private const int VideoMeterMaxMinutes = 12;

    private void EnsureDailyAdsCounterIsCurrent()
    {
        var today = System.DateTime.Now.ToString("yyyy-MM-dd");
        if (dailyAdsCounterDate == today) return;

        dailyAdsCounterDate = today;
        dailyInterstitialShownCount = 0;
        hasShownRemoveAdsOfferToday = false;
        hasShownVideoMeterOfferToday = false;
        // videoMeterAdsWatchedTowardBatch is intentionally NOT reset here — persists across days.
    }

    public void SetRemoveAdsPurchased()
    {
        hasRemoveAds = true;
    }

    public int RegisterInterstitialShown()
    {
        EnsureDailyAdsCounterIsCurrent();
        dailyInterstitialShownCount++;
        return dailyInterstitialShownCount;
    }

    public void MarkRemoveAdsOfferShownToday()
    {
        EnsureDailyAdsCounterIsCurrent();
        hasShownRemoveAdsOfferToday = true;
    }

    public void MarkVideoMeterOfferShownToday()
    {
        EnsureDailyAdsCounterIsCurrent();
        hasShownVideoMeterOfferToday = true;
    }

    // ─── Rate Popup ──────────────────────────────────────────────────────────
    public void MarkRatePopupShown(int level)
    {
        lastRatePopupShownLevel = level;
    }

    public void MarkAppRated()
    {
        hasRatedApp = true;
    }

    // Returns true if this watch just completed a batch of 3 and added time.
    public bool RegisterVideoMeterAdWatched()
    {
        videoMeterAdsWatchedTowardBatch++;
        if (videoMeterAdsWatchedTowardBatch < VideoMeterAdsPerBatch)
            return false;

        videoMeterAdsWatchedTowardBatch = 0;
        ExtendVideoMeterMinutes(VideoMeterMinutesPerBatch);
        return true;
    }

    private void ExtendVideoMeterMinutes(int minutes)
    {
        var now = System.DateTime.UtcNow;
        var currentExpiry = videoMeterExpiryUtcTicks > 0
            ? new System.DateTime(videoMeterExpiryUtcTicks, System.DateTimeKind.Utc)
            : now;
        var baseTime = currentExpiry > now ? currentExpiry : now;

        var currentRemainingMinutes = (baseTime - now).TotalMinutes;
        var allowedAddMinutes = Mathf.Max(0f, VideoMeterMaxMinutes - (float)currentRemainingMinutes);
        var actualAddMinutes = Mathf.Min(minutes, allowedAddMinutes);

        videoMeterExpiryUtcTicks = baseTime.AddMinutes(actualAddMinutes).Ticks;
    }
}