using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Shared;
using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Level
{
    public class EntitySpawner
    {
        private readonly EntityPoolManager _pool;
        private readonly EnemyAddressableProvider _addressableProvider;
        private readonly ItemAddressableProvider _itemAddressableProvider;
        private readonly DecorAddressableProvider _decorAddressableProvider;
        private readonly LevelEntityAddressableProvider _levelEntityAddressableProvider;

        public EntitySpawner(
            EntityPoolManager pool,
            EnemyAddressableProvider addressableProvider,
            ItemAddressableProvider itemAddressableProvider,
            DecorAddressableProvider decorAddressableProvider,
            LevelEntityAddressableProvider levelEntityAddressableProvider)
        {
            _pool = pool;
            _addressableProvider = addressableProvider;
            _itemAddressableProvider = itemAddressableProvider;
            _decorAddressableProvider = decorAddressableProvider;
            _levelEntityAddressableProvider = levelEntityAddressableProvider;
        }

        public EnemyEntity SpawnEnemy(EnemyDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int effectivePower = -1, int spawnIndex = 0, float stopOffsetOverride = -1f)
        {
            var entity = GetEntity<EnemyEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node, effectivePower, spawnIndex, stopOffsetOverride);
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity, spawnIndex));
            return entity;
        }

        public BossEntity SpawnBoss(BossEntityDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int effectivePower = -1, int spawnIndex = 0, float stopOffsetOverride = -1f)
        {
            var entity = GetEntity<BossEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node, effectivePower, spawnIndex, stopOffsetOverride);
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity, spawnIndex));
            return entity;
        }

        public ItemEntity SpawnItem(ItemDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int effectiveValue = -1, float stopOffsetOverride = -1f, ItemType? itemType = null, int spawnIndex = 0,
            bool requireRewardedAd = false, GameObject prefabOverride = null)
        {
            var entity = GetEntity<ItemEntity>(data, spawnPos, faceRight, prefabOverride);
            entity?.Initialize(data, node, effectiveValue, stopOffsetOverride, itemType, requireRewardedAd);
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity, spawnIndex));
            return entity;
        }

        public CoinEntity SpawnCoin(CoinEntityDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int overrideValue = -1, int spawnIndex = 0, float stopOffsetOverride = -1f)
        {
            var entity = GetEntity<CoinEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node, overrideValue, stopOffsetOverride);
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity, spawnIndex));
            return entity;
        }

        public PrincessEntity SpawnPrincess(PrincessDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int spawnIndex = 0, float stopOffsetOverride = -1f)
        {
            var entity = GetEntity<PrincessEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node, stopOffsetOverride);
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity, spawnIndex));
            return entity;
        }
        
        public EndRoomEntity SpawnEndRoom(EndRoomDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int spawnIndex = 0, float stopOffsetOverride = -1f)
        {
            var entity = GetEntity<EndRoomEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node, stopOffsetOverride);
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity));
            return entity;
        }

        public RewardRoomEntity SpawnRewardRoom(RewardRoomDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int spawnIndex = 0, float stopOffsetOverride = -1f)
        {
            var entity = GetEntity<RewardRoomEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node, stopOffsetOverride);
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity));
            return entity;
        }
        
        public TeleportGateEntity SpawnTeleportGate(TeleportGateDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int pairId, Vector2 teleportOffset, int spawnIndex = 0, float stopOffsetOverride = -1f)
        {
            var entity = GetEntity<TeleportGateEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node, pairId, teleportOffset, stopOffsetOverride);
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity, spawnIndex));
            return entity;
        }
        
        public DecorEntity SpawnDecor(DecorDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int spawnIndex = 0, float stopOffsetOverride = -1f)
        {
            var entity = GetEntity<DecorEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node, stopOffsetOverride);
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity, spawnIndex));
            return entity;
        }

        public LeverEntity SpawnLever(LeverDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, int triggerId, int spawnIndex = 0, float stopOffsetOverride = -1f)
        {
            var entity = GetEntity<LeverEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node, triggerId, stopOffsetOverride);
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity, spawnIndex));
            return entity;
        }

        public DoorEntity SpawnDoor(DoorDataSO data, MapNode node, Vector3 spawnPos,
            bool faceRight, List<int> requiredTriggerIds, int spawnIndex = 0, float stopOffsetOverride = -1f)
        {
            var entity = GetEntity<DoorEntity>(data, spawnPos, faceRight);
            entity?.Initialize(data, node, requiredTriggerIds, stopOffsetOverride);
            entity?.SetOrderSorting(node.GetEntitySortingOrder(entity, spawnIndex));
            return entity;
        }

        private T GetEntity<T>(EntityDataSO data, Vector3 spawnPos, bool faceRight, GameObject prefabOverride = null) where T : BaseEntity
        {
            bool heroItemPool = prefabOverride != null && prefabOverride.GetComponent<T>() != null;
            bool levelAddressablePool = false;
            var prefab = heroItemPool ? prefabOverride : ResolvePrefab(data, out levelAddressablePool);
            if (prefab == null)
            {
                GameLogger.LogError($"[EntitySpawner] Prefab null: {typeof(T).Name}");
                return null;
            }

            bool themedPool = data is EnemyDataSO;
            var entity = _pool.Get<T>(
                data,
                prefab,
                themedPool: themedPool,
                levelAddressablePool: levelAddressablePool,
                heroItemPool: heroItemPool);
            if (entity == null) return null;

            entity.transform.position = spawnPos;
            entity.SetFacing(faceRight);
            return entity;
        }

        private GameObject ResolvePrefab(EntityDataSO data, out bool levelAddressablePool)
        {
            levelAddressablePool = false;

            if (data == null)
                return null;

            if (data is EnemyDataSO enemyData)
            {
                if (_addressableProvider != null &&
                    _addressableProvider.TryGetEnemyPrefab(enemyData, out var addressablePrefab))
                {
                    return addressablePrefab;
                }

                GameLogger.LogError($"[EntitySpawner] Addressable prefab missing: {enemyData.name}");
                return null;
            }

            if (data is ItemDataSO itemData && itemData.HasAddressablePrefab)
            {
                if (_itemAddressableProvider != null &&
                    _itemAddressableProvider.TryGetItemPrefab(itemData, out var addressablePrefab))
                {
                    levelAddressablePool = true;
                    return addressablePrefab;
                }

                GameLogger.LogError($"[EntitySpawner] Addressable item prefab missing: {itemData.name}");
                return null;
            }

            if (data is DecorDataSO decorData && decorData.HasAddressablePrefab)
            {
                if (_decorAddressableProvider != null &&
                    _decorAddressableProvider.TryGetDecorPrefab(decorData, out var addressablePrefab))
                {
                    levelAddressablePool = true;
                    return addressablePrefab;
                }

                GameLogger.LogError($"[EntitySpawner] Addressable decor prefab missing: {decorData.name}");
                return null;
            }

            if (data is IAddressableEntityData { HasAddressablePrefab: true })
            {
                if (_levelEntityAddressableProvider != null &&
                    _levelEntityAddressableProvider.TryGetPrefab(data, out var addressablePrefab))
                {
                    levelAddressablePool = true;
                    return addressablePrefab;
                }

                GameLogger.LogError($"[EntitySpawner] Addressable prefab missing: {data.name}");
                return null;
            }

            return data.prefab;
        }
    }
}
