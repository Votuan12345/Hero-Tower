using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using HeroTower.Entities;
using UnityEngine;

namespace HeroTower.Level
{
    // Door / TeleportGate: nạp theo level, giải phóng cùng decor.
    public sealed class LevelEntityAddressableProvider
    {
        private readonly AddressablePrefabByDataCache<EntityDataSO> _cache = new(
            data => ((IAddressableEntityData)data).AddressablePrefab,
            GetEditorFallback,
            "LevelEntityAddressableProvider");

        public async UniTask<bool> PreloadAsync(LevelConfigSO config, CancellationToken cancellationToken)
        {
            if (config?.spawnConfigs == null)
                return true;

            var requested = new HashSet<EntityDataSO>();
            foreach (var spawnConfig in config.spawnConfigs)
            {
                if (spawnConfig?.entities == null) continue;

                foreach (var entry in spawnConfig.entities)
                {
                    if (entry?.data is IAddressableEntityData { HasAddressablePrefab: true })
                        requested.Add(entry.data);
                }
            }

            return await _cache.PreloadAsync(requested, cancellationToken);
        }

        public bool TryGetPrefab(EntityDataSO data, out GameObject prefab)
        {
            prefab = null;
            if (data is not IAddressableEntityData { HasAddressablePrefab: true })
                return false;

            return _cache.TryGetPrefab(data, out prefab);
        }

        public void ReleaseAll() => _cache.ReleaseAll();

        private static GameObject GetEditorFallback(EntityDataSO data)
        {
#if UNITY_EDITOR
            return data.GetEditorPrefab();
#else
            return null;
#endif
        }
    }
}
