namespace HeroTower.Shared
{
    public enum ItemType
    {
        Buff,       
        DeBuff,      
        Multiplier, 
        Key          // collect 3 → treasure popup
    }

    public enum LevelType
    {
        Normal,      // Kill all enemies
        SaveTheGirl, // rescue princess
        Boss         // Defeat the boss (with system key)
    }

    public enum SpawnMode
    {
        Manual,  
        Random   
    }

    public enum LevelResultType
    {
        AllEnemiesDefeated,
        PrincessRescued,
        BossDefeated,
        AllKeysCollected
    }
}
