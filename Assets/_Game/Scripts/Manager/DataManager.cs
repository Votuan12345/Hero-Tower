using System.IO;
using HeroTower.Booster;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Level;
using HeroTower.Pet;
using HeroTower.Shop;
using Sirenix.OdinInspector;
using UnityEngine;

public class DataManager : Singleton<DataManager>
{
    private string _playerFilePath;
    private string _relicFilePath;

    [Header("Config")] 
    [SerializeField] private ItemUnlockDatabaseSO itemUnlockDatabase;
    [SerializeField] private BoosterDatabaseSO boosterDatabase;
    
    public PlayerData PlayerData { get; private set; }
    public RelicSaveData RelicData { get; private set; }
    public ItemUnlockDatabaseSO ItemUnlockDatabase => itemUnlockDatabase;
    public BoosterDatabaseSO BoosterDatabase => boosterDatabase;
    
    protected string BasePath => Application.persistentDataPath;

    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);

        _playerFilePath = Path.Combine(BasePath, "playerData.json");
        _relicFilePath = Path.Combine(BasePath, "relicData.json");
        Init();
    }

    private void Init()
    {
        LoadPlayerData();
        LoadRelicData();
    }

    private void LoadPlayerData()
    {
        PlayerData = JsonDataHandler.LoadBase64<PlayerData>(_playerFilePath) ?? new PlayerData();
    }

    private void LoadRelicData()
    {
        RelicData = JsonDataHandler.LoadBase64<RelicSaveData>(_relicFilePath) ?? new RelicSaveData();
    }

    // ─── Save ────────────────────────────────────────────────────────────────
    public void SavePlayerData()
    {
#if UNITY_EDITOR
        // Test nhanh từ Level Authoring (chỉ Editor)
        if (EditorLevelTestSession.IsActive) return;
#endif
        JsonDataHandler.SaveBase64(PlayerData, _playerFilePath);
    }

    public void SaveRelicData()
    {
#if UNITY_EDITOR
        // Test nhanh từ Level Authoring (chỉ Editor)
        if (EditorLevelTestSession.IsActive) return;
#endif
        JsonDataHandler.SaveBase64(RelicData, _relicFilePath);
    }

    private void SaveAll()
    {
        SavePlayerData();
        SaveRelicData();
    }

    private void OnApplicationFocus(bool focus)
    {
        if (!focus) SaveAll();
    }

    private void OnApplicationQuit() => SaveAll();

    public void SetCurrentLevel(int levelId)
    {
        PlayerData.SetCurrentLevel(levelId);
    }

    public void AddCurrency(int amount)
    {
        var old = PlayerData.Currency;
        PlayerData.AddCurrency(amount);
        EventBus<CurrencyChangedEvent>.Raise(new CurrencyChangedEvent 
        { 
            OldValue = old, 
            NewValue = PlayerData.Currency 
        });
    }

    public bool SpendCurrency(int amount)
    {
        var old = PlayerData.Currency;
        var success = PlayerData.SpendCurrency(amount);
        
        EventBus<CurrencyChangedEvent>.Raise(new CurrencyChangedEvent 
        { 
            OldValue = old, 
            NewValue = PlayerData.Currency 
        });
        
        return success;
    }
    
    public void AddBooster(string boosterId, int amount = 1)
    {
        if (boosterDatabase != null && boosterDatabase.Get(boosterId) == null)
        {
            GameLogger.LogWarning($"[DataManager] AddBooster: unknown boosterId '{boosterId}'");
            return;
        }
        PlayerData.AddBooster(boosterId, amount);
    }

    public bool UseBooster(string boosterId)
    {
        var success = PlayerData.UseBooster(boosterId);
        return success;
    }

    public bool HasBooster(string boosterId) => PlayerData.HasBooster(boosterId);
    public int GetBoosterCount(string boosterId) => PlayerData.GetBoosterCount(boosterId);

    public const int MaxReceivableKeyCount = 3;
    public bool HasRemoveAds => PlayerData.HasRemoveAds;
    public double VideoMeterSecondsRemaining => PlayerData.VideoMeterSecondsRemaining;
    public bool IsAdsRemoved => HasRemoveAds || VideoMeterSecondsRemaining > 0;

    public void AddKeyCollected(int amount = 1)
    {
        var old = PlayerData.KeyCollected;
        if (old >= MaxReceivableKeyCount) return;

        var keyCollected = Mathf.Min(old + amount, MaxReceivableKeyCount);

        PlayerData.SetKeyCollected(keyCollected);
        RaiseKeyCountChanged(old, PlayerData.KeyCollected);
    }

    public bool UseKeyCollected()
    {
        return UseKeyCollected(3);
    }

