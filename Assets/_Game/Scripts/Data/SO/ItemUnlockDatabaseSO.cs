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
        [Tooltip("Level thực (1-based). Ví dụ: 4 = level 4.")]
        public int unlockAtLevel = 1;

        public bool ShowProgress => item != null &&
            (item.itemType == ItemType.Buff || item.itemType == ItemType.Multiplier);
    }

    [CreateAssetMenu(fileName = "ItemUnlockDatabase", menuName = "HeroTower/Level/Item Unlock Database")]
    public class ItemUnlockDatabaseSO : ScriptableObject
    {
        [Title("Item Unlock Config")]
        [InfoBox("Chỉ Buff và Multiplier mới hiển thị tiến trình trong UI.\n" +
                 "unlockAtLevel dùng level thực (1-based). Ví dụ: 4 = level 4.")]
        [ListDrawerSettings(ShowIndexLabels = true, DraggableItems = true)]
        [SerializeField] private List<ItemUnlockEntry> entries = new();

        // ─── Cache ───────────────────────────────────────────────────────────────
        private Dictionary<string, ItemUnlockEntry> _map;
        private List<ItemUnlockEntry> _progressList;

        private void OnEnable() => Build();

        public void Build()
        {
            // Build lookup map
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

            // Build sorted progress list (Buff + Multiplier only)
            _progressList = new List<ItemUnlockEntry>();
            foreach (var entry in entries)
            {
                if (entry?.ShowProgress == true)
                    _progressList.Add(entry);
            }
            _progressList.Sort((a, b) => a.unlockAtLevel.CompareTo(b.unlockAtLevel));
        }

        // ─── API: Lookup ──────────────────────────────────────────────────────────
        public int GetUnlockLevel(string itemId)
        {
            if (_map == null) Build();
            return _map.TryGetValue(itemId, out var entry) ? entry.unlockAtLevel : -1;
        }

        public bool IsUnlocked(string itemId, int currentLevel)
        {
            if (HackDebugController.IsForceUnlockAllActive) return true;

            var unlockLevel = GetUnlockLevel(itemId);
            return unlockLevel >= 0 && currentLevel >= unlockLevel;
        }

        public IReadOnlyList<ItemUnlockEntry> GetAll() => entries;

        public IEnumerable<ItemUnlockEntry> GetProgressItems()
        {
            foreach (var e in entries)
                if (e.ShowProgress) yield return e;
        }

        // ─── API: Progress UI ─────────────────────────────────────────────────────
        
        public ItemUnlockEntry GetCurrentProgressItem(int currentLevel)
        {
            if (_progressList == null) Build();

            foreach (var entry in _progressList)
            {
                if (entry.unlockAtLevel >= currentLevel)
                    return entry;
            }

            return null; 
        }
        
        public float GetProgress(ItemUnlockEntry target, int currentLevel)
        {
            if (_progressList == null) Build();
            if (target == null) return 0f;

            int prevLevel = 0;
            for (int i = 0; i < _progressList.Count; i++)
            {
                if (_progressList[i] == target)
                {
                    prevLevel = i > 0 ? _progressList[i - 1].unlockAtLevel : 0;
                    break;
                }
            }

            int range = target.unlockAtLevel - prevLevel;
            if (range <= 0) return 1f;

            float progress = (float)(currentLevel - prevLevel) / range;
            return Mathf.Clamp01(progress);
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
                    Debug.LogWarning($"[ItemUnlockDatabase] unlockAtLevel < 1: '{entry.item.entityId}'", this);
            }

            if (errors == 0)
                Debug.Log("[ItemUnlockDatabase] ✓ Validate passed.");
        }
#endif
    }
}