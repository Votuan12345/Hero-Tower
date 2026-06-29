using System.Threading;
using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace HeroTower.Map
{
    public sealed class MapAddressableProvider
    {
        private readonly Dictionary<string, AsyncOperationHandle<GameObject>> _handles = new();

        public async UniTask<MapController> LoadMapAsync(
            MapGraphSO mapGraphSO,
            Transform parent,
            CancellationToken token)
        {
            if (mapGraphSO == null)
            {
                Debug.LogError("[MapAddressableProvider] MapGraphSO is null.");
                return null;
            }

            var reference = mapGraphSO.MapPrefabReference;
            if (reference == null || !reference.RuntimeKeyIsValid())
            {
#if UNITY_EDITOR
                if (mapGraphSO.MapPrefabEditor != null)
                {
                    var editorInstance = Object.Instantiate(mapGraphSO.MapPrefabEditor.gameObject, parent);
                    return editorInstance.GetComponent<MapController>();
                }
#endif

                Debug.LogError($"[MapAddressableProvider] Missing map prefab reference for '{mapGraphSO.name}'.");
                return null;
            }

            var key = reference.RuntimeKey.ToString();
            var loadedNewHandle = false;

            if (!_handles.TryGetValue(key, out var handle) || !handle.IsValid())
            {
                handle = Addressables.LoadAssetAsync<GameObject>(reference.RuntimeKey);
                _handles[key] = handle;
                loadedNewHandle = true;
            }

            try
            {
                if (!handle.IsDone)
                    await UniTask.WaitUntil(() => handle.IsDone, cancellationToken: token);
            }
            catch (System.OperationCanceledException)
            {
                if (loadedNewHandle)
                    Release(key);

                throw;
            }

            if (handle.Status != AsyncOperationStatus.Succeeded || handle.Result == null)
            {
                Debug.LogError($"[MapAddressableProvider] Failed to load map prefab for '{mapGraphSO.name}'.");
                Release(key);
                return null;
            }

            var instance = Object.Instantiate(handle.Result, parent);
            var mapController = instance.GetComponent<MapController>();
            if (mapController != null)
                return mapController;

            Debug.LogError($"[MapAddressableProvider] Map prefab '{handle.Result.name}' has no MapController.");
            Object.Destroy(instance);
            return null;
        }

        public void ReleaseAll()
        {
            foreach (var key in new List<string>(_handles.Keys))
                Release(key);
        }

        public void Release() => ReleaseAll();

        private void Release(string key)
        {
            if (!_handles.TryGetValue(key, out var handle))
                return;

            if (handle.IsValid())
                Addressables.Release(handle);

            _handles.Remove(key);
        }
    }
}
