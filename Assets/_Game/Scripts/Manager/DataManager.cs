using System.IO;
using HeroTower.Booster;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Level;
using Sirenix.OdinInspector;
using UnityEngine;
using System.Collections.Generic;
using AppsFlyerSDK;

public class DataManager : Singleton<DataManager>
{
    // ─── File paths ──────────────────────────────────────────────────────────
    private string _playerFilePath;
    private string _relicFilePath;

    // ─── Config SOs ──────────────────────────────────────────────────────────
    [Header("Config")] 
    [SerializeField] private ItemUnlockDatabaseSO itemUnlockDatabase;
    [SerializeField] private BoosterDatabaseSO boosterDatabase;
    
    // ─── Runtime Data ────────────────────────────────────────────────────────
    public PlayerData PlayerData { get; private set; }
    public RelicSaveData RelicData { get; private set; }
    public ItemUnlockDatabaseSO ItemUnlockDatabase => itemUnlockDatabase;
    public BoosterDatabaseSO BoosterDatabase => boosterDatabase;
    
    protected string BasePath => Application.persistentDataPath;

    // ─── Lifecycle ───────────────────────────────────────────────────────────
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

    // ─── Load ────────────────────────────────────────────────────────────────
    private void LoadPlayerData()
    {
        PlayerData = JsonDataHandler.LoadBase64<PlayerData>(_playerFilePath) ?? new PlayerData();
    }

    private void LoadRelicData()
    {
        RelicData = JsonDataHandler.LoadBase64<RelicSaveData>(_relicFilePath) ?? new RelicSaveData();
    }

    // ─── Save ────────────────────────────────────────────────────────────────
    public void SavePlayerData() => JsonDataHandler.SaveBase64(PlayerData, _playerFilePath);

    public void SaveRelicData() => JsonDataHandler.SaveBase64(RelicData, _relicFilePath);

    private void SaveAll()
    {
        SavePlayerData();
        SaveRelicData();
    }

    // ─── Auto Save ───────────────────────────────────────────────────────────
    private void OnApplicationFocus(bool focus)
    {
        if (!focus) SaveAll();
    }

    private void OnApplicationQuit() => SaveAll();

    // ─── Helpers: Progress ───────────────────────────────────────────────────
    public void SetCurrentLevel(int levelId)
    {
        PlayerData.SetCurrentLevel(levelId);
    }

    // ─── Helpers: Economy ────────────────────────────────────────────────────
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
        PlayerData.IsFirstTreasurePopupDone = true;
    }

    // ─── Helpers: Ads Offer (Remove Ads / Video Meter) ──────────────────────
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
