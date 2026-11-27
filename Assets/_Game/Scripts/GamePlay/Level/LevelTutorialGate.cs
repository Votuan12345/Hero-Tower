namespace HeroTower.Level
{
    public static class LevelTutorialGate
    {
        public static bool HasAnyPending(
            int levelId,
            LevelIntroTutorials tutorials,
            AmbushTutorialManager ambush,
            PhaseDoorTutorialManager phaseDoor)
        {
            return (tutorials.Gameplay != null && tutorials.Gameplay.HasPendingTutorial(levelId))
                   || (tutorials.Booster != null && tutorials.Booster.HasPendingUnlockTutorial(levelId))
                   || (tutorials.WeaponTrap != null && tutorials.WeaponTrap.HasPendingTutorialForLevel(levelId))
                   || (tutorials.Teleport != null && tutorials.Teleport.HasPendingTutorialForLevel(levelId))
                   || (tutorials.Lever != null && tutorials.Lever.HasPendingTutorialForLevel(levelId))
                   || (ambush != null && ambush.HasPendingTutorialForLevel(levelId))
                   || (phaseDoor != null && phaseDoor.HasPendingTutorialForLevel(levelId));
        }
    }
}
