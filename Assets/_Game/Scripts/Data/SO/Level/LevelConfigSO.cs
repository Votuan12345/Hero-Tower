using System;
using System.Collections.Generic;
using System.Linq;
using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Relic;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace HeroTower.Level
{
    [CreateAssetMenu(fileName = "Level_XX", menuName = "HeroTower/Level/Level Config")]
    public class LevelConfigSO : ScriptableObject
    {
        [BoxGroup("Level Info")] [LabelWidth(100)]
        public int levelId;

        [BoxGroup("Level Info")] [LabelWidth(100)]
        public LevelType levelType;

        [FormerlySerializedAs("levelTheme")] [BoxGroup("Level Info")] [LabelWidth(100)]
        public EnemyTheme enemyTheme;

        [BoxGroup("Level Info")] [LabelWidth(100)]
        public MapType mapType;

        [BoxGroup("Level Info")] [LabelWidth(100)]
        [Tooltip("Thời gian giới hạn cho level (giây). <= 0: không giới hạn, ẩn UI đếm ngược.")]
        public float timerSeconds = 60f;
        
        // ─── Map ─────────────────────────────────────────────────────────────────

        [BoxGroup("Map")] [Required] public MapGraphSO mapGraphSO;

        [BoxGroup("Map")] [Tooltip("Override enemy pool của MapGraphSO.\nĐể trống = dùng pool từ MapGraphSO.")]
        public List<EnemyDataSO> enemyPoolOverride = new();

        // ─── Relic ───────────────────────────────────────────────────────────────

        [BoxGroup("Relic")] [Tooltip("Optional. Thay thế pool relic mặc định của RelicDatabaseSO cho level này.\nĐể trống = dùng pool mặc định.")]
        public RelicPoolSO relicPoolOverride;

        // ─── Player ──────────────────────────────────────────────────────────────

        [BoxGroup("Player")] [Required] [ValueDropdown("GetNodeIds")] [Tooltip("NodeId của node player xuất phát.")]
        public string playerStartNodeId;

        [BoxGroup("Player")] [Min(1)] [Tooltip("Power khởi đầu của player trong level này.")]
        public int playerStartPower = 2;

        [BoxGroup("Player")] public bool isPlayerFaceRight = true;

        [HideInInspector] public List<string> introCameraNodeIds = new();

        // ─── Multi-Phase ─────────────────────────────────────────────────────────

        [BoxGroup("Multi-Phase")]
        [Tooltip("Chỉ đặt trên config phase 1. Rỗng = level thường.\n" +
                 "Phase 2/3: bỏ qua playerStartPower (Power mang từ phase trước) và nextPhases.")]
#if UNITY_EDITOR
        [InfoBox("$PhaseErrorMessage", InfoMessageType.Error, nameof(HasPhaseError))]
        [InfoBox("$PhaseWarningMessage", InfoMessageType.Warning, nameof(HasPhaseWarning))]
#endif
        public List<LevelConfigSO> nextPhases = new();

#if UNITY_EDITOR
        private bool HasPhaseError => !string.IsNullOrEmpty(PhaseErrorMessage);
        private bool HasPhaseWarning => !string.IsNullOrEmpty(PhaseWarningMessage);
        private string PhaseErrorMessage => JoinPhaseIssues(PhaseIssueSeverity.Error);
        private string PhaseWarningMessage => JoinPhaseIssues(PhaseIssueSeverity.Warning);

        private string JoinPhaseIssues(PhaseIssueSeverity severity)
        {
            var messages = new List<string>();
            foreach (var issue in LevelPhaseValidator.Validate(this))
            {
                if (issue.Severity == severity)
                    messages.Add(issue.Message);
            }

            return string.Join("\n", messages);
        }
#endif

        // ─── Spawn ───────────────────────────────────────────────────────────────

        [Title("Spawn Configs")] [ListDrawerSettings(ShowIndexLabels = true, DraggableItems = true)]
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

            var seenNodeIds = new HashSet<string>();
            foreach (var cfg in spawnConfigs)
            {
                if (!string.IsNullOrEmpty(cfg.nodeId) && !seenNodeIds.Add(cfg.nodeId))
                {
                    Debug.LogWarning($"[LevelConfig] Level {levelId + 1}: Duplicate nodeId '{cfg.nodeId}'!");
                    errors++;
                }
            }

            foreach (var cfg in spawnConfigs)
            {
                if (string.IsNullOrEmpty(cfg.nodeId))
                {
                    Debug.LogError($"[LevelConfig] Level {levelId + 1}: NodeSpawnConfig có nodeId rỗng!");
                    errors++;
                }

                if (cfg.entities == null || cfg.entities.Count == 0)
                {
                    Debug.LogWarning($"[LevelConfig] Level {levelId + 1}: Node '{cfg.nodeId}' không có entity nào.");
                    errors++;
                    continue;
                }
            }

            if (levelType == LevelType.Normal)
            {
                bool hasEndRoom = spawnConfigs.Exists(c =>
                    c.entities.Exists((e => e?.data is EndRoomDataSO)));

                if (!hasEndRoom)
                {
                    Debug.LogWarning($"[LevelConfig] Level {levelId + 1}: Normal level nhưng không có EndRoomDataSO!");
                    errors++;
                }
            }

            if (levelType == LevelType.SaveTheGirl)
            {
                bool hasPrincess = spawnConfigs.Exists(c =>
                    c.entities.Exists(e => e?.data is PrincessDataSO));
                if (!hasPrincess)
                {
                    Debug.LogWarning($"[LevelConfig] Level {levelId + 1}: SaveTheGirl nhưng không có PrincessDataSO!");
                    errors++;
                }
            }

            if (levelType == LevelType.Boss)
            {
                bool hasBoss = spawnConfigs.Exists(c =>
                    c.entities.Exists(e => e?.data is BossEntityDataSO));
                if (!hasBoss)
                {
                    Debug.LogWarning($"[LevelConfig] Level {levelId + 1}: Boss level nhưng không có BossEntityDataSO!");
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
                        if (unlockLevel < 0 && (itemData.itemType == ItemType.Buff ||
                                                itemData.itemType == ItemType.Multiplier))
                        {
                            Debug.LogWarning($"[LevelConfig] Level {levelId + 1}: Item '{itemData.entityId}' " +
                                             $"không có trong ItemUnlockDatabase!");
                            errors++;
                        }
                        else if (unlockLevel > (levelId + 1) && !entry.requireRewardedAd)
                        {
                            Debug.LogWarning($"[LevelConfig] Level {levelId + 1}: Item '{itemData.entityId}' " +
                                             $"unlock tại level {unlockLevel} nhưng level này chỉ là {levelId + 1}!");
                            errors++;
                        }

                        if (itemData.itemType == ItemType.DeBuff || itemData.itemType == ItemType.Buff ||
                            itemData.itemType == ItemType.Multiplier)
                        {
                            if (entry.useItemTypeOverride && entry.powerOverride < 0)
                            {
                                errors++;
                                Debug.LogWarning(
                                    $"[LevelConfig] Level {levelId + 1}/Node {cfg.nodeId}: Power Override < 0 => Auto Set > 0");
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
                            Debug.LogError(
                                $"[LevelConfig] Level {levelId + 1}: Có offset bị trùng {offset}, {cfg.nodeId}");
                            errors++;
                            break;
                        }
                    }
                }
            }

            var gatePairCounts = new Dictionary<int, int>();
            var gatePairTypes = new Dictionary<int, HashSet<TeleportGateDataSO>>();

            foreach (var cfg in spawnConfigs)
            {
                if (cfg.entities == null) continue;
                foreach (var entry in cfg.entities)
                {
                    if (entry?.data is not TeleportGateDataSO gate) continue;

                    var effectivePairId = entry.GetEffectiveTeleportPairId();
                    if (effectivePairId < 0)
                    {
                        Debug.LogWarning(
                            $"[LevelConfig] Level {levelId + 1}: Node '{cfg.nodeId}' có Teleport Gate '{gate.name}' không có Pair Id hợp lệ (SO default và Override đều < 0)!");
                        errors++;
                        continue;
                    }

                    gatePairCounts.TryGetValue(effectivePairId, out var count);
                    gatePairCounts[effectivePairId] = count + 1;

                    if (!gatePairTypes.TryGetValue(effectivePairId, out var types))
                    {
                        types = new HashSet<TeleportGateDataSO>();
                        gatePairTypes[effectivePairId] = types;
                    }

                    types.Add(gate);
                }
            }

            foreach (var kvp in gatePairCounts)
            {
                if (kvp.Value < 2)
                {
                    Debug.LogWarning(
                        $"[LevelConfig] Level {levelId + 1}: Teleport Pair Id {kvp.Key} chỉ có {kvp.Value} cổng, không đủ 1 cặp!");
                    errors++;
                }
                else if (kvp.Value > 2)
                {
                    Debug.LogWarning(
                        $"[LevelConfig] Level {levelId + 1}: Teleport Pair Id {kvp.Key} có {kvp.Value} cổng, nhiều hơn 1 cặp!");
                    errors++;
                }
            }

            foreach (var kvp in gatePairTypes)
            {
                if (kvp.Value.Count > 1)
                {
                    var typeNames = string.Join(", ", kvp.Value.Select(t => t.name));
                    Debug.LogWarning(
                        $"[LevelConfig] Level {levelId + 1}: Teleport Pair Id {kvp.Key} dùng {kvp.Value.Count} loại Gate khác nhau ({typeNames}) — kiểm tra lại nếu không chủ đích.");
                }
            }

            var leverTriggerCounts = new Dictionary<int, int>();

            foreach (var cfg in spawnConfigs)
            {
                if (cfg.entities == null) continue;
                foreach (var entry in cfg.entities)
                {
                    if (entry?.data is not LeverDataSO lever) continue;

                    var effectiveTriggerId = entry.GetEffectiveLeverTriggerId();
                    if (effectiveTriggerId < 0)
                    {
                        Debug.LogError($"[LevelConfig] Level {levelId + 1}: Node '{cfg.nodeId}' có Lever '{lever.name}' chưa set Trigger Id!");
                        errors++;
                        continue;
                    }

                    leverTriggerCounts.TryGetValue(effectiveTriggerId, out var count);
                    leverTriggerCounts[effectiveTriggerId] = count + 1;
                }
            }

            foreach (var kvp in leverTriggerCounts)
            {
                if (kvp.Value > 1)
                {
                    Debug.LogError($"[LevelConfig] Level {levelId + 1}: Trigger Id {kvp.Key} bị dùng trùng bởi {kvp.Value} Lever!");
                    errors++;
                }
            }

            // Door
            foreach (var cfg in spawnConfigs)
            {
                if (cfg.entities == null) continue;
                foreach (var entry in cfg.entities)
                {
                    if (entry?.data is not DoorDataSO door) continue;

                    var requiredIds = entry.GetEffectiveRequiredTriggerIds();
                    if (requiredIds == null || requiredIds.Count == 0)
                    {
                        Debug.LogError($"[LevelConfig] Level {levelId + 1}: Node '{cfg.nodeId}' có Door '{door.name}' không có Required Trigger Id nào — sẽ không bao giờ mở được!");
                        errors++;
                        continue;
                    }

                    foreach (var requiredId in requiredIds)
                    {
                        if (!leverTriggerCounts.ContainsKey(requiredId))
                        {
                            Debug.LogError($"[LevelConfig] Level {levelId + 1}: Door '{door.name}' tại node '{cfg.nodeId}' yêu cầu Trigger Id {requiredId} nhưng không Lever nào trong level dùng id này!");
                            errors++;
                        }
                    }
                }
            }

            if (errors == 0)
                Debug.Log($"[LevelConfig] Level {levelId + 1}: ✓ Validate passed.");

            if (changed)
            {
                UnityEditor.EditorUtility.SetDirty(this);
                UnityEditor.AssetDatabase.SaveAssets();
            }
        }

        [BoxGroup("Trap Override")]
        [ShowInInspector, LabelText("Target Trap")]
        [Tooltip("ItemDataSO đích (phải có itemType = DeBuff) — mọi trap trong level sẽ đổi data sang item này.")]
        private ItemDataSO _trapOverrideTarget;

        [BoxGroup("Trap Override")]
        [Button("Override All Traps To Target")]
        private void OverrideAllTraps()
        {
            if (_trapOverrideTarget == null)
            {
                Debug.LogWarning("[LevelConfig] Chưa chọn Target Trap.");
                return;
            }

            if (_trapOverrideTarget.itemType != ItemType.DeBuff)
            {
                Debug.LogWarning($"[LevelConfig] Target Trap '{_trapOverrideTarget.name}' không phải itemType DeBuff — hủy.");
                return;
            }

            var matches = CollectTrapEntries();
            if (matches.Count == 0)
            {
                Debug.Log("[LevelConfig] Không có trap nào trong level để override.");
                return;
            }

            if (!UnityEditor.EditorUtility.DisplayDialog(
                "Override All Traps",
                $"Đổi {matches.Count} trap trong level sang '{_trapOverrideTarget.name}'?",
                "Override", "Cancel"))
                return;

            foreach (var entry in matches)
                entry.data = _trapOverrideTarget;

            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssets();
            Debug.Log($"[LevelConfig] Đã override {matches.Count} trap sang '{_trapOverrideTarget.name}'.");
        }

        private List<EntityEntry> CollectTrapEntries()
        {
            var result = new List<EntityEntry>();
            if (spawnConfigs == null) return result;

            foreach (var cfg in spawnConfigs)
            {
                if (cfg?.entities == null) continue;

                foreach (var entry in cfg.entities)
                {
                    if (entry?.data is not ItemDataSO item) continue;

                    var effectiveType = entry.useItemTypeOverride ? entry.itemTypeOverride : item.itemType;
                    if (effectiveType == ItemType.DeBuff)
                        result.Add(entry);
                }
            }

            return result;
        }

        [OnInspectorGUI]
        private void OnEditorGUI()
        {
            // ── Sync context cho ValueDropdown trong NodeSpawnConfig ──────────────
            NodeSpawnConfig.EditorMapGraph = mapGraphSO;

            if (spawnConfigs == null || spawnConfigs.Count == 0) return;

            var errors = new System.Collections.Generic.List<string>();
            var warnings = new System.Collections.Generic.List<string>();

            // ── Check nodeId rỗng / trùng / node không có entity ───────────────────
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var cfg in spawnConfigs)
            {
                if (string.IsNullOrEmpty(cfg.nodeId))
                    errors.Add("NodeSpawnConfig có nodeId rỗng!");
                else if (!seen.Add(cfg.nodeId))
                    warnings.Add($"Duplicate nodeId: '{cfg.nodeId}'");

                if (cfg.entities == null || cfg.entities.Count == 0)
                    warnings.Add($"Node '{cfg.nodeId}' không có entity nào.");
            }

            // Check Level Type
            if (levelType == LevelType.Normal)
            {
                bool hasEndRoom = spawnConfigs.Exists(c =>
                    c.entities.Exists(e => e?.data is EndRoomDataSO));
                if (!hasEndRoom)
                    warnings.Add("Level type là Normal nhưng không có EndRoomDataSO nào!");
            }
            else if (levelType == LevelType.Boss)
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
                        if (unlockLevel < 0 && (itemData.itemType == ItemType.Buff ||
                                                itemData.itemType == ItemType.Multiplier))
                            warnings.Add(
                                $"Node '{cfg.nodeId}': '{itemData.entityId}' không có trong ItemUnlockDatabase!");
                        else if (unlockLevel > levelId + 1 && !entry.requireRewardedAd)
                            warnings.Add($"Node '{cfg.nodeId}': '{itemData.displayName}' " +
                                       $"cần level {unlockLevel}, level này chỉ là {levelId + 1}!");
                    }
                }
            }

            // ── Check offset trùng nhau ─────────────────────────────────────────
            foreach (var cfg in spawnConfigs)
            {
                if (cfg.offsets.Count <= 1) continue;

                var checkedOffsets = new HashSet<Vector2>();
                foreach (var offset in cfg.offsets)
                {
                    if (!checkedOffsets.Add(offset))
                    {
                        errors.Add($"Node '{cfg.nodeId}': có offset bị trùng {offset}!");
                        break;
                    }
                }
            }

            var gatePairCounts = new Dictionary<int, int>();
            var gatePairTypes = new Dictionary<int, HashSet<TeleportGateDataSO>>();

            foreach (var cfg in spawnConfigs)
            {
                if (cfg.entities == null) continue;
                foreach (var entry in cfg.entities)
                {
                    if (entry?.data is not TeleportGateDataSO gate) continue;

                    var effectivePairId = entry.GetEffectiveTeleportPairId();
                    if (effectivePairId < 0)
                    {
                        warnings.Add($"Node '{cfg.nodeId}': Teleport Gate '{gate.name}' không có Pair Id hợp lệ!");
                        continue;
                    }

                    gatePairCounts.TryGetValue(effectivePairId, out var count);
                    gatePairCounts[effectivePairId] = count + 1;

                    if (!gatePairTypes.TryGetValue(effectivePairId, out var types))
                    {
                        types = new HashSet<TeleportGateDataSO>();
                        gatePairTypes[effectivePairId] = types;
                    }

                    types.Add(gate);
                }
            }

            foreach (var kvp in gatePairCounts)
            {
                if (kvp.Value < 2)
                    warnings.Add($"Teleport Pair Id {kvp.Key} chỉ có {kvp.Value} cổng, không đủ 1 cặp!");
                else if (kvp.Value > 2)
                    warnings.Add($"Teleport Pair Id {kvp.Key} có {kvp.Value} cổng, nhiều hơn 1 cặp!");
            }

            foreach (var kvp in gatePairTypes)
            {
                if (kvp.Value.Count > 1)
                    warnings.Add(
                        $"Teleport Pair Id {kvp.Key} dùng {kvp.Value.Count} loại Gate khác nhau — kiểm tra lại nếu không chủ đích.");
            }

            var leverTriggerCounts = new Dictionary<int, int>();

            foreach (var cfg in spawnConfigs)
            {
                if (cfg.entities == null) continue;
                foreach (var entry in cfg.entities)
                {
                    if (entry?.data is not LeverDataSO lever) continue;

                    var effectiveTriggerId = entry.GetEffectiveLeverTriggerId();
                    if (effectiveTriggerId < 0)
                    {
                        errors.Add($"Node '{cfg.nodeId}': Lever '{lever.name}' chưa set Trigger Id!");
                        continue;
                    }

                    leverTriggerCounts.TryGetValue(effectiveTriggerId, out var count);
                    leverTriggerCounts[effectiveTriggerId] = count + 1;
                }
            }

            foreach (var kvp in leverTriggerCounts)
            {
                if (kvp.Value > 1)
                    errors.Add($"Trigger Id {kvp.Key} bị dùng trùng bởi {kvp.Value} Lever!");
            }

            // Door
            foreach (var cfg in spawnConfigs)
            {
                if (cfg.entities == null) continue;
                foreach (var entry in cfg.entities)
                {
                    if (entry?.data is not DoorDataSO door) continue;

                    var requiredIds = entry.GetEffectiveRequiredTriggerIds();
                    if (requiredIds == null || requiredIds.Count == 0)
                    {
                        errors.Add($"Node '{cfg.nodeId}': Door '{door.name}' không có Required Trigger Id nào — sẽ không bao giờ mở được!");
                        continue;
                    }

                    foreach (var requiredId in requiredIds)
                    {
                        if (!leverTriggerCounts.ContainsKey(requiredId))
                            errors.Add($"Door '{door.name}' tại node '{cfg.nodeId}' yêu cầu Trigger Id {requiredId} nhưng không Lever nào dùng id này!");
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
            _cachedUnlockDb = LoadItemUnlockDatabase();
            _unlockDbLoaded = true;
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