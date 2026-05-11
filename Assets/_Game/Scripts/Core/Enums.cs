namespace HeroTower.Core
{
    public enum GameState
    {
        Init,
        MainMenu,
        Playing,
        Paused,
        Win,
        Lose
    }

    public enum LevelType
    {
        Normal,
        SaveGirl,
        Boss
    }

    public enum ItemType
    {
        // Buff +
        SwordTier1,
        BowTier1,
        ArmorTier1,
        SwordTier2,
        BowTier2,
        ArmorTier2,

        // Buff ×
        SwordTier3,
        BowTier3,
        ArmorTier3,

        // Booster (Reward Ads)
        DivineSword,
        GodBlessing,
        GodGuides,

        // DeBuff
        TrapBear,
        TrapPoison,
        TrapSpike,
        Boom,

        // Event
        Key
    }

    public enum EnemyType
    {
        NormalBot_Skeleton,
        NormalBot_Demon,
        NormalBot_Goblin,
        Boss_Skeleton,
        Boss_Demon,
        Boss_Goblin,
        NPC_Princess
    }

    public enum PopupType
    {
        Win,
        Lose,
        Revive,
        Treasure,
        Booster,
        Settings
    }

    public enum RewardAdContext
    {
        Revive,
        CoinMultiplier,
        ItemPickup,
        Booster_DivineSword,
        Booster_GodBlessing,
        Booster_GodGuides,
        TreasureChest
    }

    public enum PlayerStateType
    {
        Idle,
        Moving,
        Combat,
        ItemPickup,
        Dead,
        Win
    }
}
