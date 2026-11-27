namespace HeroTower.Pet
{
    public sealed class PetRun
    {
        public static readonly PetRun None = new(null, false);

        public PetRun(PetTalent talent, bool talentsEnabled)
        {
            Talent = talent;
            TalentsEnabled = talentsEnabled && talent != null;
            talent?.BeginRun();
        }

        public PetTalent Talent { get; }
        public bool TalentsEnabled { get; }

        public int KillRewardBonus(int killCount) =>
            Get<IPetKillRewardBonus>() is { } bonus && killCount > 0 ? bonus.BonusPerKill * killCount : 0;

        public bool BlocksSneakShot => Get<IPetSneakShotGuard>() != null;
        public bool ShootsTraps => Get<IPetTrapShooter>() != null;
        public bool GuardsAmbush => Get<IPetAmbushGuard>() != null;

        public bool TryConsumeDeathGuard()
        {
            if (Get<IPetDeathGuard>() is not { CanGuard: true } guard)
                return false;

            guard.Consume();
            return true;
        }

        public IPetReviveShow GetReviveShow() => Get<IPetReviveShow>();

        public IPetEnterTalent GetEnterTalent(bool isFirstPhase) =>
            Get<IPetEnterTalent>() is { } enter && (isFirstPhase || enter.RunsEveryPhase) ? enter : null;

        private T Get<T>() where T : class => TalentsEnabled ? Talent as T : null;
    }
}
