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
            bool faceRight, int effectivePower = -1)
        {
            var entity = GetEntity<EnemyEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node, effectivePower);
            return entity;
        }

        public BossEntity SpawnBoss(BossEntityDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int effectivePower = -1)
        {
            var entity = GetEntity<BossEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node, effectivePower);
            return entity;
        }

        public ItemEntity SpawnItem(ItemDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int effectiveValue = -1, ItemType? itemType = null)
        {
            var entity = GetEntity<ItemEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node, effectiveValue, itemType);
            return entity;
        }

        public CoinEntity SpawnCoin(CoinEntityDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int overrideValue = -1)
        {
            var entity = GetEntity<CoinEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node, overrideValue);
            return entity;
        }

        public PrincessEntity SpawnPrincess(PrincessDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight)
        {
            var entity = GetEntity<PrincessEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node);
            return entity;
        }

        // ─────────────────────────────────────────────────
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