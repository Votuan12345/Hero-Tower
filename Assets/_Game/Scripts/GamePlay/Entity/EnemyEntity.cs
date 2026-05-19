using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Entities
{
    public class EnemyEntity : BaseEntity
    {
        public override EntityType EntityType => EntityType.Enemy;
        public override int Power => _power;

        protected int _power;
        protected EnemyDataSO _enemyData;

        // ─── Init ────────────────────────────────────────────────────────────────

        public virtual void Initialize(EnemyDataSO data, MapNode node, int overridePower = -1)
        {
            base.Initialize(data);
            _enemyData = data;
            _power = overridePower > 0 ? overridePower : data.power;
    
            UpdateCurrentPowerText();
            MapController.Current?.RegisterEntity(node, this);
        }

        // ─── Combat ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Gọi bởi CombatResolver sau khi xác nhận player thắng.
        /// </summary>
        [Button("Test Enemy Dead")]
        public virtual void OnDefeated()
        {
            EventBus<EnemyDefeatedEvent>.Raise(new EnemyDefeatedEvent
            {
                NodeId     = OccupiedNode?.NodeId,
                PowerGained = _power
            });

            OnRemoved();
            PlayDeathAnimation();
        }

        protected virtual void PlayDeathAnimation()
        {
            // TODO: play death anim → callback → return to ObjectPool
            gameObject.SetActive(false);
        }
    }
}
