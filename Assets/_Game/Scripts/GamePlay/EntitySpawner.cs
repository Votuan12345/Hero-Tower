using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Level
{
    public static class EntitySpawner
    {
        public static EnemyEntity SpawnEnemy(EnemyDataSO data, MapNode node, Vector3 spawnPos, 
            bool faceRight, int effectivePower = -1)
        {
            var entity = SpawnEntityAt<EnemyEntity>(data, node, spawnPos, faceRight);
            entity?.Initialize(data, node, effectivePower);
            return entity;
        }

        public static BossEntity SpawnBoss(BossEntityDataSO data, MapNode node, Vector3 spawnPos, 
            bool faceRight, int effectivePower = -1)
        {
            var entity = SpawnEntityAt<BossEntity>(data, node, spawnPos, faceRight);
            entity?.Initialize(data, node, effectivePower);
            return entity;
        }
        
        public static ItemEntity SpawnItem(ItemDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int effectiveValue = -1, ItemType ? itemType = null)
        {
            var entity = SpawnEntityAt<ItemEntity>(data, node, spawnPos, faceRight);
            entity?.Initialize(data, node, effectiveValue, itemType);
            return entity;
        }

        public static PrincessEntity SpawnPrincess(PrincessDataSO data, MapNode node, Vector3 spawnPos, bool faceRight)
        {
            var entity = SpawnEntityAt<PrincessEntity>(data, node, spawnPos, faceRight);
            entity?.Initialize(data, node);
            return entity;
        }
        
        private static T SpawnEntityAt<T>(EntityDataSO data, MapNode node, Vector3 spawnPos, bool faceRight)
            where T : BaseEntity
        {
            if (data == null)
            {
                GameLogger.LogError($"[EntitySpawner] Cannot spawn {typeof(T).Name}: data is null.");
                return null;
            }

            if (data.prefab == null)
            {
                GameLogger.LogError($"[EntitySpawner] Cannot spawn {typeof(T).Name}: prefab is null on '{data.name}'.");
                return null;
            }

            if (node == null)
            {
                GameLogger.LogError($"[EntitySpawner] Cannot spawn {typeof(T).Name}: node is null.");
                return null;
            }

            // TODO: Thay Instantiate bang ObjectPool.Get() khi optimize.
            var instance = Object.Instantiate(data.prefab, spawnPos, Quaternion.identity, node.transform);
            var entity = instance.GetComponent<T>();

            if (entity == null)
                GameLogger.LogError($"[EntitySpawner] Prefab '{data.prefab.name}' does not contain {typeof(T).Name}.");
            else
                entity.SetFacing(faceRight);

            return entity;
        }
    }
}