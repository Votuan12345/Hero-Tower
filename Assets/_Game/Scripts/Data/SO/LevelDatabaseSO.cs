using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Level
{
    [CreateAssetMenu(fileName = "LevelDatabase", menuName = "HeroTower/Level/Level Database")]
    public class LevelDatabaseSO : ScriptableObject
    {
        [SerializeField] private List<LevelConfigSO> levels = new();

        public int TotalLevels => levels.Count;

        public LevelConfigSO GetConfig(int levelId)
        {
            if (levelId < 0 || levelId >= levels.Count)
            {
                Debug.LogError($"[LevelDatabaseSO] Level id {levelId} is out of range. Total levels: {levels.Count}.");
                return null;
            }

            var config = levels[levelId];
            if (config == null)
                Debug.LogError($"[LevelDatabaseSO] Level config at index {levelId} is null.");

            return config;
        }
    }
}
