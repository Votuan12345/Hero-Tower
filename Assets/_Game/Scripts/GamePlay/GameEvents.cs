using HeroTower.Shared;
using HeroTower.Entities;
using HeroTower.Relic;
using HeroTower.Level;

namespace HeroTower.Events
{

    /// <summary>The enemy (non-boss) has been destroyed.</summary>
    public struct EnemyDefeatedEvent
    {
        public string NodeId;
        public int PowerGained;
    }

    /// <summary>Boss has been defeated. BossId uses EntityDataSO.entityId for progression tracking.</summary>
    public struct BossDefeatedEvent
    {
        public string BossId;
        public string NodeId;
        public int PowerGained;
    }

    public struct PrincessRescuedEvent
    {
        public string NodeId;
    }

    public struct EndRoomRescuedEvent
    {
        public string NodeId;
    }
    
    /// <summary>Item picked up — Buff, DeBuff, Multiplier, or Key.</summary>
    public struct ItemCollectedEvent
    {
        public ItemType ItemType;
        public int Value;     // ignored khi ItemType == Key
        public string NodeId;
    }

    public struct CoinCollectedEvent
    {
        public int Value;
    }

    public struct EntityDespawnRequestedEvent
    {
        public BaseEntity Entity;
    }
    
    public struct AllKeysCollectedEvent
    {
        public int TotalCollected;
    }
    
    public struct KeyCountChangedEvent
    {
        public int OldValue;
        public int NewValue;
    }


    public struct PlayerPowerChangedEvent
    {
        public int OldPower;
        public int NewPower;
    }

    public struct PlayerTargetSelectedEvent
    {
        public string NodeId;
        public bool HasCombatEntity;
    }
    
    public struct VibrationRequestedEvent
    {
        public VibrationType Type;
    }


    public struct LevelCompleteEvent
    {
        public LevelResultType ResultType;
    }

    public struct LevelFailedEvent { }

    public struct LevelStartedEvent
    {
        public int LevelId;
    }
    
    public struct CurrencyChangedEvent 
    { 
        public int OldValue;
        public int NewValue;
    }
    
    
    public struct BoosterRequestedEvent
    {
        public string BoosterId;
    }
    
    public struct BoosterActivatedEvent
    {
        public string BoosterId;
    }

    public struct DivineSwordTargetSelectedEvent
    {
        public string NodeId;
    }
    
    public struct LevelTimeExpiredEvent
    {
        public int LevelId;
    }

    public struct LevelTimerChangedEvent
    {
        public float Remaining;
        public LevelTimerState State;
    }

    public struct GameplayHudStateChangedEvent
    {
        public GameplayHudState State;
    }

    public struct LeverCameraFocusChangedEvent
    {
        public bool Active;
    }

    public struct CameraShakeRequestedEvent
    {
        public CameraShakeType Type;
    }

    public struct LevelWonEvent
    {
        public int NextLevelId;
        public int CoinEarned;
        public bool HasTreasure;
        public bool IsRescueLevel;
    }

    public struct LevelLostEvent
    {
        public bool CanRevive;
        public bool IsRescueLevel;
    }

    public struct HomeEnteredEvent
    {
    }

    public struct LevelLoadCanceledEvent
    {
    }

    public struct LeverActivatedEvent
    {
        public int TriggerId;
        public string NodeId;
    }

    public struct MarketingCleanModeChangedEvent
    {
        public bool Hidden;
    }

    public struct QaUnlockAllChangedEvent
    {
        public bool Active;
    }

    public struct QaChangeLevelEvent
    {
        public int LevelId;
    }

    public struct RemoveAdsPurchasedEvent { }

    public struct RemoveAdsOfferRequestedEvent { }

    public struct VideoMeterTimeChangedEvent
    {
        public double SecondsRemaining;
    }

    public struct IAPPurchaseFailedEvent
    {
        public string ProductId;
    }

    public struct CoinPackPurchasedEvent
    {
        public string ProductId;
        public int CoinAmount;
    }

    public struct PetCollectionChangedEvent
    {
        public string EquippedPetId;
    }

    public struct HeroCollectionChangedEvent
    {
        public string EquippedHeroId;
    }

    // ─── Relic Events ────────────────────────────────────────────────────────────

    /// <summary>Mọi enemy bị tiêu diệt (mọi nguồn), raise từ RelicManager sau khi commit kill.</summary>
    public struct EnemyKilledEvent
    {
        public EnemyEntity Enemy;
        public KillSource Source;
        public int BaseReward;
        public EnemyEnergyTier EnergyTier;
        public int PhaseIndex;
    }

    /// <summary>Player nhận Weapon từ bất kỳ nguồn nào (map, Reward Room, End Room).</summary>
    public struct WeaponReceivedEvent
    {
        public ItemDataSO WeaponItem;
        public WeaponSource Source;
    }

    public struct PhaseEnteredEvent
    {
        public int PhaseIndex;
    }

    // ─── Multi-Phase Events ──────────────────────────────────────────────────────

    /// <summary>Mỗi map bắt đầu (phase 0 lẫn 1..N). LevelStartedEvent chỉ raise 1 lần mỗi run.</summary>
    public struct PhaseStartedEvent
    {
        public int LevelId;
        public int PhaseIndex;
        public int PhaseCount;
        public HeroTower.Level.LevelConfigSO Config;
    }

    /// <summary>Xong goal của phase không phải cuối (thay cho Win).</summary>
    public struct PhaseGoalCompletedEvent
    {
        public int PhaseIndex;
        public LevelResultType ResultType;
    }

    public struct RunResetEvent { }

    // Relic chỉ bật cho level có từ 2 phase trở lên (GD). Raise ở RelicManager.BeginRun.
    public struct RelicSystemStateChangedEvent
    {
        public bool Enabled;
    }

    // Mở khoá relic mới / nhấn xem trong Book → cập nhật noti nút Book ở Home.
    public struct RelicBookSeenChangedEvent
    {
        public bool HasUnseen;
    }

    public struct RelicEnergyChangedEvent
    {
        public int Energy;
        public int Max;
    }

    public struct RelicAcquiredEvent
    {
        public RelicDataSO Relic;
    }

    public struct RelicMaxTooltipEvent { }

    public struct RelicIntroVisibilityChangedEvent
    {
        public bool Hidden;
    }

    // Chỉ khi Charged relic được dùng (D18).
    public struct RelicActivatedEvent
    {
        public RelicDataSO Relic;
    }

    public struct RelicDebtChangedEvent
    {
        public bool Active;
        public int RemainingNodes;
    }

    // Raise sau khi Power của item đã áp dụng (Risk Rebound).
    public struct ItemAppliedEvent
    {
        public ItemDataSO ItemData;
        public int AppliedDelta;
        public bool IsNegative;
    }

    // Destination do user bấm, kết quả resolve ≠ Empty (Forbidden Power).
    public struct NodeInteractedEvent
    {
        public string NodeId;
    }

    // Node Item / Reward Room có Power thay đổi đã áp dụng (Lucky Step). Kill tính qua EnemyKilled.
    public struct NodePowerEffectEvent
    {
        public string NodeId;
    }
}
