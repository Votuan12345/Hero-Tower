namespace HeroTower.Shared
{
    public enum ItemType
    {
        Buff,
        DeBuff,
        Multiplier,
        Key
    }

    public enum LevelType
    {
        Normal, // Kill all enemies
        SaveTheGirl, // rescue princess
        Boss // Defeat the boss (with system key)
    }

    public enum LevelResultType
    {
        AllEnemiesDefeated,
        PrincessRescued,
        BossDefeated,
    }

    public enum WeaponType
    {
        Unarmed,
        Sword,
        Bow
    }
    
    public enum ClothesType
    {
        Original,
        Armor
    }
}