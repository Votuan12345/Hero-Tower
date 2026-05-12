using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Player;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Level
{
    public class LevelLoader
    {
        private readonly List<BaseEntity> _spawnedEntities = new();
        private readonly LevelDatabaseSO _database;
        private readonly PlayerController _player;

        private readonly Transform _mapParent;
        
        private GameObject _currentMapInstance;

        public LevelLoader(LevelDatabaseSO database, PlayerController player, Transform mapParent)
        {
            _database = database;
            _player = player;
            _mapParent = mapParent;
        }

        public LevelConfigSO LoadLevel(int levelId)
        {
            UnloadCurrentLevel();

            if (_database == null)
            {
                Debug.LogError("[LevelLoader] Cannot load level: LevelDatabaseSO is null.");
                return null;
            }

            var config = _database.GetConfig(levelId);
            if (config == null) return null;

            if (config.mapGraphSO == null)
            {
                Debug.LogError($"[LevelLoader] Level {levelId} has no MapGraphSO.");
                return null;
            }

            if (config.mapGraphSO.MapPrefab == null)
            {
                Debug.LogError($"[LevelLoader] Level {levelId} map graph '{config.mapGraphSO.name}' has no map prefab.");
                return null;
            }

            _currentMapInstance = Object.Instantiate(config.mapGraphSO.MapPrefab, _mapParent);

            if (MapController.Current == null)
            {
                Debug.LogError("[LevelLoader] MapController.Current is null after map instantiate. Check map prefab.");
                UnloadCurrentLevel();
                return null;
            }

            SpawnEntities(config);

            var startNode = MapController.Current.GetNodeById(config.playerStartNodeId);
            if (startNode == null)
            {
                Debug.LogError($"[LevelLoader] Start node '{config.playerStartNodeId}' was not found in level {levelId}.");
                UnloadCurrentLevel();
                return null;
            }

            if (_player == null)
            {
                Debug.LogError("[LevelLoader] PlayerController is null.");
                UnloadCurrentLevel();
                return null;
            }

            _player.Initialize(startNode, config.playerStartPower);
            return config;
        }

        public void UnloadCurrentLevel()
        {
            foreach (var entity in _spawnedEntities)
            {
                if (entity == null) continue;

                // TODO: Thay bang ObjectPool.Return() sau nay.
                Object.Destroy(entity.gameObject);
            }

            _spawnedEntities.Clear();

            if (_currentMapInstance != null)
            {
                Object.Destroy(_currentMapInstance);
                _currentMapInstance = null;
            }
        }

        private void SpawnEntities(LevelConfigSO config)
        {
            if (MapController.Current == null)
            {
                Debug.LogError("[LevelLoader] Cannot spawn entities: MapController.Current is null.");
                return;
            }

            var effectivePool = config.GetEffectiveEnemyPool();

            foreach (var cfg in config.spawnConfigs)
            {
                var node = MapController.Current.GetNodeById(cfg.nodeId);
                if (node == null)
                {
                    Debug.LogWarning($"[LevelLoader] Node '{cfg.nodeId}' not found. Skip spawn config.");
                    continue;
                }

                if (cfg.spawnMode == SpawnMode.Manual)
                {
                    var entity = SpawnManual(cfg, node);
                    if (entity != null)
                        _spawnedEntities.Add(entity);

                    continue;
                }

                if (cfg.spawnMode == SpawnMode.Random)
                    SpawnRandomEnemies(cfg, node, effectivePool);
            }
        }

        private BaseEntity SpawnManual(NodeSpawnConfig cfg, MapNode node)
        {
            return cfg.entityDataSO switch
            {
                BossEntityDataSO bossData => SpawnBossManual(bossData, node),
                EnemyDataSO enemyData => EntitySpawner.SpawnEnemy(enemyData, node),
                ItemDataSO itemData => EntitySpawner.SpawnItem(itemData, node),
                PrincessDataSO princessData => EntitySpawner.SpawnPrincess(princessData, node),
                null => LogMissingManualEntity(cfg),
                _ => LogUnsupportedManualEntity(cfg)
            };
        }

        private static BossEntity SpawnBossManual(BossEntityDataSO bossData, MapNode node)
        {
            return EntitySpawner.SpawnBoss(bossData, node);
        }

        private void SpawnRandomEnemies(NodeSpawnConfig cfg, MapNode node, IReadOnlyList<EnemyDataSO> effectivePool)
        {
            if (effectivePool == null || effectivePool.Count == 0)
            {
                Debug.LogWarning($"[LevelLoader] Enemy pool is empty. Skip random spawn on node '{cfg.nodeId}'.");
                return;
            }

            for (var i = 0; i < cfg.enemyCount; i++)
            {
                var randomData = effectivePool[Random.Range(0, effectivePool.Count)];
                var entity = EntitySpawner.SpawnEnemy(randomData, node);
                if (entity != null)
                    _spawnedEntities.Add(entity);
            }
        }

        private static BaseEntity LogMissingManualEntity(NodeSpawnConfig cfg)
        {
            Debug.LogWarning($"[LevelLoader] Manual spawn on node '{cfg.nodeId}' has no entity data.");
            return null;
        }

        private static BaseEntity LogUnsupportedManualEntity(NodeSpawnConfig cfg)
        {
            Debug.LogWarning($"[LevelLoader] Unsupported manual entity data on node '{cfg.nodeId}': {cfg.entityDataSO.GetType().Name}.");
            return null;
        }
    }
}
