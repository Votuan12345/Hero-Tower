using System;
using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Level
{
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
                Debug.LogError($"[LevelConfig] Level {levelId}: NodeSpawnConfig có nodeId rỗng!");
                errors++;
            }

            if (cfg.entities == null || cfg.entities.Count == 0)
            {
                Debug.LogWarning($"[LevelConfig] Level {levelId}: Node '{cfg.nodeId}' không có entity nào.");
                errors++;
                continue;
            }

            if (cfg.entities.Count > 3)
            {
                Debug.LogError($"[LevelConfig] Level {levelId}: Node '{cfg.nodeId}' có quá 3 entity ({cfg.entities.Count})!");
                errors++;
            }

            // Mixed type warning
            var firstType = cfg.entities[0]?.data?.GetType();
            bool hasMixed = cfg.entities.Exists(e => e?.data != null && e.data.GetType() != firstType);
            if (hasMixed)
                Debug.LogWarning($"[LevelConfig] Level {levelId}: Node '{cfg.nodeId}' có nhiều loại entity khác nhau!");

            // Non-enemy multi warning
            bool hasMultiNonEnemy = cfg.entities.Count > 1 &&
                                    cfg.entities.Exists(e => e?.data is not EnemyDataSO);
            if (hasMultiNonEnemy)
                Debug.LogWarning($"[LevelConfig] Level {levelId}: Node '{cfg.nodeId}' có non-enemy với số lượng > 1!");

            // Level type checks
            if (levelType == LevelType.SaveTheGirl)
            {
                bool hasPrincess = spawnConfigs.Exists(c =>
                    c.entities.Exists(e => e?.data is PrincessDataSO));
                if (!hasPrincess)
                {
                    Debug.LogWarning($"[LevelConfig] Level {levelId}: SaveTheGirl nhưng không có PrincessDataSO!");
                    errors++;
                }
            }

            if (levelType == LevelType.Boss)
            {
                bool hasBoss = spawnConfigs.Exists(c =>
                    c.entities.Exists(e => e?.data is BossEntityDataSO));
                if (!hasBoss)
                {
                    Debug.LogWarning($"[LevelConfig] Level {levelId}: Boss level nhưng không có BossEntityDataSO!");
                    errors++;
                }
            }
        }

        if (errors == 0)
            Debug.Log($"[LevelConfig] Level {levelId}: ✓ Validate passed.");
    }
#endif
    }
}
