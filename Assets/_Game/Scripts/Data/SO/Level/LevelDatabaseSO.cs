using System.Collections.Generic;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Level
{
    public readonly struct LevelThemeProgressInfo
    {
        public readonly LevelConfigSO CurrentConfig;
        public readonly EnemyTheme CurrentTheme;
        public readonly EnemyTheme NextTheme;
        public readonly bool HasNextTheme;
        public readonly int SegmentStartLevelId;
        public readonly int SegmentLength;
        public readonly int IndexInSegment;

        public LevelThemeProgressInfo(
            LevelConfigSO currentConfig,
            EnemyTheme currentTheme,
            EnemyTheme nextTheme,
            bool hasNextTheme,
            int segmentStartLevelId,
            int segmentLength,
            int indexInSegment)
        {
            CurrentConfig = currentConfig;
            CurrentTheme = currentTheme;
            NextTheme = nextTheme;
            HasNextTheme = hasNextTheme;
            SegmentStartLevelId = segmentStartLevelId;
            SegmentLength = segmentLength;
            IndexInSegment = indexInSegment;
        }

        public bool IsFirstLevelOfTheme => IndexInSegment == 0;
    }

    [CreateAssetMenu(fileName = "LevelDatabase", menuName = "HeroTower/Level/Level Database")]
    public class LevelDatabaseSO : ScriptableObject
    {
        [ListDrawerSettings(ShowIndexLabels = true, DraggableItems = false)]
        [SerializeField] private List<LevelConfigSO> levels = new();
        [SerializeField, Min(1)]
        [Tooltip("1-based level where looping starts after the player passes the last authored level.")]
        private int loopStartLevel = 20;

        // ─── Lifecycle ───────────────────────────────────────────────────────────
        private void OnEnable() => SyncLevelIds();

        // ─── API ─────────────────────────────────────────────────────────────────
        public int TotalLevels => levels.Count;
        public int LoopStartLevel => Mathf.Max(1, loopStartLevel);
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

        public int ResolveConfigLevelId(int progressLevelId)
        {
            progressLevelId = Mathf.Max(0, progressLevelId);

            if (levels.Count <= 0)
            {
                Debug.LogError("[LevelDatabase] Cannot resolve level config: database is empty.");
                return -1;
            }

            if (progressLevelId < levels.Count)
                return progressLevelId;

            int loopStartId = Mathf.Clamp(loopStartLevel - 1, 0, levels.Count - 1);
            int loopLength = levels.Count - loopStartId;
            if (loopLength <= 0)
                return levels.Count - 1;

            return loopStartId + (progressLevelId - loopStartId) % loopLength;
        }

        public LevelConfigSO GetConfigForProgressLevel(int progressLevelId)
        {
            int configLevelId = ResolveConfigLevelId(progressLevelId);
            return configLevelId >= 0 ? GetConfig(configLevelId) : null;
        }

        public bool TryGetThemeProgress(
            int progressLevelId,
            out LevelThemeProgressInfo info)
        {
            info = default;
            progressLevelId = Mathf.Max(0, progressLevelId);

            if (!TryGetThemeAtProgressLevel(progressLevelId, out var currentTheme, out var currentConfig))
                return false;

            int searchLimit = GetThemeSearchLimit();
            int segmentStart = progressLevelId;
            int maxBackwardSteps = Mathf.Min(progressLevelId, searchLimit);

            for (int step = 1; step <= maxBackwardSteps; step++)
            {
                int checkLevelId = progressLevelId - step;
                if (!TryGetThemeAtProgressLevel(checkLevelId, out var theme, out _)
                    || theme != currentTheme)
                    break;

                segmentStart = checkLevelId;
            }

            int segmentEnd = progressLevelId;
            bool hasNextTheme = false;
            EnemyTheme nextTheme = currentTheme;

            for (int step = 1; step <= searchLimit; step++)
            {
                int checkLevelId = progressLevelId + step;
                if (!TryGetThemeAtProgressLevel(checkLevelId, out var theme, out _))
                    break;

                if (theme == currentTheme)
                {
                    segmentEnd = checkLevelId;
                    continue;
                }

                nextTheme = theme;
                hasNextTheme = true;
                break;
            }

            int segmentLength = Mathf.Max(1, segmentEnd - segmentStart + 1);
            int indexInSegment = Mathf.Clamp(progressLevelId - segmentStart, 0, segmentLength - 1);

            info = new LevelThemeProgressInfo(
                currentConfig,
                currentTheme,
                nextTheme,
                hasNextTheme,
                segmentStart,
                segmentLength,
                indexInSegment);
            return true;
        }

        public LevelConfigSO GetNext(int currentLevelId)
        {
            var nextId = currentLevelId + 1;
            return nextId < levels.Count ? levels[nextId] : null;
        }

        public bool HasNext(int currentLevelId) => currentLevelId + 1 < levels.Count;

        private bool TryGetThemeAtProgressLevel(
            int progressLevelId,
            out EnemyTheme enemyTheme,
            out LevelConfigSO config)
        {
            enemyTheme = default;
            config = GetConfigForProgressLevel(progressLevelId);
            if (config == null)
                return false;

            enemyTheme = config.enemyTheme;
            return true;
        }

        private int GetThemeSearchLimit()
        {
            if (levels.Count <= 0)
                return 0;

            int loopStartId = Mathf.Clamp(loopStartLevel - 1, 0, levels.Count - 1);
            int loopLength = Mathf.Max(1, levels.Count - loopStartId);
            return Mathf.Max(levels.Count + loopLength, loopLength * 2);
        }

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

        [ButtonGroup("Tools")]
        [Button]
        private void Clear()
        {
            levels.Clear();
            Debug.Log("[LevelDatabase] Cleared all levels.");
        }
#endif
    }
}
