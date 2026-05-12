using HeroTower.Entities;
using HeroTower.Map;
using UnityEngine;

namespace HeroTower.Level
{
    public static class EntitySpawner
    {
        public static EnemyEntity SpawnEnemy(EnemyDataSO data, MapNode node)
        {
            var entity = SpawnEntity<EnemyEntity>(data, node);
            entity?.Initialize(data, node);
            return entity;
        }

        public static BossEntity SpawnBoss(BossEntityDataSO data, MapNode node)
        {
            var entity = SpawnEntity<BossEntity>(data, node);
            entity?.Initialize(data, node);
            return entity;
        }

        public static ItemEntity SpawnItem(ItemDataSO data, MapNode node)
        {
            var entity = SpawnEntity<ItemEntity>(data, node);
            entity?.Initialize(data, node);
            return entity;
        }

        public static PrincessEntity SpawnPrincess(PrincessDataSO data, MapNode node)
        {
            var entity = SpawnEntity<PrincessEntity>(data, node);
            entity?.Initialize(data, node);
            return entity;
        }
        
        // note
        // thêm hướng cho các entity
        // trường hợp các entity sinh ra không đẹp -> sửa thành edit trực tiếp trong map luôn
        // mất công hơn nhưng ta control rõ ràng hơn, cả việc có 3 đối tượng enemy cùng node cũng không vấn đề
        private static T SpawnEntity<T>(EntityDataSO data, MapNode node) where T : BaseEntity
        {
            if (data == null)
            {
                Debug.LogError($"[EntitySpawner] Cannot spawn {typeof(T).Name}: data is null.");
                return null;
            }

            if (data.prefab == null)
            {
                Debug.LogError($"[EntitySpawner] Cannot spawn {typeof(T).Name}: prefab is null on '{data.name}'.");
                return null;
            }

            if (node == null)
            {
                Debug.LogError($"[EntitySpawner] Cannot spawn {typeof(T).Name}: node is null.");
                return null;
            }

            // TODO: Thay Instantiate bang ObjectPool.Get() khi optimize.
            var instance = Object.Instantiate(data.prefab, node.transform.position, Quaternion.identity, node.transform);
            var entity = instance.GetComponent<T>();
            if (entity == null)
                Debug.LogError($"[EntitySpawner] Prefab '{data.prefab.name}' does not contain {typeof(T).Name}.");

            return entity;
        }
    }
}
