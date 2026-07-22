using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using HeroTower.Entities;
using UnityEngine;

namespace HeroTower.Level
{
    public sealed class EnemyAddressableProvider
    {
        private readonly AddressablePrefabByDataCache<EnemyDataSO> _cache = new(
            data => data.addressablePrefab,
            GetEditorFallback,
            "EnemyAddressableProvider");

        public async UniTask<bool> PreloadEnemyBossAsync(LevelConfigSO config, CancellationToken cancellationToken)
        {
            if (config?.spawnConfigs == null)
                return true;

            var requested = new HashSet<EnemyDataSO>();
            foreach (var spawnConfig in config.spawnConfigs)
            {
                if (spawnConfig?.entities == null)
                    continue;

                foreach (var entry in spawnConfig.entities)
                {
                    if (entry?.data is EnemyDataSO enemyData)
                    {
                        requested.Add(enemyData);
                    }
                    else if (entry?.data is RewardRoomDataSO rewardRoomData &&
                             rewardRoomData.HasAmbushEnemy)
                    {
                        requested.Add(rewardRoomData.ambushEnemyData);
                    }
                }
            }

            return await _cache.PreloadAsync(requested, cancellationToken);
        }

        public bool TryGetEnemyPrefab(EnemyDataSO data, out GameObject prefab) => _cache.TryGetPrefab(data, out prefab);

        public void ReleaseAll() => _cache.ReleaseAll();

        private static GameObject GetEditorFallback(EnemyDataSO data)
        {
#if UNITY_EDITOR
            return data.GetEditorPrefab();
#else
            return null;
#endif
        }
    }
}