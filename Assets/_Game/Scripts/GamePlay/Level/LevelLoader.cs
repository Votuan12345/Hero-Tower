using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Player;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Level
{
    public enum PlayerSpawnMode
    {
        FreshRun,   // Initialize: Power khởi đầu, unarmed, skin mặc định
        KeepState   // ContinueAtNode: giữ Power / Weapon / Skin (phase 2/3)
    }

    public class LevelLoader
    {
        private readonly List<BaseEntity> _spawnedEntities = new();
        private LevelDatabaseSO _database;
        private readonly PlayerController _player;
        private string _lastItemHeroId;
        private readonly Transform _mapParent;
        private readonly EntityPoolManager _poolManager;
        private readonly EnemyAddressableProvider _enemyAddressableProvider;
        private readonly ItemAddressableProvider _itemAddressableProvider;
        private readonly MapAddressableProvider _mapAddressableProvider;
        private readonly DecorAddressableProvider _decorAddressableProvider;
        private readonly LevelEntityAddressableProvider _levelEntityAddressableProvider;
        private readonly EntitySpawner _spawner;

        private MapController _currentMapInstance;
        private MapGraphSO _currentMapGraph;

        private EnemyTheme _currentTheme;
        private bool _hasCurrentTheme;

        private MapType _currentMapType;
        private bool _hasCurrentMapType;

        public LevelLoader(LevelDatabaseSO database, PlayerController player,
            Transform mapParent, Transform entityRoot)  
        {
            _database    = database;
            _player      = player;
            _mapParent   = mapParent;
            _poolManager = new EntityPoolManager(entityRoot);
            _enemyAddressableProvider = new EnemyAddressableProvider();
            _itemAddressableProvider = new ItemAddressableProvider();
            _mapAddressableProvider = new MapAddressableProvider();
            _decorAddressableProvider = new DecorAddressableProvider();
            _levelEntityAddressableProvider = new LevelEntityAddressableProvider();
            _spawner     = new EntitySpawner(_poolManager, _enemyAddressableProvider, _itemAddressableProvider,
                _decorAddressableProvider, _levelEntityAddressableProvider);
        }

        // Level set (Normal / TapJoy, Remote level_set) can change at a level checkpoint.
        public void SetDatabase(LevelDatabaseSO database) => _database = database;

        public async UniTask<LevelConfigSO> LoadLevelAsync(
            int levelId,
            bool reuseMapInstance,
            CancellationToken cancellationToken)
        {
            if (_database == null)
            {
                GameLogger.LogError("[LevelLoader] Cannot load level: LevelDatabaseSO is null.");
                return null;
            }

            var config = _database.GetConfig(levelId);
            if (config == null) return null;

            return await LoadConfigAsync(config, reuseMapInstance, PlayerSpawnMode.FreshRun, cancellationToken);
        }

        // Load theo config (dùng cho cả level thường lẫn phase 2/3 của Multi-Phase).
        public async UniTask<LevelConfigSO> LoadConfigAsync(
            LevelConfigSO config,
            bool reuseMapInstance,
            PlayerSpawnMode spawnMode,
            CancellationToken cancellationToken)
        {
            if (config == null) return null;

            if (config.mapGraphSO == null)
            {
                GameLogger.LogError($"[LevelLoader] Config '{config.name}' has no MapGraphSO.");
                return null;
            }

            bool themeChanged = !_hasCurrentTheme || _currentTheme != config.enemyTheme;
            bool mapTypeChanged = !_hasCurrentMapType || _currentMapType != config.mapType;
            bool releaseLevelItemAddressables = !reuseMapInstance;
            bool canReuseCurrentMapInstance = reuseMapInstance &&
                                              !mapTypeChanged &&
                                              _currentMapInstance != null &&
                                              _currentMapGraph == config.mapGraphSO;

            UnloadCurrentLevel(
                clearThemedPools: themeChanged,
                destroyMapInstance: !canReuseCurrentMapInstance,
                releaseMapAddressables: mapTypeChanged,
                clearLevelAddressablePools: releaseLevelItemAddressables,
                releaseItemAddressables: releaseLevelItemAddressables);
            if (themeChanged)
            {
                _enemyAddressableProvider.ReleaseAll();
                _hasCurrentTheme = false;
            }

            bool entityAssetsReady = await _enemyAddressableProvider.PreloadEnemyBossAsync(config, cancellationToken);
            if (!entityAssetsReady)
            {
                GameLogger.LogError($"[LevelLoader] Failed to load enemy/boss addressables for '{config.name}'.");
                UnloadCurrentLevel(
                    clearThemedPools: themeChanged,
                    destroyMapInstance: true,
                    releaseMapAddressables: mapTypeChanged,
                    clearLevelAddressablePools: true,
                    releaseItemAddressables: true);
                return null;
            }

            bool itemAssetsReady = await _itemAddressableProvider.PreloadItemsAsync(config, cancellationToken);
            if (!itemAssetsReady)
            {
                GameLogger.LogError($"[LevelLoader] Failed to load item addressables for '{config.name}'.");
                UnloadCurrentLevel(
                    clearThemedPools: themeChanged,
                    destroyMapInstance: true,
                    releaseMapAddressables: mapTypeChanged,
                    clearLevelAddressablePools: true,
                    releaseItemAddressables: true);
                return null;
            }

            bool decorAssetsReady = await _decorAddressableProvider.PreloadDecorsAsync(config, cancellationToken);
            if (!decorAssetsReady)
            {
                GameLogger.LogError($"[LevelLoader] Failed to load decor addressables for '{config.name}'.");
                UnloadCurrentLevel(
                    clearThemedPools: themeChanged,
                    destroyMapInstance: true,
                    releaseMapAddressables: mapTypeChanged,
                    clearLevelAddressablePools: true,
                    releaseItemAddressables: true);
                return null;
            }

            bool levelEntityAssetsReady = await _levelEntityAddressableProvider.PreloadAsync(config, cancellationToken);
            if (!levelEntityAssetsReady)
            {
                GameLogger.LogError($"[LevelLoader] Failed to load door/gate addressables for '{config.name}'.");
                UnloadCurrentLevel(
                    clearThemedPools: themeChanged,
                    destroyMapInstance: true,
                    releaseMapAddressables: mapTypeChanged,
                    clearLevelAddressablePools: true,
                    releaseItemAddressables: true);
                return null;
            }
            
            cancellationToken.ThrowIfCancellationRequested();

            if (!canReuseCurrentMapInstance)
            {
                _currentMapInstance = await _mapAddressableProvider.LoadMapAsync(
                    config.mapGraphSO,
                    _mapParent,
                    cancellationToken);
            }

            if (_currentMapInstance == null)
            {
                GameLogger.LogError(
                    $"[LevelLoader] '{config.name}' map graph '{config.mapGraphSO.name}' has no map prefab.");
                UnloadCurrentLevel();
                return null;
            }

            if (MapController.Current == null)
            {
                GameLogger.LogError("[LevelLoader] MapController.Current is null after map instantiate. Check map prefab.");
                UnloadCurrentLevel();
                return null;
            }

            cancellationToken.ThrowIfCancellationRequested();

            _currentMapInstance.Initialize(config.mapGraphSO);
            _currentMapGraph = config.mapGraphSO;
            _currentMapType = config.mapType;
            _hasCurrentMapType = true;

            SpawnEntities(config);

            var startNode = MapController.Current.GetNodeById(config.playerStartNodeId);
            if (startNode == null)
            {
                GameLogger.LogError(
                    $"[LevelLoader] Start node '{config.playerStartNodeId}' was not found in '{config.name}'.");
                UnloadCurrentLevel();
                return null;
            }

            if (_player == null)
            {
                GameLogger.LogError("[LevelLoader] PlayerController is null.");
                UnloadCurrentLevel();
                return null;
            }
            
            startNode.ClearEntities();
            if (spawnMode == PlayerSpawnMode.KeepState)
                _player.ContinueAtNode(startNode, config.isPlayerFaceRight);
            else
                _player.Initialize(startNode, config.playerStartPower, config.isPlayerFaceRight);

            _currentTheme = config.enemyTheme;
            _hasCurrentTheme = true;
            return config;
        }

        public void UnloadCurrentLevel(
            bool clearThemedPools = false,
            bool destroyMapInstance = true,
            bool releaseMapAddressables = true,
            bool clearLevelAddressablePools = true,
            bool releaseItemAddressables = true)
        {
            var releaseSet = new HashSet<BaseEntity>();
            var currentMap = _currentMapInstance != null ? _currentMapInstance : MapController.Current;

            if (currentMap != null)
            {
                foreach (var node in currentMap.GetAllNodes())
                {
                    foreach (var entity in node.BaseEntities)
                    {
                        if (entity != null)
                            releaseSet.Add(entity);
                    }
                }
            }

            foreach (var entity in _spawnedEntities)
            {
                if (entity != null)
                    releaseSet.Add(entity);
            }

            foreach (var entity in releaseSet)
            {
                entity.OnRemoved();
                _poolManager.Release(entity);
            }

            _spawnedEntities.Clear();
            currentMap?.ResetRuntimeState();

            if (clearThemedPools)
                _poolManager.ClearThemedPools();

            if (releaseItemAddressables)
                ReleaseItemAddressables();
            else if (clearLevelAddressablePools)
                _poolManager.ClearLevelAddressablePools();

            if (destroyMapInstance)
                DestroyCurrentMapInstance();

            if (releaseMapAddressables)
                ReleaseMapAddressables();
        }

        public void DestroyCurrentMapInstance()
        {
            if (_currentMapInstance != null)
                Object.Destroy(_currentMapInstance.gameObject);

            _currentMapInstance = null;
            _currentMapGraph = null;
        }

        public void ReleaseMapAddressables()
        {
            _hasCurrentMapType = false;
            _mapAddressableProvider.ReleaseAll();
        }

        public void ReleaseAddressableMap()
        {
            DestroyCurrentMapInstance();
            ReleaseMapAddressables();
        }

        public void ReleaseAddessableMap() => ReleaseAddressableMap();

        public void ReleaseAddressableEntities()
        {
            _poolManager.ClearThemedPools();
            _enemyAddressableProvider.ReleaseAll();
            ReleaseItemAddressables();
            _hasCurrentTheme = false;
        }

        public void ReleaseItemAddressables()
        {
            _poolManager.ClearLevelAddressablePools();
            _itemAddressableProvider.ReleaseAll();
            _decorAddressableProvider.ReleaseAll();
            _levelEntityAddressableProvider.ReleaseAll();
        }

        public void DespawnEntity(BaseEntity entity)
        {
            if (entity == null) return;

            _poolManager.Release(entity);
            _spawnedEntities.Remove(entity);
        }

        public EnemyEntity SpawnRuntimeEnemy(
            EnemyDataSO data,
            MapNode node,
            Vector3 spawnPos,
            bool faceRight,
            int effectivePower = -1,
            int spawnIndex = 0)
        {
            if (data == null || node == null)
                return null;

            if (data is BossEntityDataSO)
            {
                GameLogger.LogWarning("[LevelLoader] Runtime boss spawn is not supported yet.");
                return null;
            }

            var entity = _spawner.SpawnEnemy(data, node, spawnPos, faceRight, effectivePower, spawnIndex);
            if (entity == null)
                return null;

            _spawnedEntities.Add(entity);
            node.RefreshPowerDisplay();
            return entity;
        }

        private void SpawnEntities(LevelConfigSO config)
        {
            if (MapController.Current == null)
            {
                GameLogger.LogError("[LevelLoader] Cannot spawn entities: MapController.Current is null.");
                return;
            }

            var heroId = _player != null ? _player.Loadout?.HeroId : null;
            if (heroId != _lastItemHeroId)
            {
                _poolManager.ClearHeroItemPools();
                _lastItemHeroId = heroId;
            }

            foreach (var cfg in config.spawnConfigs)
            {
                var node = MapController.Current.GetNodeById(cfg.nodeId);
                if (node == null)
                {
                    GameLogger.LogWarning($"[LevelLoader] Node '{cfg.nodeId}' not found. Skip.");
                    continue;
                }

                if (cfg.entities == null || cfg.entities.Count == 0) continue;
                
                int entitiesCount = cfg.entities.Count;
                
                for (int i = 0; i < cfg.entities.Count; i++)
                {
                    var entry = cfg.entities[i];
                    if (entry?.data == null) continue;
                    
                    Vector2 offset = (cfg.offsets != null && i < cfg.offsets.Count)
                        ? cfg.offsets[i]
                        : Vector2.zero;
                    
                    Vector3 spawnPos = node.transform.position + new Vector3(offset.x, offset.y, 0f);

                    var entity = SpawnEntry(entry, node, spawnPos, cfg.faceRight, i);
                    if (entity != null)
                        _spawnedEntities.Add(entity);
                    if (entity is HeroTower.Hero.IHeroItemVisualTarget heroVisual)
                        heroVisual.ApplyHeroItemVisual(_player != null ? _player.Loadout : null);
                }

                node.RefreshPowerDisplay();
            }
            
            ApplyTeleportGatePairVisuals();
            LinkDecorEntities();
        }
        
        private void ApplyTeleportGatePairVisuals()
        {
            if (MapController.Current == null)
                return;

            var gates = MapController.Current.GetAllNodes()
                .SelectMany(node => node.Entities.OfType<TeleportGateEntity>())
                .Where(gate => gate != null && gate.PairId >= 0)
                .ToList();

            var groupsByType = gates
                .GroupBy(gate => gate.GateData != null ? gate.GateData.entityId : gate.EntityId);
            
            foreach (var typeGroup in groupsByType)
            {
                var pairGroups = typeGroup
                    .GroupBy(gate => gate.PairId)
                    .OrderBy(group => group.Key)
                    .ToList();

                for (int i = 0; i < pairGroups.Count; i++)
                {
                    var pair = pairGroups[i].ToList();
                    var gateData = pair[0].GateData;
                    if (gateData == null)
                        continue;

                    var colorSet = gateData.GetPairColorVariant(i);

                    foreach (var gate in pair)
                        gate.ApplyPairVisual(colorSet);
                }
            }
        }
        
        private void LinkDecorEntities()
        {
            if (MapController.Current == null)
                return;

            foreach (var node in MapController.Current.GetAllNodes())
            {
                var decors = node.Entities.OfType<DecorEntity>().ToList();
                if (decors.Count == 0) continue;

                var targets = node.Entities
                    .OfType<BaseEntity>()
                    .Where(e => e is not DecorEntity && e.IsDecorTarget)
                    .ToList();

                foreach (var decor in decors)
                    decor.LinkTargets(targets);
            }
        }

        private BaseEntity SpawnEnemyWithOverrides(EntityEntry entry, EnemyDataSO data, MapNode node, Vector3 spawnPos, bool faceRight, int spawnIndex)
        {
            var entity = _spawner.SpawnEnemy(data, node, spawnPos, faceRight, entry.GetEffectivePower(), spawnIndex, entry.GetEffectiveStopOffset());

            if (entity is BomberEntity bomberEntity)
                bomberEntity.SetExplosionRadiusOverride(entry.GetEffectiveExplosionRadius());

            if (entity is RangeEnemyEntity rangeEnemyEntity)
                rangeEnemyEntity.SetRangeAttackDamageOverride(entry.GetEffectiveRangeAttackDamage());

            return entity;
        }

        private BaseEntity SpawnRewardRoomWithOverrides(EntityEntry entry, RewardRoomDataSO data, MapNode node, Vector3 spawnPos, bool faceRight, int spawnIndex)
        {
            var entity = _spawner.SpawnRewardRoom(data, node, spawnPos, faceRight, spawnIndex, entry.GetEffectiveStopOffset());

            if (entity is RewardRoomEntity rewardRoomEntity && entry.overrideRewardRoomContent)
            {
                rewardRoomEntity.ApplyContentOverride(
                    entry.rewardRoomContentModeOverride,
                    entry.rewardRoomMysteryOverride,
                    entry.rewardRoomRewardsOverride,
                    entry.rewardRoomAmbushEnemyDataOverride,
                    entry.rewardRoomAmbushPowerOverride,
                    entry.rewardRoomAmbushSpawnOffsetOverride);
            }

            return entity;
        }

        private BaseEntity SpawnEntry(EntityEntry entry, MapNode node, Vector3 spawnPos, bool faceRight, int spawnIndex)
        {
            return entry.data switch
            {
                BossEntityDataSO boss       => _spawner.SpawnBoss(boss, node, spawnPos, faceRight, entry.GetEffectivePower(), spawnIndex, entry.GetEffectiveStopOffset()),
                EnemyDataSO enemy => SpawnEnemyWithOverrides(entry, enemy, node, spawnPos, faceRight, spawnIndex),
                ItemDataSO item             => _spawner.SpawnItem(item, node, spawnPos, faceRight, entry.GetEffectiveValue(), entry.GetEffectiveStopOffset(),
                                                entry.GetEffectiveItemType(), spawnIndex, entry.requireRewardedAd,
                                                prefabOverride: _player != null ? _player.Loadout?.ResolveMapItemPrefab(item) : null),
                PrincessDataSO princess     => _spawner.SpawnPrincess(princess, node, spawnPos, faceRight, spawnIndex, entry.GetEffectiveStopOffset()),
                CoinEntityDataSO coin       => _spawner.SpawnCoin(coin, node, spawnPos, faceRight, entry.GetEffectCoinValue(), spawnIndex, entry.GetEffectiveStopOffset()),
                EndRoomDataSO endRoom       => _spawner.SpawnEndRoom(endRoom, node, spawnPos, faceRight, spawnIndex, entry.GetEffectiveStopOffset()),
                RewardRoomDataSO rewardRoom => SpawnRewardRoomWithOverrides(entry, rewardRoom, node, spawnPos, faceRight, spawnIndex),
                TeleportGateDataSO gate     => _spawner.SpawnTeleportGate(gate, node, spawnPos, faceRight, entry.GetEffectiveTeleportPairId(), 
                                                entry.teleportOffset, spawnIndex, entry.GetEffectiveStopOffset()),
                DecorDataSO decor => _spawner.SpawnDecor(decor, node, spawnPos, faceRight, spawnIndex, entry.GetEffectiveStopOffset()),
                LeverDataSO lever => _spawner.SpawnLever(lever, node, spawnPos, faceRight,
                                        entry.GetEffectiveLeverTriggerId(), spawnIndex, entry.GetEffectiveStopOffset()),
                DoorDataSO door => _spawner.SpawnDoor(door, node, spawnPos, faceRight,
                    entry.GetEffectiveRequiredTriggerIds(), spawnIndex, entry.GetEffectiveStopOffset()),
                _                           => null
            };
        }
    }
}
