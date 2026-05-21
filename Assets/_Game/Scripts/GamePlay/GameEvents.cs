using HeroTower.Shared;

namespace HeroTower.Events
{
    // ─── Entity Events ───────────────────────────────────────────────────────────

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
    
    public struct AllKeysCollectedEvent
    {
        public int TotalCollected;
    }
    
    public struct KeyCountChangedEvent
    {
        public int OldValue;
        public int NewValue;
    }
    
    public struct PrincessRescuedEvent
    {
        public string NodeId;
    }

    // ─── Player Events ───────────────────────────────────────────────────────────

    public struct PlayerPowerChangedEvent
    {
        public int OldPower;
        public int NewPower;
    }

    // ─── Level Events ────────────────────────────────────────────────────────────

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
    
    // ─── Boosters Events ────────────────────────────────────────────────────────────
    
    public struct BoosterRequestedEvent
    {
        public string BoosterId;
    }
    
    public struct BoosterActivatedEvent
    {
        public string BoosterId;
    }
}
