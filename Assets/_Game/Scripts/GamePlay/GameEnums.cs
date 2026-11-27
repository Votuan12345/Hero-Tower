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
        EndRoomRescued,
        PrincessRescued,
        BossDefeated,
    }

    public enum WeaponType
    {
        Unarmed,
        Sword,
        Bow,
        Sword_God
    }
    
    public enum WeaponTier
    {
        Tier1 = 1,
        Tier2 = 2,
        Tier3 = 3
    }
    
    public enum ClothesType
    {
        Original,
        Armor,
        Armor_God
    }

    public enum EnemyTheme
    {
        Skeleton,
        Goblin,
        Demon,
        Nam
    }
    
    public enum MapType
    {
        Map1,
        Map2,
        Map3,
        Map4,
    }
    
    public enum ProjectileTrajectoryType
    {
        Straight,
        Arc
    }
    
    public enum CameraShakeType
    {
        None,
        LightHit,
        MediumHit,
        HeavyHit,
        Skill,
        Ultimate,
        BossSmash,
        TakeDamage,
        Earthquake
    }

    public enum VibrationType
    {
        Light,
        Medium,
        Heavy
    }

    public enum EnemyEnergyTier
    {
        I = 1,
        II = 2,
        III = 3,
        IV = 4
    }
}