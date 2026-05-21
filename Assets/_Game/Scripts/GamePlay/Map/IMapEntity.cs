namespace HeroTower.Map
{
    public enum EntityType
    {
        Enemy,
        Boss,
        Item,
        Princess,
        Coin
    }
    
    public interface IMapEntity
    {
        EntityType EntityType { get; }
        
        int Power { get; }

        float StopOffset { get; }
        bool IsBlocked { get; }
        MapNode OccupiedNode { get; set; }
        void SetOutline(bool enabled);
    }
}