#if !UNITY_IOS
    public void SetKeyCollectedDebug(int amount)
    {
        var old = PlayerData.KeyCollected;
        var clamped = Mathf.Clamp(amount, 0, MaxReceivableKeyCount);
        if (clamped == old) return;

        PlayerData.SetKeyCollected(clamped);
        RaiseKeyCountChanged(old, PlayerData.KeyCollected);
    }
#endif

    public bool UseKeyCollected(int amount)
    {
        var old = PlayerData.KeyCollected;
        var success = PlayerData.UseKeyCollected(amount);
        if (success)
        {
            RaiseKeyCountChanged(old, PlayerData.KeyCollected);
        }
        return success;
    }

    private void RaiseKeyCountChanged(int old, int newValue)
    {
        EventBus<KeyCountChangedEvent>.Raise(new KeyCountChangedEvent
        {
            OldValue = old,
            NewValue = newValue
        });
    }

    public bool HasEnoughKeys() => PlayerData.HasEnoughKeys();
    public bool HasAnyKey() => PlayerData.HasAnyKey();
    public int GetKeyCollected() => PlayerData.KeyCollected;
    public void SetFirstTreasurePopupDone()
    {
        if (PlayerData.IsFirstTreasurePopupDone) return;
        PlayerData.MarkFirstTreasurePopupDone();
    }

    public bool IsTutorialDone(TutorialId id) => PlayerData.IsTutorialDone(id);

    public void CompleteTutorial(TutorialId id)
    {
        if (PlayerData.IsTutorialDone(id)) return;

        PlayerData.CompleteTutorial(id);
        SavePlayerData();
    }

    public void SetSoundVolume(float volume) => PlayerData.SetSoundVolume(volume);

    public void SetMusicVolume(float volume) => PlayerData.SetMusicVolume(volume);

    public void SetVibrate(bool isOn) => PlayerData.SetVibrate(isOn);

    public void CompleteRemoveAdsPurchase(int bonusCoin)
    {
        if (PlayerData.HasRemoveAds) return;

        PlayerData.SetRemoveAdsPurchased();
        if (bonusCoin > 0)
            AddCurrency(bonusCoin);        

        SavePlayerData();
        ManagerAds.ins?.HideBanner();
        EventBus<RemoveAdsPurchasedEvent>.Raise(new RemoveAdsPurchasedEvent());
    }

    public int RegisterInterstitialShownToday() => PlayerData.RegisterInterstitialShown();

    public void MarkRemoveAdsOfferShownToday() => PlayerData.MarkRemoveAdsOfferShownToday();

    public int RegisterSession()
    {
        int count = PlayerData.RegisterSession();
        SavePlayerData();
        return count;
    }

    public void UnlockRemoveAdsOffer()
    {
        if (PlayerData.IsRemoveAdsOfferUnlocked) return;

        PlayerData.UnlockRemoveAdsOffer();
        SavePlayerData();
    }

    public void MarkRemoveAdsOfferShown(long utcTicks)
    {
        PlayerData.MarkRemoveAdsOfferShown(utcTicks);
        SavePlayerData();
    }

    // Video Meter offer: theo ngày (cờ này).
    public void MarkVideoMeterOfferShownToday() => PlayerData.MarkVideoMeterOfferShownToday();

    // ─── Helpers: Relic Book ─────────────────────────────────────────────────
    public int DiscoveredRelicCount => RelicData.DiscoveredCount;

    public bool HasUnseenRelic => RelicData.HasUnseen;

    public bool IsRelicDiscovered(string relicId) => RelicData.IsDiscovered(relicId);

    public RelicRecord GetRelicRecord(string relicId) => RelicData.GetRecord(relicId);

    // Chọn relic lần đầu: lưu level/phase lúc chọn, đánh dấu NEW.
    public bool DiscoverRelic(string relicId, int levelId, int phaseIndex)
    {
        if (!RelicData.Discover(relicId, levelId, phaseIndex)) return false;

        SaveRelicData();
        EventBus<RelicBookSeenChangedEvent>.Raise(new RelicBookSeenChangedEvent { HasUnseen = RelicData.HasUnseen });
        return true;
    }

    // Nhấn xem trong Relic Book: tắt NEW + cập nhật noti nút Book.
    public bool MarkRelicSeen(string relicId)
    {
        if (!RelicData.MarkSeen(relicId)) return false;

        SaveRelicData();
        EventBus<RelicBookSeenChangedEvent>.Raise(new RelicBookSeenChangedEvent { HasUnseen = RelicData.HasUnseen });
        return true;
    }

    // ─── Helpers: Rate Popup ─────────────────────────────────────────────────
    public void MarkRatePopupShown(int level)
    {
        PlayerData.MarkRatePopupShown(level);
        SavePlayerData();
    }

    public void MarkAppRated()
    {
        if (PlayerData.HasRatedApp) return;

        PlayerData.MarkAppRated();
        SavePlayerData();
    }

    public void RegisterVideoMeterAdWatched()
    {
        var extendedTime = PlayerData.RegisterVideoMeterAdWatched();
        if (extendedTime)
        {
            EventBus<VideoMeterTimeChangedEvent>.Raise(new VideoMeterTimeChangedEvent
            {
                SecondsRemaining = PlayerData.VideoMeterSecondsRemaining
            });
        }
    }

    // ─── Helpers: Coin Shop ──────────────────────────────────────────────────
    public RewardedCoinPackRecord RewardedCoinPack => PlayerData.RewardedCoinPack;

    public bool TryClaimRewardedCoinPack(CoinShopConfigSO config)
    {
        var pack = config != null ? config.RewardedPack : null;
        if (pack == null) return false;

        var utcNow = System.DateTime.UtcNow;
        var localNow = System.DateTime.Now;
        if (!PlayerData.RewardedCoinPack.CanClaim(utcNow, localNow, config.rewardedCooldownSeconds, config.rewardedDailyLimit))
            return false;

        PlayerData.RewardedCoinPack.Claim(utcNow, localNow);
        AddCurrency(pack.coinAmount);
        SavePlayerData();
        return true;
    }

    public void GrantPurchasedCoins(int amount)
    {
        if (amount <= 0) return;

        AddCurrency(amount);
        SavePlayerData();
    }

    // ─── Helpers: Pet ────────────────────────────────────────────────────────
    public PetCollectionRecord PetCollection => PlayerData.PetCollection;

    public void UnlockPet(string petId)
    {
        if (PlayerData.PetCollection.Unlock(petId))
            CommitPetCollectionChange();
    }

    public bool TryBuyPetWithCoins(PetShopEntry entry)
    {
        var collection = PlayerData.PetCollection;
        if (!PetShopLogic.CanBuyWithCoins(entry, collection.IsOwned(entry?.petId), PlayerData.Currency))
            return false;

        if (!SpendCurrency(entry.coinPrice))
            return false;

        collection.Unlock(entry.petId);
        CommitPetCollectionChange();
        return true;
    }

    public void EquipPet(string petId)
    {
        if (PlayerData.PetCollection.Equip(petId))
            CommitPetCollectionChange();
    }

    public void UnequipPet()
    {
        if (PlayerData.PetCollection.Unequip())
            CommitPetCollectionChange();
    }

    public void ResetPetsDebug()
    {
        PlayerData.PetCollection.ClearDebug();
        CommitPetCollectionChange();
    }

    private void CommitPetCollectionChange()
    {
        SavePlayerData();
        EventBus<PetCollectionChangedEvent>.Raise(new PetCollectionChangedEvent
        {
            EquippedPetId = PlayerData.PetCollection.EquippedPetId
        });
    }

    // ─── Helpers: Hero ───────────────────────────────────────────────────────
    public HeroTower.Hero.HeroCollectionRecord HeroCollection => PlayerData.HeroCollection;

    public void UnlockHero(string heroId)
    {
        if (PlayerData.HeroCollection.Unlock(heroId))
            CommitHeroCollectionChange();
    }

    public bool TryBuyHeroWithCoins(HeroShopEntry entry)
    {
        var collection = PlayerData.HeroCollection;
        if (!HeroShopLogic.CanBuyWithCoins(entry, collection.IsOwned(entry?.heroId), PlayerData.Currency))
            return false;

        if (!SpendCurrency(entry.coinPrice))
            return false;

        collection.Unlock(entry.heroId);
        CommitHeroCollectionChange();
        return true;
    }

    public void EquipHero(string heroId)
    {
        if (PlayerData.HeroCollection.Equip(heroId))
            CommitHeroCollectionChange();
    }

    public void EquipDefaultHero()
    {
        if (PlayerData.HeroCollection.UseDefault())
            CommitHeroCollectionChange();
    }

    public void ResetHeroesDebug()
    {
        PlayerData.HeroCollection.ClearDebug();
        CommitHeroCollectionChange();
    }

    private void CommitHeroCollectionChange()
    {
        SavePlayerData();
        EventBus<HeroCollectionChangedEvent>.Raise(new HeroCollectionChangedEvent
        {
            EquippedHeroId = PlayerData.HeroCollection.EquippedHeroId
        });
    }

    // ─── Helpers: Level Attempt (analytics) ──────────────────────────────────
    public LevelAttemptStart BeginLevelAttempt(int levelId) => PlayerData.LevelAttempts.BeginAttempt(levelId);

    public void MarkLevelAttemptLost(LevelLoseReason reason) => PlayerData.LevelAttempts.MarkLost(reason);

    public void MarkLevelAttemptRevived() => PlayerData.LevelAttempts.MarkRevived();

    public bool TryEndLevelAttempt(LevelAttemptResult resultIfNotLost, out LevelAttemptEnd end) =>
        PlayerData.LevelAttempts.TryEndAttempt(resultIfNotLost, out end);

#if UNITY_EDITOR
    [FoldoutGroup("Debug")]
    [Button("Open Save Folder")]
    private void OpenSaveFolder()
    {
        var path = System.IO.Path.GetFullPath(BasePath);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = path,
            UseShellExecute = true
        });
        Debug.Log($"[DataManager] Save folder: {path}");
    }

    [FoldoutGroup("Debug")]
    [Button("Delete Save Data")]
    private void DeleteSaveData()
    {
        if (UnityEditor.EditorUtility.DisplayDialog(
                "Delete Save", "Xóa toàn bộ save data?", "Yes", "No"))
        {
            JsonDataHandler.DeleteData(_playerFilePath);
            JsonDataHandler.DeleteData(_relicFilePath);
            PlayerData = new PlayerData();
            RelicData = new RelicSaveData();
            Debug.Log("[DataManager] Save data deleted.");
        }
    }

    [FoldoutGroup("Debug")]
    [Button("Reload From Disk")]
    private void ReloadFromDisk()
    {
        LoadPlayerData();
        LoadRelicData();
        Debug.Log($"[DataManager] Reloaded. Level={PlayerData.CurrentLevelId}, Currency={PlayerData.Currency}");
    }
#endif
}
