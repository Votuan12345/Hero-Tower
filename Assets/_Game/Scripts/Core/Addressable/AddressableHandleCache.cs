using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Game.Core
{
    public sealed class AddressableHandleCache
    {
        private readonly Dictionary<string, AsyncOperationHandle<GameObject>> _handlesByKey = new();

        public async UniTask<GameObject> LoadAsync(
            AssetReferenceGameObject reference,
            CancellationToken token,
            string logTag)
        {
            if (reference == null || !reference.RuntimeKeyIsValid())
                return null;

            var key = reference.RuntimeKey.ToString();
            var loadedNewHandle = false;

            if (!_handlesByKey.TryGetValue(key, out var handle) || !handle.IsValid())
            {
                handle = Addressables.LoadAssetAsync<GameObject>(reference.RuntimeKey);
                _handlesByKey[key] = handle;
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
                GameLogger.LogError($"[{logTag}] Failed to load addressable prefab for key '{key}'.");

                if (loadedNewHandle)
                    Release(key);

                return null;
            }

            return handle.Result;
        }

        public void Release(string key)
        {
            if (!_handlesByKey.TryGetValue(key, out var handle))
                return;

            if (handle.IsValid())
                Addressables.Release(handle);

            _handlesByKey.Remove(key);
        }

        public void ReleaseAllExcept(string keepKey)
        {
            foreach (var key in new List<string>(_handlesByKey.Keys))
                if (key != keepKey) Release(key);
        }

        public void ReleaseAll()
        {
            foreach (var key in new List<string>(_handlesByKey.Keys))
                Release(key);
        }
    }
}