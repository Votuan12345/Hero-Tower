namespace HeroTower.Shared
{
    public enum ItemType
    {
        Buff,       
        DeBuff,      
        Multiplier, 
        Key,
        Booster
    }

    public enum LevelType
    {
        Normal,      // Kill all enemies
        SaveTheGirl, // rescue princess
        Boss         // Defeat the boss (with system key)
    }

    public enum LevelResultType
    {
        AllEnemiesDefeated,
        PrincessRescued,
        BossDefeated,
    }
}
