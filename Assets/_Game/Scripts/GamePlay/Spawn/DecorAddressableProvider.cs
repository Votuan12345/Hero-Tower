using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using HeroTower.Entities;
using UnityEngine;

namespace HeroTower.Level
{
    public sealed class DecorAddressableProvider
    {
        private readonly AddressablePrefabByDataCache<DecorDataSO> _cache = new(
            data => data.addressablePrefab,
            GetEditorFallback,
            "DecorAddressableProvider");

        public async UniTask<bool> PreloadDecorsAsync(LevelConfigSO config, CancellationToken cancellationToken)
        {
            if (config?.spawnConfigs == null)
                return true;

            var requested = new HashSet<DecorDataSO>();
            foreach (var spawnConfig in config.spawnConfigs)
            {
                if (spawnConfig?.entities == null) continue;

                foreach (var entry in spawnConfig.entities)
                {
                    if (entry?.data is DecorDataSO decorData && decorData.HasAddressablePrefab)
                        requested.Add(decorData);
                }
            }

            return await _cache.PreloadAsync(requested, cancellationToken);
        }

        public bool TryGetDecorPrefab(DecorDataSO data, out GameObject prefab)
        {
            prefab = null;
            if (data == null || !data.HasAddressablePrefab)
                return false;

            return _cache.TryGetPrefab(data, out prefab);
        }

        public void ReleaseAll() => _cache.ReleaseAll();

        private static GameObject GetEditorFallback(DecorDataSO data)
        {
#if UNITY_EDITOR
            return data.GetEditorPrefab();
#else
            return null;
#endif
        }
    }
}