using System;
using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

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

        [FormerlySerializedAs("levelTheme")]
        [BoxGroup("Level Info")]
        [LabelWidth(100)]
        public EnemyTheme enemyTheme;
        
        [BoxGroup("Level Info")]
        [LabelWidth(100)]
        public MapType mapType;
        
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
        [ValueDropdown("GetNodeIds")]
        [Tooltip("NodeId của node player xuất phát.")]
        public string playerStartNodeId;

        [BoxGroup("Player")]
        [Min(1)]
        [Tooltip("Power khởi đầu của player trong level này.")]
        public int playerStartPower = 2;

        [BoxGroup("Player")]
        public bool isPlayerFaceRight = true;

        [HideInInspector]
        public List<string> introCameraNodeIds = new();
        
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
    private ItemUnlockDatabaseSO _cachedUnlockDb;
    private bool _unlockDbLoaded;
        
    [Button("Validate Config"), ButtonGroup]
    private void Validate()
    {
        int errors = 0;
        bool changed = false;
        
        foreach (var cfg in spawnConfigs)
        {
            if (string.IsNullOrEmpty(cfg.nodeId))
            {
                Debug.LogError($"[LevelConfig] Level {levelId+1}: NodeSpawnConfig có nodeId rỗng!");
                errors++;
            }

            if (cfg.entities == null || cfg.entities.Count == 0)
            {
                Debug.LogWarning($"[LevelConfig] Level {levelId+1}: Node '{cfg.nodeId}' không có entity nào.");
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
                Debug.LogWarning($"[LevelConfig] Level {levelId+1}: Node '{cfg.nodeId}' có nhiều loại entity khác nhau!");

            // Non-enemy multi warning
            bool hasMultiNonEnemy = cfg.entities.Count > 1 &&
                                    cfg.entities.Exists(e => e?.data is not EnemyDataSO);
            if (hasMultiNonEnemy)
                Debug.LogWarning($"[LevelConfig] Level {levelId+1}: Node '{cfg.nodeId}' có non-enemy với số lượng > 1!");
        }

        if (levelType == LevelType.Normal)
        {
            bool hasEndRoom = spawnConfigs.Exists(c => 
                c.entities.Exists((e => e?.data is EndRoomDataSO)));

            if (!hasEndRoom)
            {
                Debug.LogWarning($"[LevelConfig] Level {levelId+1}: Normal level nhưng không có EndRoomDataSO!");
                errors++;
            }
        }

        if (levelType == LevelType.SaveTheGirl)
        {
            bool hasPrincess = spawnConfigs.Exists(c =>
                c.entities.Exists(e => e?.data is PrincessDataSO));
            if (!hasPrincess)
            {
                Debug.LogWarning($"[LevelConfig] Level {levelId+1}: SaveTheGirl nhưng không có PrincessDataSO!");
                errors++;
            }
        }

        if (levelType == LevelType.Boss)
        {
            bool hasBoss = spawnConfigs.Exists(c =>
                c.entities.Exists(e => e?.data is BossEntityDataSO));
            if (!hasBoss)
            {
                Debug.LogWarning($"[LevelConfig] Level {levelId+1}: Boss level nhưng không có BossEntityDataSO!");
                errors++;
            }
        }
        
        var unlockDb = LoadItemUnlockDatabase();
        if (unlockDb != null)
        {
            foreach (var cfg in spawnConfigs)
            {
                foreach (var entry in cfg.entities)
                {
                    if (entry?.data is not ItemDataSO itemData) continue;

                    var unlockLevel = unlockDb.GetUnlockLevel(itemData.entityId);
                    if (unlockLevel < 0)
                    {
                        Debug.LogWarning($"[LevelConfig] Level {levelId+1}: Item '{itemData.entityId}' " +
                                         $"không có trong ItemUnlockDatabase!");
                        errors++;
                    }
                    else if (unlockLevel > levelId)
                    {
                        Debug.LogWarning($"[LevelConfig] Level {levelId+1}: Item '{itemData.entityId}' " +
                                         $"unlock tại level {unlockLevel} nhưng level này chỉ là {levelId}!");
                        errors++;
                    }

                    if (itemData.itemType == ItemType.DeBuff || itemData.itemType == ItemType.Buff || itemData.itemType == ItemType.Multiplier)
                    {
                        if (entry.useItemTypeOverride && entry.powerOverride < 0)
                        {
                            errors++;
                            Debug.LogWarning($"[LevelConfig] Level {levelId+1}/Node {cfg.nodeId}: Power Override < 0 => Auto Set > 0");
                            entry.powerOverride = Mathf.Abs(entry.powerOverride);
                            changed = true;
                        }
                    }
                }
            }
        }

        foreach (var cfg in spawnConfigs)
        {
            if (cfg.offsets.Count > 1)
            {
                HashSet<Vector2> checkedOffsets = new HashSet<Vector2>();

                foreach (var offset in cfg.offsets)
                {
                    if (!checkedOffsets.Add(offset))
                    {
                        Debug.LogError($"[LevelConfig] Level {levelId+1}: Có offset bị trùng {offset}, {cfg.nodeId}");
                        errors++;
                        break;
                    }
                }
            }
        }

        if (errors == 0)
            Debug.Log($"[LevelConfig] Level {levelId+1}: ✓ Validate passed.");
        
        if (changed)
        {
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssets();
        }
    }
    
    [OnInspectorGUI]
    private void OnEditorGUI()
    {
        // ── Sync context cho ValueDropdown trong NodeSpawnConfig ──────────────
        NodeSpawnConfig.EditorMapGraph = mapGraphSO;

        if (spawnConfigs == null || spawnConfigs.Count == 0) return;

        var errors   = new System.Collections.Generic.List<string>();
        var warnings = new System.Collections.Generic.List<string>();

        // ── Check duplicate nodeId ────────────────────────────────────────────
        var seen = new System.Collections.Generic.HashSet<string>();
        foreach (var cfg in spawnConfigs)
        {
            if (string.IsNullOrEmpty(cfg.nodeId)) continue;
            if (!seen.Add(cfg.nodeId))
                warnings.Add($"Duplicate nodeId: '{cfg.nodeId}'");
        }
        
        // Check Level Type
        if (levelType == LevelType.Boss)
        {
            bool hasBoss = spawnConfigs.Exists(c =>
                c.entities.Exists(e => e?.data is BossEntityDataSO));
            if (!hasBoss)
                warnings.Add("Level type là Boss nhưng không có BossEntityDataSO nào!");
        }
        else if (levelType == LevelType.SaveTheGirl)
        {
            bool hasPrincess = spawnConfigs.Exists(c =>
                c.entities.Exists(e => e?.data is PrincessDataSO));
            if (!hasPrincess)
                warnings.Add("Level type là SaveTheGirl nhưng không có PrincessDataSO nào!");
        }
        
        // ── Check item unlock level ───────────────────────────────────────────
        var unlockDb = GetCachedUnlockDb();
        if (unlockDb != null)
        {
            foreach (var cfg in spawnConfigs)
            {
                if (cfg.entities == null) continue;
                foreach (var entry in cfg.entities)
                {
                    if (entry?.data is not ItemDataSO itemData) continue;

                    var unlockLevel = unlockDb.GetUnlockLevel(itemData.entityId);
                    if (unlockLevel < 0)
                        errors.Add($"Node '{cfg.nodeId}': '{itemData.entityId}' không có trong ItemUnlockDatabase!");
                    else if (unlockLevel > levelId)
                        errors.Add($"Node '{cfg.nodeId}': '{itemData.displayName}' " +
                                   $"cần level {unlockLevel}, level này chỉ là {levelId}!");
                }
            }
        }

        // ── Draw boxes (vẽ TRƯỚC khi Odin render phần còn lại của SO) ─────────
        if (errors.Count > 0)
        {
            var msg = $"⛔  {errors.Count} lỗi cần sửa:\n• " + string.Join("\n• ", errors);
            UnityEditor.EditorGUILayout.HelpBox(msg, UnityEditor.MessageType.Error);
        }

        if (warnings.Count > 0)
        {
            var msg = $"⚠️  {warnings.Count} cảnh báo:\n• " + string.Join("\n• ", warnings);
            UnityEditor.EditorGUILayout.HelpBox(msg, UnityEditor.MessageType.Warning);
        }
    }

    private ItemUnlockDatabaseSO GetCachedUnlockDb()
    {
        if (_unlockDbLoaded) return _cachedUnlockDb;
        _cachedUnlockDb  = LoadItemUnlockDatabase(); 
        _unlockDbLoaded  = true;
        return _cachedUnlockDb;
    }
    
    private static ItemUnlockDatabaseSO LoadItemUnlockDatabase()
    {
        var guids = UnityEditor.AssetDatabase.FindAssets("t:ItemUnlockDatabaseSO");
        if (guids.Length == 0)
        {
            Debug.LogWarning("[LevelConfig] Không tìm thấy ItemUnlockDatabaseSO trong project!");
            return null;
        }
        var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
        return UnityEditor.AssetDatabase.LoadAssetAtPath<ItemUnlockDatabaseSO>(path);
    }
    
    private IEnumerable<string> GetNodeIds()
    {
        if (mapGraphSO == null)
        {
            if (!string.IsNullOrEmpty(playerStartNodeId)) yield return playerStartNodeId;
            yield break;
        }
        foreach (var n in mapGraphSO.Nodes)
            yield return n.id;
    }
#endif
    }
}
