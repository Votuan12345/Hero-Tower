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
        private readonly EntityPoolManager _poolManager;
        private readonly EntitySpawner _spawner;

        private MapController _currentMapInstance;

        public LevelLoader(LevelDatabaseSO database, PlayerController player,
            Transform mapParent, Transform entityRoot)  
        {
            _database    = database;
            _player      = player;
            _mapParent   = mapParent;
            _poolManager = new EntityPoolManager(entityRoot);
            _spawner     = new EntitySpawner(_poolManager);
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
                Debug.LogError(
                    $"[LevelLoader] Level {levelId} map graph '{config.mapGraphSO.name}' has no map prefab.");
                return null;
            }

            _currentMapInstance = Object.Instantiate(config.mapGraphSO.MapPrefab, _mapParent);
            
            if (MapController.Current == null)
            {
                Debug.LogError("[LevelLoader] MapController.Current is null after map instantiate. Check map prefab.");
                UnloadCurrentLevel();
                return null;
            }
            
            _currentMapInstance.Initialize(config.mapGraphSO);
            SpawnEntities(config);

            var startNode = MapController.Current.GetNodeById(config.playerStartNodeId);
            if (startNode == null)
            {
                Debug.LogError(
                    $"[LevelLoader] Start node '{config.playerStartNodeId}' was not found in level {levelId}.");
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
            if (MapController.Current != null)
                foreach (var node in MapController.Current.GetAllNodes())
                    node.ResetVisited();
            
            foreach (var entity in _spawnedEntities)
                _poolManager.Release(entity);

            _spawnedEntities.Clear();

            if (_currentMapInstance != null)
            {
                Object.Destroy(_currentMapInstance.gameObject);
                _currentMapInstance = null;
            }
        }

        private void SpawnEntities(LevelConfigSO config)
        {
            if (MapController.Current == null)
            {
                GameLogger.LogError("[LevelLoader] Cannot spawn entities: MapController.Current is null.");
                return;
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

                for (int i = 0; i < cfg.entities.Count; i++)
                {
                    var entry = cfg.entities[i];
                    if (entry?.data == null) continue;

                    Vector2 offset = (cfg.offsets != null && i < cfg.offsets.Count)
                        ? cfg.offsets[i]
                        : Vector2.zero;

                    Vector3 spawnPos = node.transform.position + new Vector3(offset.x, offset.y, 0f);

                    var entity = SpawnEntry(entry, node, spawnPos, cfg.faceRight);
                    if (entity != null)
                        _spawnedEntities.Add(entity);
                }
            }
        }

        private BaseEntity SpawnEntry(EntityEntry entry, MapNode node, Vector3 spawnPos, bool faceRight)
        {
            return entry.data switch
            {
                BossEntityDataSO boss       => _spawner.SpawnBoss(boss, node, spawnPos, faceRight, entry.GetEffectivePower()),
                EnemyDataSO enemy           => _spawner.SpawnEnemy(enemy, node, spawnPos, faceRight, entry.GetEffectivePower()),
                ItemDataSO item             => _spawner.SpawnItem(item, node, spawnPos, faceRight, entry.GetEffectiveValue(), entry.GetEffectiveItemType()),
                PrincessDataSO princess     => _spawner.SpawnPrincess(princess, node, spawnPos, faceRight),
                CoinEntityDataSO coin       => _spawner.SpawnCoin(coin, node, spawnPos, faceRight, entry.GetEffectCoinValue()),
                _                           => null
            };
        }
    }
}
