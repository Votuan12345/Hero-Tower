using System;
using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Level
{
    [Serializable]
    public class ItemUnlockEntry
    {
        [AssetsOnly, Required]
        [HorizontalGroup("Row", Width = 200), LabelWidth(40)]
        public ItemDataSO item;

        [HorizontalGroup("Row"), LabelWidth(90)]
        public int unlockAtLevel = 1;

        // ─── Display helper ──────────────────────────────────────────────────────
        public bool ShowProgress => item != null &&
            (item.itemType == ItemType.Buff || item.itemType == ItemType.Multiplier);
    }

    [CreateAssetMenu(fileName = "ItemUnlockDatabase", menuName = "HeroTower/Level/Item Unlock Database")]
    public class ItemUnlockDatabaseSO : ScriptableObject
    {
        [Title("Item Unlock Config")]
        [InfoBox("Chỉ Buff và Multiplier mới hiển thị tiến trình trong UI. " +
                 "Các loại khác (DeBuff, Key, Booster) vẫn có thể thêm vào để track.")]
        [ListDrawerSettings(ShowIndexLabels = true, DraggableItems = true)]
        [SerializeField] private List<ItemUnlockEntry> entries = new();

        // ─── Runtime cache ───────────────────────────────────────────────────────
        private Dictionary<string, ItemUnlockEntry> _map;

        private void OnEnable() => Build();

        public void Build()
        {
            _map = new Dictionary<string, ItemUnlockEntry>();
            foreach (var entry in entries)
            {
                if (entry?.item == null) continue;
                var id = entry.item.entityId;
                if (_map.ContainsKey(id))
                {
                    Debug.LogWarning($"[ItemUnlockDatabase] Duplicate entry: {id}", this);
                    continue;
                }
                _map[id] = entry;
            }
        }

        // ─── API ─────────────────────────────────────────────────────────────────
        
        public int GetUnlockLevel(string itemId)
        {
            if (_map == null) Build();
            return _map.TryGetValue(itemId, out var entry) ? entry.unlockAtLevel : -1;
        }
        
        public bool IsUnlocked(string itemId, int currentLevel)
        {
            var unlockLevel = GetUnlockLevel(itemId);
            return unlockLevel >= 0 && currentLevel >= unlockLevel;
        }
        
        public IReadOnlyList<ItemUnlockEntry> GetAll() => entries;
        
        public IEnumerable<ItemUnlockEntry> GetProgressItems()
        {
            foreach (var e in entries)
                if (e.ShowProgress) yield return e;
        }

#if UNITY_EDITOR
        [Button("Validate")]
        private void Validate()
        {
            int errors = 0;
            var seen = new HashSet<string>();
            foreach (var entry in entries)
            {
                if (entry?.item == null)
                {
                    Debug.LogError("[ItemUnlockDatabase] Entry có item null!", this);
                    errors++;
                    continue;
                }
                if (!seen.Add(entry.item.entityId))
                {
                    Debug.LogError($"[ItemUnlockDatabase] Duplicate: {entry.item.entityId}", this);
                    errors++;
                }
                if (entry.unlockAtLevel < 1)
                {
                    Debug.LogWarning($"[ItemUnlockDatabase] unlockAtLevel < 1 cho item '{entry.item.entityId}'", this);
                }
            }
            if (errors == 0)
                Debug.Log("[ItemUnlockDatabase] ✓ Validate passed.");
        }
#endif
    }
}