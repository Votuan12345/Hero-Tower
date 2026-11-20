namespace HeroTower.Relic
{
    public readonly struct RelicCardData
    {
        public readonly RelicDataSO Relic;
        public readonly bool IsNew;
        public readonly string Description;

        public RelicCardData(RelicDataSO relic, bool isNew, string description)
        {
            Relic = relic;
            IsNew = isNew;
            Description = description;
        }
    }
}
