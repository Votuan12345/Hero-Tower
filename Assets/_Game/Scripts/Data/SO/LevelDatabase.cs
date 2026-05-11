using UnityEngine;

namespace HeroTower.Core
{
    /// <summary>
    /// Single source of truth cho tất cả level configs.
    /// Tạo 1 asset duy nhất, kéo tất cả LevelConfig vào danh sách.
    /// Right Click → Create → HeroTower → LevelDatabase
    /// </summary>
    [CreateAssetMenu(fileName = "LevelDatabase", menuName = "HeroTower/LevelDatabase")]
    public class LevelDatabase : ScriptableObject
    {
        [SerializeField] LevelConfig[] _levels;

        public int TotalLevels => _levels.Length;

        /// <summary>
        /// Lấy LevelConfig theo index (1-based, giống GDD).
        /// Nếu vượt quá max thì lặp lại level cuối (endless loop).
        /// </summary>
        public LevelConfig GetLevel(int levelIndex)
        {
            if (_levels == null || _levels.Length == 0)
            {
                Debug.LogError("[LevelDatabase] No levels configured!");
                return null;
            }

            // 1-based → 0-based, clamp + loop
            int idx = (levelIndex - 1) % _levels.Length;
            return _levels[idx];
        }

        public bool IsLastLevel(int levelIndex) => levelIndex >= _levels.Length;

#if UNITY_EDITOR
        [ContextMenu("Validate Level Indices")]
        void ValidateLevels()
        {
            for (int i = 0; i < _levels.Length; i++)
            {
                if (_levels[i] == null)
                {
                    Debug.LogError($"[LevelDatabase] Null entry at index {i}!");
                    continue;
                }
                if (_levels[i].LevelIndex != i + 1)
                {
                    Debug.LogWarning($"[LevelDatabase] Level at slot {i} has LevelIndex={_levels[i].LevelIndex}, expected {i + 1}");
                }
            }
            Debug.Log($"[LevelDatabase] Validation done. {_levels.Length} levels.");
        }
#endif
    }
}
