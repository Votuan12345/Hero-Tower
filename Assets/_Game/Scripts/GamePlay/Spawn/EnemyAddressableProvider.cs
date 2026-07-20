using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Entities;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace HeroTower.Level
{
    public sealed class EnemyAddressableProvider
    {
        private readonly Dictionary<string, AsyncOperationHandle<GameObject>> _handlesByKey = new();
        private readonly Dictionary<EnemyDataSO, GameObject> _prefabsByData = new();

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

            bool success = true;
            foreach (var enemyData in requested)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var prefab = await LoadEnemyPrefabAsync(enemyData, cancellationToken);
                if (prefab == null)
                    success = false;
            }

            return success;
        }

        public bool TryGetEnemyPrefab(EnemyDataSO data, out GameObject prefab)
        {
            prefab = null;

            if (data == null)
                return false;

            if (_prefabsByData.TryGetValue(data, out prefab) && prefab != null)
                return true;

#if UNITY_EDITOR
            prefab = data.GetEditorPrefab();
            return prefab != null;
#else
            return false;
#endif
        }

        public void ReleaseAll()
        {
            foreach (var handle in _handlesByKey.Values)
            {
                if (handle.IsValid())
                    Addressables.Release(handle);
            }

            _handlesByKey.Clear();
            _prefabsByData.Clear();
        }

        private async UniTask<GameObject> LoadEnemyPrefabAsync(
            EnemyDataSO data,
            CancellationToken cancellationToken)
        {
            if (data == null)
                return null;

            if (_prefabsByData.TryGetValue(data, out var cachedPrefab) && cachedPrefab != null)
                return cachedPrefab;

            if (data.addressablePrefab == null || !data.addressablePrefab.RuntimeKeyIsValid())
            {
#if UNITY_EDITOR
                var editorPrefab = data.GetEditorPrefab();
                if (editorPrefab != null)
                {
                    _prefabsByData[data] = editorPrefab;
                    GameLogger.LogWarning(
                        $"[EntityAddressableProvider] '{data.name}' has no addressable prefab. Using editor prefab fallback.");
                    return editorPrefab;
                }
#endif

                GameLogger.LogError($"[EntityAddressableProvider] Missing addressable prefab for '{data.name}'.");
                return null;
            }

            string runtimeKey = data.addressablePrefab.RuntimeKey.ToString();
            if (_handlesByKey.TryGetValue(runtimeKey, out var cachedHandle))
            {
                await WaitForHandleAsync(cachedHandle, cancellationToken);
                var sharedPrefab = cachedHandle.Status == AsyncOperationStatus.Succeeded
                    ? cachedHandle.Result
                    : null;

                if (sharedPrefab != null)
                    _prefabsByData[data] = sharedPrefab;

                return sharedPrefab;
            }

            var handle = Addressables.LoadAssetAsync<GameObject>(data.addressablePrefab.RuntimeKey);
            _handlesByKey[runtimeKey] = handle;

            try
            {
                await WaitForHandleAsync(handle, cancellationToken);
            }
            catch (System.OperationCanceledException)
            {
                if (handle.IsValid())
                    Addressables.Release(handle);

                _handlesByKey.Remove(runtimeKey);
                throw;
            }

            if (handle.Status != AsyncOperationStatus.Succeeded || handle.Result == null)
            {
                GameLogger.LogError($"[EntityAddressableProvider] Failed to load enemy prefab '{data.name}'.");

                if (handle.IsValid())
                    Addressables.Release(handle);

                _handlesByKey.Remove(runtimeKey);
                return null;
            }

            _prefabsByData[data] = handle.Result;
            return handle.Result;
        }

        private static async UniTask WaitForHandleAsync(
            AsyncOperationHandle<GameObject> handle,
            CancellationToken cancellationToken)
        {
            await UniTask.WaitUntil(() => handle.IsDone, cancellationToken: cancellationToken);
        }
    }
}
