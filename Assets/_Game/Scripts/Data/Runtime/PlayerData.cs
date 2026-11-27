using UnityEngine;
using System.Collections.Generic;
using HeroTower.Level;
using HeroTower.Pet;
using HeroTower.Shop;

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
    [SerializeField] private bool isPhaseDoorTutorialDone;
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
    [SerializeField] private int sessionCount;
    [SerializeField] private bool removeAdsOfferUnlocked;
    [SerializeField] private long removeAdsOfferLastShownUtcTicks;

    [SerializeField] private bool hasRatedApp;
    [SerializeField] private int lastRatePopupShownLevel;

    [SerializeField] private LevelAttemptRecord levelAttempts;
    [SerializeField] private RewardedCoinPackRecord rewardedCoinPack;
    [SerializeField] private PetCollectionRecord petCollection;
    [SerializeField] private HeroTower.Hero.HeroCollectionRecord heroCollection;

    public bool IsSoundOn => SoundVolume > 0f;
    public bool IsMusicOn => MusicVolume > 0f;
    public float SoundVolume => Mathf.Clamp01(soundVolume);
    public float MusicVolume => Mathf.Clamp01(musicVolume);
    public bool IsVibrateOn => isVibrateOn;

    public int CurrentLevelId => currentLevelId;

    public int Currency => currency;
    public int KeyCollected => keyCollected;
    public bool HasAnyKey() => keyCollected > 0;
    public bool HasEnoughKeys() => keyCollected >= 3;

    public bool IsFirstTreasurePopupDone => isFirstTreasurePopupDone;

    public bool HasRemoveAds => hasRemoveAds;
    public int DailyInterstitialShownCount => dailyInterstitialShownCount;
    public bool HasShownRemoveAdsOfferToday => hasShownRemoveAdsOfferToday;
    public bool HasShownVideoMeterOfferToday => hasShownVideoMeterOfferToday;
    public int VideoMeterAdsWatchedTowardBatch => videoMeterAdsWatchedTowardBatch;
    public int SessionCount => sessionCount;
    public bool IsRemoveAdsOfferUnlocked => removeAdsOfferUnlocked;
    public long RemoveAdsOfferLastShownUtcTicks => removeAdsOfferLastShownUtcTicks;
    public bool HasRatedApp => hasRatedApp;
    public int LastRatePopupShownLevel => lastRatePopupShownLevel;
    public LevelAttemptRecord LevelAttempts => levelAttempts ??= new LevelAttemptRecord();
    public RewardedCoinPackRecord RewardedCoinPack => rewardedCoinPack ??= new RewardedCoinPackRecord();
    public PetCollectionRecord PetCollection => petCollection ??= new PetCollectionRecord();
    public HeroTower.Hero.HeroCollectionRecord HeroCollection => heroCollection ??= new HeroTower.Hero.HeroCollectionRecord();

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
        isPhaseDoorTutorialDone = false;
        boosterInventory = new List<BoosterInventoryEntry>();
        keyCollected = 0;
        hasRemoveAds = false;
        dailyAdsCounterDate = string.Empty;
        dailyInterstitialShownCount = 0;
        hasShownRemoveAdsOfferToday = false;
        hasShownVideoMeterOfferToday = false;
        videoMeterAdsWatchedTowardBatch = 0;
        videoMeterExpiryUtcTicks = 0;
        sessionCount = 0;
        removeAdsOfferUnlocked = false;
        removeAdsOfferLastShownUtcTicks = 0;
        hasRatedApp = false;
        lastRatePopupShownLevel = 0;
        levelAttempts = new LevelAttemptRecord();
        rewardedCoinPack = new RewardedCoinPackRecord();
        petCollection = new PetCollectionRecord();
        heroCollection = new HeroTower.Hero.HeroCollectionRecord();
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

    public void SetSoundVolume(float volume)
    {
        soundVolume = Mathf.Clamp01(volume);
        isSoundOn = soundVolume > 0f;
    }

    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        isMusicOn = musicVolume > 0f;
    }

    public void SetVibrate(bool isOn) => isVibrateOn = isOn;

    public void MarkFirstTreasurePopupDone() => isFirstTreasurePopupDone = true;

    public bool IsTutorialDone(TutorialId id) => id switch
    {
        TutorialId.Gameplay => isTutorialDone,
        TutorialId.Teleport => isTeleportTutorialDone,
        TutorialId.WeaponTrap => isWeaponTrapTutorialDone,
        TutorialId.Ambush => isAmbushTutorialDone,
        TutorialId.Lever => isLeverTutorialDone,
        TutorialId.PhaseDoor => isPhaseDoorTutorialDone,
        _ => false
    };

    public void CompleteTutorial(TutorialId id)
    {
        switch (id)
        {
            case TutorialId.Gameplay: isTutorialDone = true; break;
            case TutorialId.Teleport: isTeleportTutorialDone = true; break;
            case TutorialId.WeaponTrap: isWeaponTrapTutorialDone = true; break;
            case TutorialId.Ambush: isAmbushTutorialDone = true; break;
            case TutorialId.Lever: isLeverTutorialDone = true; break;
            case TutorialId.PhaseDoor: isPhaseDoorTutorialDone = true; break;
        }
    }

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

    public int RegisterSession() => ++sessionCount;

    public void UnlockRemoveAdsOffer() => removeAdsOfferUnlocked = true;

    public void MarkRemoveAdsOfferShown(long utcTicks) => removeAdsOfferLastShownUtcTicks = utcTicks;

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