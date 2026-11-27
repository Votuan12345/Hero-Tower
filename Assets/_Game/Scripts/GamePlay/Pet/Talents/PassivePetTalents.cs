namespace HeroTower.Pet
{
    public class MushroomBuddyTalent : PetTalent, IPetSneakShotGuard
    {
        public MushroomBuddyTalent(PetDataSO data) : base(data) { }
    }

    public class IceScorpionTalent : PetTalent, IPetTrapShooter
    {
        public IceScorpionTalent(PetDataSO data) : base(data) { }
    }

    public class LuckyCatTalent : PetTalent, IPetAmbushGuard
    {
        public LuckyCatTalent(PetDataSO data) : base(data) { }
    }
}
