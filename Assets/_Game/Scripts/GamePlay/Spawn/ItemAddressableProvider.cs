using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using HeroTower.Entities;
using UnityEngine;

namespace HeroTower.Level
{
    public sealed class ItemAddressableProvider
    {
        private readonly AddressablePrefabByDataCache<ItemDataSO> _cache = new(
            data => data.addressablePrefab,
            GetEditorFallback,
            "ItemAddressableProvider");

        public async UniTask<bool> PreloadItemsAsync(LevelConfigSO config, CancellationToken cancellationToken)
        {
            if (config?.spawnConfigs == null)
                return true;

            var requested = new HashSet<ItemDataSO>();
            foreach (var spawnConfig in config.spawnConfigs)
            {
                if (spawnConfig?.entities == null)
                    continue;

                foreach (var entry in spawnConfig.entities)
                {
                    if (entry?.data is ItemDataSO itemData && itemData.HasAddressablePrefab)
                        requested.Add(itemData);
                }
            }

            return await _cache.PreloadAsync(requested, cancellationToken);
        }

        public bool TryGetItemPrefab(ItemDataSO data, out GameObject prefab)
        {
            prefab = null;
            if (data == null || !data.HasAddressablePrefab)
                return false;

            return _cache.TryGetPrefab(data, out prefab);
        }

        public void ReleaseAll() => _cache.ReleaseAll();

        private static GameObject GetEditorFallback(ItemDataSO data)
        {
#if UNITY_EDITOR
            return data.GetEditorPrefab();
#else
            return null;
#endif
        }
    }
}