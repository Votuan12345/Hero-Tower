using System;
using System.Collections.Generic;
using UnityEngine;
using HeroTower.Shared;
using UnityEngine.AddressableAssets;

namespace HeroTower.Level
{
    [System.Serializable]
    public class MapTypeVisualEntry
    {
        public MapType mapType;
        public Color backgroundColor = Color.white;
        public AssetReferenceGameObject addressablePrefab;
    }
    
    [CreateAssetMenu(fileName = "MapTypeVisualConfig", menuName = "HeroTower/Level/MapTypeVisualConfig")]
    public class MapTypeVisualConfigSO : ScriptableObject
    {
        public List<MapTypeVisualEntry> entries = new();
        
        private Dictionary<MapType, MapTypeVisualEntry> _entryLookup;

        private void OnEnable()
        {
            CacheEntryLookup();
        }

        private void CacheEntryLookup()
        {
            if (_entryLookup != null && _entryLookup.Count != 0) return;
            
            _entryLookup = new Dictionary<MapType, MapTypeVisualEntry>();
            foreach (var entry in entries)
            {
                _entryLookup.TryAdd(entry.mapType, entry);
            }
        }
        
        public Color GetBackgroundColor(MapType mapType)
        {
            CacheEntryLookup();
            if (_entryLookup.TryGetValue(mapType, out var entry))
            {
                return entry.backgroundColor;
            }

            return Color.white;
        }

        public AssetReferenceGameObject GetAddressablePrefab(MapType mapType)
        {
            CacheEntryLookup();
            if (_entryLookup.TryGetValue(mapType, out var entry))
            {
                return entry.addressablePrefab;
            }
            return null;
        }
        
        public MapTypeVisualEntry GetEntry(MapType mapType)
        {
            CacheEntryLookup();
            if (_entryLookup.TryGetValue(mapType, out var entry))
            {
                return entry;
            }
            return null;
        }
    }
}