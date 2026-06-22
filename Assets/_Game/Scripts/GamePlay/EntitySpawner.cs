using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Level
{
    public class EntitySpawner
    {
        private readonly EntityPoolManager _pool;

        public EntitySpawner(EntityPoolManager pool)
        {
            _pool = pool;
        }

        // ─────────────────────────────────────────────────
        public EnemyEntity SpawnEnemy(EnemyDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int effectivePower = -1, int spawnIndex = 0)
        {
            var entity = GetEntity<EnemyEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node, effectivePower);
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity, spawnIndex));
            return entity;
        }

        public BossEntity SpawnBoss(BossEntityDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int effectivePower = -1, int spawnIndex = 0)
        {
            var entity = GetEntity<BossEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node, effectivePower);
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity, spawnIndex));
            return entity;
        }

        public ItemEntity SpawnItem(ItemDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int effectiveValue = -1, ItemType? itemType = null, int spawnIndex = 0,
            bool requireRewardedAd = false)
        {
            var entity = GetEntity<ItemEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node, effectiveValue, itemType, requireRewardedAd);
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity, spawnIndex));
            return entity;
        }

        public CoinEntity SpawnCoin(CoinEntityDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int overrideValue = -1, int spawnIndex = 0)
        {
            var entity = GetEntity<CoinEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node, overrideValue);
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity, spawnIndex));
            return entity;
        }

        public PrincessEntity SpawnPrincess(PrincessDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int spawnIndex = 0)
        {
            var entity = GetEntity<PrincessEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node);
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity, spawnIndex));
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity, spawnIndex));
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity, spawnIndex));
            return entity;
        }
        
        public EndRoomEntity SpawnEndRoom(EndRoomDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int coinRewardOverride = -1, int spawnIndex = 0)
        {
            var entity = GetEntity<EndRoomEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node, coinRewardOverride);
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity));
            return entity;
        }

        // ─────────────────────────────────────────────────
        public RewardRoomEntity SpawnRewardRoom(RewardRoomDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int spawnIndex = 0)
        {
            var entity = GetEntity<RewardRoomEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node);
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity));
            return entity;
        }

        private T GetEntity<T>(EntityDataSO data, Vector3 spawnPos, bool faceRight) where T : BaseEntity
        {
            if (data?.prefab == null)
            {
                GameLogger.LogError($"[EntitySpawner] Prefab null: {typeof(T).Name}");
                return null;
            }

            var entity = _pool.Get<T>(data);
            if (entity == null) return null;

            entity.transform.position = spawnPos;
            entity.SetFacing(faceRight);
            return entity;
        }
    }
}
