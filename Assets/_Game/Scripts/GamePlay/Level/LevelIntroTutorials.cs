namespace HeroTower.Level
{
    public readonly struct LevelIntroTutorials
    {
        public GameplayTutorialManager Gameplay { get; }
        public BoosterTutorialManager Booster { get; }
        public WeaponTrapTutorialManager WeaponTrap { get; }
        public TeleportTutorialManager Teleport { get; }
        public LeverTutorialManager Lever { get; }

        public LevelIntroTutorials(
            GameplayTutorialManager gameplay,
            BoosterTutorialManager booster,
            WeaponTrapTutorialManager weaponTrap,
            TeleportTutorialManager teleport,
            LeverTutorialManager lever)
        {
            Gameplay = gameplay;
            Booster = booster;
            WeaponTrap = weaponTrap;
            Teleport = teleport;
            Lever = lever;
        }

        public void NotifyGameplayReady()
        {
            WeaponTrap?.NotifyGameplayReady();
            Teleport?.NotifyGameplayReady();
            Lever?.NotifyGameplayReady();
        }
    }
}
