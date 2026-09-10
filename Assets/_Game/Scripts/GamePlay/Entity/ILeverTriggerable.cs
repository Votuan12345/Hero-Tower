namespace HeroTower.Entities
{
    /// <summary>
    /// Implement bởi Map Object phản ứng khi Lever activate (Door, Fog, ...).
    /// Tự Subscribe EventBus&lt;LeverActivatedEvent&gt; và tự quyết khi nào điều kiện
    /// của mình được thỏa (thường thông qua LeverTriggerGroup).
    /// </summary>
    public interface ILeverTriggerable
    {
        void OnLeverActivated(int triggerId);
    }
}