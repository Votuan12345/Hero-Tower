using System.Collections.Generic;
using HeroTower.Entities;
using UnityEngine;

namespace HeroTower.Level
{
    public class EntityPoolManager
    {
        private readonly Dictionary<GameObject, ObjectPool<BaseEntity>> _pools = new();
        private readonly Dictionary<BaseEntity, GameObject> _instanceMap = new();
        private readonly Transform _entityRoot;

        public EntityPoolManager(Transform entityRoot)
        {
            _entityRoot = entityRoot;
        }

        public T Get<T>(EntityDataSO data) where T : BaseEntity
        {
            if (data?.prefab == null)
            {
                GameLogger.LogError($"[EntityPoolManager] data or prefab is null.");
                return null;
            }

            var pool = GetOrCreatePool(data.prefab);
            if (pool == null) return null;

            var entity = pool.Get();
            if (entity == null) return null;

            _instanceMap[entity] = data.prefab;

            if (entity is T typed) return typed;

            GameLogger.LogError($"[EntityPoolManager] Entity is not {typeof(T).Name}, releasing back.");
            pool.Release(entity);
            return null;
        }

        public void Release(BaseEntity entity)
        {
            if (entity == null) return;

            if (_instanceMap.TryGetValue(entity, out var prefab))
            {
                _instanceMap.Remove(entity);
                if (_pools.TryGetValue(prefab, out var pool))
                    pool.Release(entity);
            }
            else
            {
                GameLogger.LogWarning($"[EntityPoolManager] No mapping for '{entity.name}'. Destroying.");
                Object.Destroy(entity.gameObject);
            }
        }

        // ─────────────────────────────────────────────────
        private ObjectPool<BaseEntity> GetOrCreatePool(GameObject prefab)
        {
            if (_pools.TryGetValue(prefab, out var existing)) return existing;

            var component = prefab.GetComponent<BaseEntity>();
            if (component == null)
            {
                GameLogger.LogError($"[EntityPoolManager] Prefab '{prefab.name}' has no BaseEntity.");
                return null;
            }

            // prewarm = 0 → lazy, chỉ Instantiate khi thực sự cần
            var pool = new ObjectPool<BaseEntity>(
                component,
                parent: _entityRoot,
                prewarm: 0
            );

            _pools[prefab] = pool;
            GameLogger.Log($"[EntityPoolManager] Created pool for '{prefab.name}'");
            return pool;
        }
    }
}