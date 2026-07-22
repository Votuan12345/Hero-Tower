using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using UnityEngine;

namespace HeroTower.Map
{
    public sealed class MapAddressableProvider
    {
        private readonly AddressableHandleCache _handleCache = new();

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

            var prefab = await _handleCache.LoadAsync(reference, token, "MapAddressableProvider");
            if (prefab == null)
                return null;

            var instance = Object.Instantiate(prefab, parent);
            var mapController = instance.GetComponent<MapController>();
            if (mapController != null)
                return mapController;

            Debug.LogError($"[MapAddressableProvider] Map prefab '{prefab.name}' has no MapController.");
            Object.Destroy(instance);
            return null;
        }

        public void ReleaseAll() => _handleCache.ReleaseAll();

        public void Release() => ReleaseAll();
    }
}