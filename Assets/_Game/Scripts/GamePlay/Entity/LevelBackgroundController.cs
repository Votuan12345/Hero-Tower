using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Level
{
    public class LevelBackgroundController : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer backgroundRenderer;
        [SerializeField] private MapTypeVisualConfigSO themeVisualConfig;

        [Tooltip("Cha chứa background prefab được instantiate. Để trống sẽ dùng transform của chính component này.")]
        [SerializeField] private Transform backgroundRoot;

        private readonly AddressableHandleCache _handleCache = new();
        private GameObject _currentBackgroundInstance;
        private MapType _currentMapType;
        private bool _hasCurrentMapType;

        public void ApplyColorTheme(MapType mapType)
        {
            if (themeVisualConfig == null)
            {
                Debug.LogError("[LevelBackgroundController] ApplyColorTheme failed: config is null.");
                return;
            }

            ApplyColor(themeVisualConfig.GetBackgroundColor(mapType));
        }

        public Color GetColorTheme(MapType mapType)
        {
            if (themeVisualConfig == null)
            {
                Debug.LogError("[LevelBackgroundController] GetColorTheme failed: config is null.");
                return Color.white;
            }

            return themeVisualConfig.GetBackgroundColor(mapType);
        }
        
        public async UniTask EnsureBackgroundAsync(MapType mapType, CancellationToken token)
        {
            bool mapTypeChanged = !_hasCurrentMapType || _currentMapType != mapType;
            if (!mapTypeChanged)
                return;

            var instance = await LoadBackgroundInstanceAsync(mapType, token);
            if (instance == null)
            {
                GameLogger.LogWarning(
                    $"[LevelBackgroundController] Failed to load background for '{mapType}'. Keeping previous instance.");
                return;
            }

            DestroyCurrentBackgroundInstance();
            _currentBackgroundInstance = instance;
            _currentMapType = mapType;
            _hasCurrentMapType = true;
        }

        private async UniTask<GameObject> LoadBackgroundInstanceAsync(MapType mapType, CancellationToken token)
        {
            if (themeVisualConfig == null)
            {
                Debug.LogError("[LevelBackgroundController] LoadBackgroundInstanceAsync failed: config is null.");
                return null;
            }

            var prefabReference = themeVisualConfig.GetAddressablePrefab(mapType);
            var prefab = await _handleCache.LoadAsync(prefabReference, token, "LevelBackgroundController");
            if (prefab == null)
                return null;

            var parent = backgroundRoot != null ? backgroundRoot : transform;
            return Instantiate(prefab, parent);
        }

        private void DestroyCurrentBackgroundInstance()
        {
            if (_currentBackgroundInstance == null)
                return;

            Destroy(_currentBackgroundInstance);
            _currentBackgroundInstance = null;
        }

        private void ApplyColor(Color color)
        {
            if (backgroundRenderer == null) return;
            backgroundRenderer.color = color;
        }

        public void ReleaseAll()
        {
            DestroyCurrentBackgroundInstance();
            _handleCache.ReleaseAll();
            _hasCurrentMapType = false;
        }
    }
}