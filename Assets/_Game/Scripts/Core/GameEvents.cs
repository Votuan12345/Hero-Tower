namespace HeroTower.Core
{
    // ─────────────────────────────────────────
    //  GAME FLOW
    // ─────────────────────────────────────────

    public struct OnGameStateChanged
    {
        public GameState Previous;
        public GameState Current;
    }

    public struct OnLevelLoaded
    {
        public int LevelIndex;
        public LevelType LevelType;
    }

    // ─────────────────────────────────────────
    //  PLAYER / POWER
    // ─────────────────────────────────────────

    public struct OnPlayerPowerChanged
    {
        public float OldPower;
        public float NewPower;
    }

    public struct OnPlayerDead { }

    public struct OnPlayerRevived { }

    // ─────────────────────────────────────────
    //  COMBAT
    // ─────────────────────────────────────────

    public struct OnCombatResolved
    {
        public bool PlayerWon;
        public float EnemyPower;
        public float PlayerPowerAfter;
    }

    // ─────────────────────────────────────────
    //  ITEM
    // ─────────────────────────────────────────

    public struct OnItemPickedUp
    {
        public ItemType ItemType;
        public float Value;
        public float PlayerPowerAfter;
    }

    public struct OnKeyCollected
    {
        public int TotalKeysCollected; // 1, 2, or 3
    }

    // ─────────────────────────────────────────
    //  LEVEL OUTCOME
    // ─────────────────────────────────────────

    public struct OnLevelWin
    {
        public int LevelIndex;
        public int CoinsEarned;
    }

    public struct OnLevelLose
    {
        public int LevelIndex;
    }

    // ─────────────────────────────────────────
    //  ENEMY
    // ─────────────────────────────────────────

    public struct OnEnemyDefeated
    {
        public EnemyType EnemyType;
        public float EnemyPower;
        public bool WasBoss;
    }

    public struct OnAllEnemiesCleared { }

    // ─────────────────────────────────────────
    //  ADS
    // ─────────────────────────────────────────

    public struct OnRewardAdCompleted
    {
        public RewardAdContext Context;
        public bool Success;
    }

    // ─────────────────────────────────────────
    //  UI
    // ─────────────────────────────────────────

    public struct OnPopupRequested
    {
        public PopupType PopupType;
    }

    public struct OnPopupClosed
    {
        public PopupType PopupType;
    }
}
