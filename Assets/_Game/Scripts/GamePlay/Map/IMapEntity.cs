namespace HeroTower.Map
{
    public enum EntityType
    {
        Enemy,
        Boss,
        Item,
        Princess
    }
    
    public interface IMapEntity
    {
        EntityType EntityType { get; }
        
        int Power { get; }

        float StopOffset { get; }

        MapNode OccupiedNode { get; set; }
    }
}
