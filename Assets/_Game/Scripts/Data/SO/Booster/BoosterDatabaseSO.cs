using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Booster
{
    [CreateAssetMenu(fileName = "BoosterDatabase", menuName = "HeroTower/Booster/Booster Database")]
    public class BoosterDatabaseSO : ScriptableObject
    {
        [ListDrawerSettings(ShowIndexLabels = true)]
        [SerializeField] private List<BoosterDataSO> boosters = new();

        private Dictionary<string, BoosterDataSO> _map;

        private void OnEnable() => Build();

        public void Build()
        {
            _map = new Dictionary<string, BoosterDataSO>();
            foreach (var b in boosters)
            {
                if (b == null) continue;
                if (_map.ContainsKey(b.BoosterId))
                {
                    Debug.LogWarning($"[BoosterDatabase] Duplicate boosterId: {b.BoosterId}");
                    continue;
                }
                _map[b.BoosterId] = b;
            }
        }

        // ─── API ─────────────────────────────────────────────────────────────────
        public BoosterDataSO Get(string boosterId)
        {
            if (_map == null) Build();
            _map.TryGetValue(boosterId, out var data);
            return data;
        }

        public IReadOnlyList<BoosterDataSO> GetAll() => boosters;
        
        public BoosterDataSO GetUnlockAtLevel(int levelId)
        {
            int realLevel = levelId + 1;
            foreach (var b in boosters)
                if (b != null && b.unlockAtLevel == realLevel)
                    return b;
            return null;
        }

        public bool IsUnlocked(string boosterId, int levelId)
        {
            var data = Get(boosterId);
            if (data == null) return false;
            return levelId + 1 >= data.unlockAtLevel;
        }

#if UNITY_EDITOR
        [ButtonGroup]
        [Button("Validate")]
        private void Validate()
        {
            int errors = 0;
            var seen = new HashSet<string>();
            foreach (var b in boosters)
            {
                if (b == null) { errors++; continue; }
                if (!seen.Add(b.BoosterId))
                {
                    Debug.LogError($"[BoosterDatabase] Duplicate: {b.BoosterId}");
                    errors++;
                }
            }
            if (errors == 0)
                Debug.Log($"[BoosterDatabase] ✓ {boosters.Count} boosters.");
        }

        [ButtonGroup]
        [Button("Sort By UnlockAtLevel")]
        private void SortByUnlockAtLevel()
        {
            if(boosters.Count == 0) return;

            boosters.Sort((a, b) => a.unlockAtLevel.CompareTo(b.unlockAtLevel));
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssets();

            Debug.Log("Sort By UnlockAtLevel");
        }
#endif
    }
}
