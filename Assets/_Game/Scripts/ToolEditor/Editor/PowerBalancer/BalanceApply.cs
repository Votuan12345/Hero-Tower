using System;
using System.Collections.Generic;
using System.Linq;
using HeroTower.Entities;
using HeroTower.Level;
using HeroTower.Map;
using HeroTower.Relic;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor.PowerBalancer
{
    // Ghi bản nháp vào override của LevelConfigSO (spec §10). Không đụng asset dùng chung.
    public static class BalanceApply
    {
        public const string SourceChangedMessage = "Dữ liệu nguồn đã đổi. Bấm Validate / Reload trước khi Apply.";

        // Hash nội dung mọi asset ảnh hưởng tới phân tích: root, các phase, graph, map prefab, pool relic, data entity.
        public static string Fingerprint(LevelConfigSO root, RelicDatabaseSO database)
        {
            if (root == null) return "";

            var assets = new HashSet<UnityEngine.Object> { root };
            if (database != null)
            {
                assets.Add(database);
                foreach (var relic in database.Relics.Where(r => r != null))
                    assets.Add(relic);
            }

            foreach (var config in new PhaseRunState(root).Phases)
            {
                if (config == null) continue;
                assets.Add(config);

                if (config.relicPoolOverride != null)
                {
                    assets.Add(config.relicPoolOverride);
                    foreach (var relic in config.relicPoolOverride.Relics.Where(r => r != null))
                        assets.Add(relic);
                }

                if (config.mapGraphSO != null)
                {
                    assets.Add(config.mapGraphSO);
                    var map = config.mapGraphSO.MapPrefabEditor;
                    if (map != null)
                    {
                        assets.Add(map);
                        foreach (var node in map.GetComponentsInChildren<MapNode>(true))
                            assets.Add(node);
                        foreach (var fog in map.GetComponentsInChildren<FogArea>(true))
                            assets.Add(fog);
                    }
                }

                foreach (var spawn in config.spawnConfigs ?? new List<NodeSpawnConfig>())
                {
                    foreach (var entry in spawn?.entities ?? new List<EntityEntry>())
                    {
                        if (entry?.data != null)
                            AddWithReferences(entry.data, assets);
                    }
                }
            }

            var json = assets
                .OrderBy(AssetDatabase.GetAssetPath, StringComparer.Ordinal)
                .ThenBy(a => a.name, StringComparer.Ordinal)
                .Select(EditorJsonUtility.ToJson);
            return Hash128.Compute(string.Join("\n", json)).ToString();
        }

        // Data entity + mọi ScriptableObject nó tham chiếu (ambush enemy, reward itemData, weaponData…), theo chiều sâu.
        private static void AddWithReferences(ScriptableObject root, HashSet<UnityEngine.Object> assets)
        {
            var pending = new Stack<ScriptableObject>();
            pending.Push(root);
            while (pending.Count > 0)
            {
                var current = pending.Pop();
                if (!assets.Add(current)) continue;

                using var serialized = new SerializedObject(current);
                var property = serialized.GetIterator();
                while (property.Next(true))
                {
                    if (property.propertyType == SerializedPropertyType.ObjectReference
                        && property.objectReferenceValue is ScriptableObject referenced
                        && !assets.Contains(referenced))
                        pending.Push(referenced);
                }
            }
        }

        public static int Apply(BalanceLevel draft, string fingerprint, string onlyNodeKey)
        {
            if (Fingerprint(draft.Root, draft.Database) != fingerprint)
                throw new InvalidOperationException(SourceChangedMessage);

            var changes = new List<(BalancePhase phase, BalanceNode node, BalanceEntity entity)>();
            foreach (var phase in draft.Phases)
            {
                foreach (var node in phase.Nodes.Values)
                {
                    if (onlyNodeKey != null && node.Key != onlyNodeKey) continue;

                    foreach (var entity in node.Entities)
                    {
                        if (entity.IsNumeric && !entity.Locked && entity.Value != entity.Current)
                            changes.Add((phase, node, entity));
                    }
                }
            }

            // Runtime: override ≤ 0 nghĩa là "dùng giá trị SO" → không bao giờ ghi < 1.
            var invalid = changes.FirstOrDefault(c => c.entity.Value < 1);
            if (invalid.entity != null)
                throw new InvalidOperationException($"{invalid.node.Key}: giá trị {invalid.entity.Value} < 1 — override ≤ 0 sẽ thành giá trị mặc định của SO.");

            if (changes.Count == 0) return 0;

            var configs = changes.Select(c => c.phase.Config).Distinct().ToArray();
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Apply Power Balance");
            Undo.RecordObjects(configs, "Apply Power Balance");

            foreach (var (phase, node, entity) in changes)
            {
                phase.Config.spawnConfigs[node.SpawnConfigIndex].entities[entity.SpawnIndex].powerOverride = entity.Value;
                entity.Current = entity.Value;
            }

            foreach (var config in configs)
            {
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssetIfDirty(config);
            }

            Undo.CollapseUndoOperations(group);
            return changes.Count;
        }

        // Tạo RelicPoolSO mới từ pool nháp và gán relicPoolOverride cho root level (thao tác lưu riêng).
        public static RelicPoolSO SavePool(BalanceLevel draft, string fingerprint, string assetPath)
        {
            if (Fingerprint(draft.Root, draft.Database) != fingerprint)
                throw new InvalidOperationException(SourceChangedMessage);
            if (!assetPath.StartsWith("Assets/", StringComparison.Ordinal) || !assetPath.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Chọn đường dẫn .asset trong thư mục Assets.");
            if (draft.Pool.Any(r => r == null) || draft.Pool.GroupBy(r => r.relicId).Any(g => string.IsNullOrEmpty(g.Key) || g.Count() > 1))
                throw new ArgumentException("Pool cần relicId duy nhất, không rỗng.");

            assetPath = AssetDatabase.GenerateUniqueAssetPath(assetPath);
            var pool = ScriptableObject.CreateInstance<RelicPoolSO>();
            var serialized = new SerializedObject(pool);
            var list = serialized.FindProperty("relics");
            list.arraySize = draft.Pool.Count;
            for (int i = 0; i < draft.Pool.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = draft.Pool[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // Không RegisterCreatedObjectUndo: Undo huỷ object đã thành asset → để lại file hỏng.
            // Undo chỉ bỏ gán relicPoolOverride; file pool vẫn còn trên đĩa (xoá tay nếu không dùng).
            AssetDatabase.CreateAsset(pool, assetPath);
            Undo.RecordObject(draft.Root, "Assign level relic pool");
            draft.Root.relicPoolOverride = pool;
            EditorUtility.SetDirty(draft.Root);
            AssetDatabase.SaveAssetIfDirty(draft.Root);
            return pool;
        }
    }
}
