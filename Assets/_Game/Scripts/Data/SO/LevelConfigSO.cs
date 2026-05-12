using System;
using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Level
{
    // ─── NodeSpawnConfig ─────────────────────────────────────────────────────────

    [Serializable]
    public class NodeSpawnConfig
    {
        [HorizontalGroup("Row", Width = 120), LabelWidth(50)]
        public string nodeId;

        [HorizontalGroup("Row"), LabelWidth(70)]
        public SpawnMode spawnMode;

        // ─── Manual ──────────────────────────────────────────────────────────────
        [ShowIf("spawnMode", SpawnMode.Manual)]
        [BoxGroup("Manual Config")]
        [Required, AssetsOnly]
        [Tooltip("EnemyDataSO / BossEntityDataSO / ItemDataSO / PrincessDataSO")]
        public EntityDataSO entityDataSO;

        [ShowIf("@spawnMode == SpawnMode.Manual && entityDataSO is EnemyDataSO")]
        [BoxGroup("Manual Config")]
        [Tooltip("-1 = dùng power mặc định từ SO")]
        public int powerOverride = -1;

        // ─── Random ──────────────────────────────────────────────────────────────
        [ShowIf("spawnMode", SpawnMode.Random)]
        [BoxGroup("Random Config")]
        [Range(1, 3)]
        [Tooltip("Số lượng enemy spawn trên node này (1–3).")]
        public int enemyCount = 1;

        // ─── Helpers ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Effective power cho Manual mode: powerOverride nếu set, fallback về SO default.
        /// </summary>
        public int GetEffectivePower()
        {
            if (spawnMode != SpawnMode.Manual) return -1;
            if (powerOverride > 0) return powerOverride;
            return entityDataSO is EnemyDataSO enemy ? enemy.power : 0;
        }
    }

    // ─── LevelConfigSO ───────────────────────────────────────────────────────────

    [CreateAssetMenu(fileName = "Level_XX", menuName = "HeroTower/Level/Level Config")]
    public class LevelConfigSO : ScriptableObject
    {
        [BoxGroup("Level Info")]
        [LabelWidth(100)]
        public int levelId;

        [BoxGroup("Level Info")]
        [LabelWidth(100)]
        public LevelType levelType;

        // ─── Map ─────────────────────────────────────────────────────────────────

        [BoxGroup("Map")]
        [Required]
        public MapGraphSO mapGraphSO;

        [BoxGroup("Map")]
        [Tooltip("Override enemy pool của MapGraphSO.\nĐể trống = dùng pool từ MapGraphSO.")]
        public List<EnemyDataSO> enemyPoolOverride = new();

        // ─── Player ──────────────────────────────────────────────────────────────

        [BoxGroup("Player")]
        [Required]
        [Tooltip("NodeId của node player xuất phát.")]
        public string playerStartNodeId;

        [BoxGroup("Player")]
        [Min(1)]
        [Tooltip("Power khởi đầu của player trong level này.")]
        public int playerStartPower = 2;

        // ─── Spawn ───────────────────────────────────────────────────────────────

        [Title("Spawn Configs")]
        [ListDrawerSettings(ShowIndexLabels = true, DraggableItems = true)]
        public List<NodeSpawnConfig> spawnConfigs = new();

        // ─── API ─────────────────────────────────────────────────────────────────
        
        public IReadOnlyList<EnemyDataSO> GetEffectiveEnemyPool()
        {
            if (enemyPoolOverride is { Count: > 0 })
                return enemyPoolOverride;

            return mapGraphSO != null ? mapGraphSO.EnemyPool : new List<EnemyDataSO>();
        }

#if UNITY_EDITOR
        [Button("Validate Config"), ButtonGroup]
        private void Validate()
        {
            int errors = 0;

            foreach (var cfg in spawnConfigs)
            {
                if (string.IsNullOrEmpty(cfg.nodeId))
                {
                    UnityEngine.Debug.LogError($"[LevelConfig] Level {levelId}: NodeSpawnConfig có nodeId rỗng!");
                    errors++;
                }

                if (cfg.spawnMode == SpawnMode.Manual && cfg.entityDataSO == null)
                {
                    UnityEngine.Debug.LogError($"[LevelConfig] Level {levelId}: Node '{cfg.nodeId}' Manual mode nhưng entityDataSO = null!");
                    errors++;
                }
            }

            if (levelType == LevelType.SaveTheGirl)
            {
                bool hasPrincess = spawnConfigs.Exists(c =>
                    c.spawnMode == SpawnMode.Manual && c.entityDataSO is PrincessDataSO);
                if (!hasPrincess)
                {
                    UnityEngine.Debug.LogWarning($"[LevelConfig] Level {levelId}: SaveTheGirl level nhưng không có PrincessDataSO nào trong spawn configs!");
                    errors++;
                }
            }

            if (levelType == LevelType.Boss)
            {
                bool hasBoss = spawnConfigs.Exists(c =>
                    c.spawnMode == SpawnMode.Manual && c.entityDataSO is BossEntityDataSO);
                if (!hasBoss)
                {
                    UnityEngine.Debug.LogWarning($"[LevelConfig] Level {levelId}: Boss level nhưng không có BossEntityDataSO nào!");
                    errors++;
                }
            }

            if (errors == 0)
                UnityEngine.Debug.Log($"[LevelConfig] Level {levelId}: ✓ Validate passed.");
        }
#endif
    }
}
