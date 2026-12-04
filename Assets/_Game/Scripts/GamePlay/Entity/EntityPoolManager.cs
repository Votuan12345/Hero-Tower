using System.Collections.Generic;
using HeroTower.Entities;
using UnityEngine;

namespace HeroTower.Level
{
    public class EntityPoolManager
    {
        private readonly Dictionary<GameObject, ObjectPool<BaseEntity>> _pools = new();
        private readonly Dictionary<BaseEntity, GameObject> _instanceMap = new();
        private readonly HashSet<GameObject> _themedPoolPrefabs = new();
        private readonly HashSet<GameObject> _levelAddressablePoolPrefabs = new();
        private readonly HashSet<GameObject> _heroItemPoolPrefabs = new();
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

            return Get<T>(data, data.prefab, themedPool: false);
        }

        public T Get<T>(
            EntityDataSO data,
            GameObject prefab,
            bool themedPool,
            bool levelAddressablePool = false,
            bool heroItemPool = false) where T : BaseEntity
        {
            if (data == null || prefab == null)
            {
                GameLogger.LogError($"[EntityPoolManager] data or prefab is null.");
                return null;
            }

            var pool = GetOrCreatePool(prefab, themedPool, levelAddressablePool, heroItemPool);
            if (pool == null) return null;

            var entity = pool.Get();
            if (entity == null) return null;

            _instanceMap[entity] = prefab;

            if (entity is T typed) return typed;
            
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
                else
                    Object.Destroy(entity.gameObject);
            }
            else
            {
                Object.Destroy(entity.gameObject);
            }
        }

        public void ClearThemedPools()
        {
            ClearPools(_themedPoolPrefabs);
        }

        public void ClearLevelAddressablePools()
        {
            ClearPools(_levelAddressablePoolPrefabs);
        }

        public void ClearHeroItemPools()
        {
            ClearPools(_heroItemPoolPrefabs);
        }

        private ObjectPool<BaseEntity> GetOrCreatePool(
            GameObject prefab,
            bool themedPool,
            bool levelAddressablePool,
            bool heroItemPool)
        {
            if (_pools.TryGetValue(prefab, out var existing))
            {
                TrackPoolPrefab(prefab, themedPool, levelAddressablePool, heroItemPool);

                return existing;
            }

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
            TrackPoolPrefab(prefab, themedPool, levelAddressablePool, heroItemPool);

            return pool;
        }

        private void TrackPoolPrefab(GameObject prefab, bool themedPool, bool levelAddressablePool, bool heroItemPool)
        {
            if (prefab == null)
                return;

            if (themedPool)
                _themedPoolPrefabs.Add(prefab);

            if (levelAddressablePool)
                _levelAddressablePoolPrefabs.Add(prefab);

            if (heroItemPool)
                _heroItemPoolPrefabs.Add(prefab);
        }

        private void ClearPools(HashSet<GameObject> poolPrefabs)
        {
            if (poolPrefabs.Count == 0)
                return;

            var prefabs = new List<GameObject>(poolPrefabs);
            foreach (var prefab in prefabs)
            {
                if (prefab == null)
                    continue;

                if (!_pools.TryGetValue(prefab, out var pool))
                    continue;

                pool.Clear();
                _pools.Remove(prefab);
                _themedPoolPrefabs.Remove(prefab);
                _levelAddressablePoolPrefabs.Remove(prefab);
                _heroItemPoolPrefabs.Remove(prefab);
            }

            poolPrefabs.Clear();
        }
    }
}
