using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Game.Core
{
    public sealed class AddressablePrefabByDataCache<TData> where TData : class
    {
        private readonly Dictionary<TData, GameObject> _prefabsByData = new();
        private readonly AddressableHandleCache _handleCache = new();
        private readonly Func<TData, AssetReferenceGameObject> _referenceSelector;
        private readonly Func<TData, GameObject> _editorFallbackSelector;
        private readonly string _logTag;

        public AddressablePrefabByDataCache(
            Func<TData, AssetReferenceGameObject> referenceSelector,
            Func<TData, GameObject> editorFallbackSelector,
            string logTag)
        {
            _referenceSelector = referenceSelector;
            _editorFallbackSelector = editorFallbackSelector;
            _logTag = logTag;
        }

        public async UniTask<bool> PreloadAsync(IEnumerable<TData> dataSet, CancellationToken token)
        {
            var success = true;
            foreach (var data in dataSet)
            {
                token.ThrowIfCancellationRequested();
                if (await LoadAsync(data, token) == null)
                    success = false;
            }

            return success;
        }

        public async UniTask<GameObject> LoadAsync(TData data, CancellationToken token)
        {
            if (data == null) return null;

            if (_prefabsByData.TryGetValue(data, out var cached) && cached != null)
                return cached;

            var reference = _referenceSelector(data);
            if (reference == null || !reference.RuntimeKeyIsValid())
            {
                var editorPrefab = _editorFallbackSelector(data);
                if (editorPrefab != null)
                {
                    _prefabsByData[data] = editorPrefab;
                    GameLogger.LogWarning($"[{_logTag}] '{data}' has no addressable prefab. Using editor prefab fallback.");
                    return editorPrefab;
                }

                GameLogger.LogError($"[{_logTag}] Missing addressable prefab for '{data}'.");
                return null;
            }

            var prefab = await _handleCache.LoadAsync(reference, token, _logTag);
            if (prefab != null)
                _prefabsByData[data] = prefab;

            return prefab;
        }

        public bool TryGetPrefab(TData data, out GameObject prefab)
        {
            prefab = null;
            if (data == null) return false;

            if (_prefabsByData.TryGetValue(data, out prefab) && prefab != null)
                return true;

            prefab = _editorFallbackSelector(data);
            return prefab != null;
        }

        public void ReleaseAll()
        {
            _handleCache.ReleaseAll();
            _prefabsByData.Clear();
        }
    }
}