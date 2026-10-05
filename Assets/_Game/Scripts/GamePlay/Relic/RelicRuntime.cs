namespace HeroTower.Relic
{
    public abstract class RelicRuntime
    {
        protected RelicRuntime(RelicDataSO data)
        {
            Data = data;
        }

        public RelicDataSO Data { get; }
        public string Id => Data != null ? Data.relicId : string.Empty;
    }
}
