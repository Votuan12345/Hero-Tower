using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Entities
{
    public class BomberEntity : EnemyEntity
    {
        [Header("Bomb")]
        [SerializeField] private BombHazard bomb;

        private BomberDataSO _bomberData;
        private float _explosionRadiusOverride = -1f;

        public override void Initialize(EnemyDataSO data, MapNode node, int overridePower = -1, int order = 0, float stopOffsetOverride = -1f)
        {
            base.Initialize(data, node, overridePower, order, stopOffsetOverride);

            _bomberData = data as BomberDataSO;
            if (_bomberData == null)
                GameLogger.LogError($"BomberEntity '{data.entityId}' requires a BomberDataSO (got {data.GetType().Name}).");

            _explosionRadiusOverride = -1f;

            if (bomb == null)
                GameLogger.LogError($"BomberEntity '{data.entityId}' is missing BombHazard reference.");
        }

        public void SetExplosionRadiusOverride(float radius)
        {
            _explosionRadiusOverride = radius;
        }

        private float ResolveExplosionRadius() =>
            _explosionRadiusOverride > 0f
                ? _explosionRadiusOverride
                : (_bomberData != null ? _bomberData.explosionRadius : 0f);

        public override void OnDefeated(bool raiseEvent = true)
        {
            if (raiseEvent)
            {
                EventBus<EnemyDefeatedEvent>.Raise(new EnemyDefeatedEvent
                {
                    NodeId = OccupiedNode?.NodeId,
                    PowerGained = Power
                });
            }

            // Khac EnemyEntity binh thuong: khong despawn ngay.
            // Unregister khoi node truoc (node het entity -> IsInteractable/IsBlocked tu dong false),
            // roi kich hoat Bomb. RequestDespawn() chi goi sau khi bomb no xong.
            OnRemoved();

            if (bomb == null || _bomberData == null)
            {
                RequestDespawn();
                return;
            }

            bomb.gameObject.SetActive(true);
            bomb.Detonate(ResolveExplosionRadius(), Power, _bomberData.explosionDelaySeconds, RequestDespawn);
        }
    }
}