using System;

namespace HeroTower.Level
{
    [Flags]
    public enum HudLockReason
    {
        None = 0,
        LevelLoading = 1 << 0,
        GameplayNotReady = 1 << 1,
        PreGameplay = 1 << 2,
        Tutorial = 1 << 3,
        LevelEnd = 1 << 4,
        TimeUp = 1 << 5,
        RelicSword = 1 << 6,
    }
}
