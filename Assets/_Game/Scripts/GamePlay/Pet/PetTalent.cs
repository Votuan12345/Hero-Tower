namespace HeroTower.Pet
{
    public abstract class PetTalent
    {
        protected PetTalent(PetDataSO data)
        {
            Data = data;
        }

        public PetDataSO Data { get; }

        public virtual void BeginRun() { }
    }
}
