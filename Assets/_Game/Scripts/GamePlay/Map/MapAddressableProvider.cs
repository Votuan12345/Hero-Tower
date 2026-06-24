using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace HeroTower.Map
{
    public sealed class MapAddressableProvider
    {
        private AsyncOperationHandle<GameObject>? _currentHandle;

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

            var handle = Addressables.LoadAssetAsync<GameObject>(reference.RuntimeKey);
            _currentHandle = handle;

            try
            {
                await UniTask.WaitUntil(() => handle.IsDone, cancellationToken: token);
            }
            catch (System.OperationCanceledException)
            {
                Release();
                throw;
            }

            if (handle.Status != AsyncOperationStatus.Succeeded || handle.Result == null)
            {
                Debug.LogError($"[MapAddressableProvider] Failed to load map prefab for '{mapGraphSO.name}'.");
                Release();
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

        public void Release()
        {
            if (_currentHandle == null)
                return;

            var handle = _currentHandle.Value;
            if (handle.IsValid())
                Addressables.Release(handle);

            _currentHandle = null;
        }
    }
}
