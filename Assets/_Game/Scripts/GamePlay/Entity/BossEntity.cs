using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;

namespace HeroTower.Entities
{
    public class BossEntity : EnemyEntity
    {
        public override EntityType EntityType => EntityType.Boss;

        private BossEntityDataSO _bossData;

        public void Initialize(BossEntityDataSO data, MapNode node, int overridePower = -1)
        {
            base.Initialize(data, node, overridePower); 
            _bossData = data;
        }

        public override void OnDefeated()
        {
            EventBus<BossDefeatedEvent>.Raise(new BossDefeatedEvent
            {
                BossId = _bossData != null ? _bossData.entityId : string.Empty,
                NodeId = OccupiedNode?.NodeId,
                PowerGained = _power
            });

            OnRemoved();
            PlayDeathAnimation();
        }
    }
}
