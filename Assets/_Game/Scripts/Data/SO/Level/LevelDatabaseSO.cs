using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Level
{
    [CreateAssetMenu(fileName = "LevelDatabase", menuName = "HeroTower/Level/Level Database")]
    public class LevelDatabaseSO : ScriptableObject
    {
        [ListDrawerSettings(ShowIndexLabels = true, DraggableItems = false)]
        [SerializeField] private List<LevelConfigSO> levels = new();

        // ─── Lifecycle ───────────────────────────────────────────────────────────
        private void OnEnable() => SyncLevelIds();

        // ─── API ─────────────────────────────────────────────────────────────────
        public int TotalLevels => levels.Count;
        public IReadOnlyList<LevelConfigSO> GetAll() => levels;

        public LevelConfigSO GetConfig(int levelId)
        {
            if (levelId < 0 || levelId >= levels.Count)
            {
                Debug.LogError($"[LevelDatabase] LevelId {levelId} out of range. Total: {levels.Count}.");
                return null;
            }

            if (levels[levelId] == null)
                Debug.LogError($"[LevelDatabase] Level slot {levelId} is null.");

            return levels[levelId];
        }

        public LevelConfigSO GetNext(int currentLevelId)
        {
            var nextId = currentLevelId + 1;
            return nextId < levels.Count ? levels[nextId] : null;
        }

        public bool HasNext(int currentLevelId) => currentLevelId + 1 < levels.Count;

        // ─── Sync ────────────────────────────────────────────────────────────────
        private void SyncLevelIds()
        {
            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i] == null) continue;
                levels[i].levelId = i;
            }
        }

#if UNITY_EDITOR
        [ButtonGroup("Tools")]
        [Button("Sync Level IDs")]
        private void SyncLevelIdsEditor()
        {
            SyncLevelIds();

            foreach (var level in levels)
            {
                if (level == null) continue;
                UnityEditor.EditorUtility.SetDirty(level);
            }

            UnityEditor.AssetDatabase.SaveAssets();
            Debug.Log($"[LevelDatabase] Synced {levels.Count} level IDs.");
        }

        [ButtonGroup("Tools")]
        [Button("Validate")]
        private void Validate()
        {
            int errors = 0;

            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i] == null)
                {
                    Debug.LogWarning($"[LevelDatabase] Slot {i} is null.");
                    errors++;
                    continue;
                }

                if (levels[i].levelId != i)
                {
                    Debug.LogWarning($"[LevelDatabase] Slot {i} có levelId={levels[i].levelId}, chưa Sync!");
                    errors++;
                }
            }

            if (errors == 0)
                Debug.Log($"[LevelDatabase] ✓ Validate passed. Total: {levels.Count} levels.");
        }
#endif
    }
}