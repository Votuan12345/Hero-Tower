using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Entities;
using HeroTower.Level;
using HeroTower.Map;
using HeroTower.Shared;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace HeroTower.Editor.LevelAudit
{
    // Rà soát CHỈ ĐỌC cả hai bộ level (Normal / TapJoy): đường tới đích, reference mất, Addressable thiếu / thừa.
    // Không sửa, không SetDirty asset nào. Chạy: menu Tools/Level/Level Audit (read-only) hoặc LevelAuditTool.Run(path).
    public static class LevelAuditTool
    {
        public const string DefaultReportPath = "Temp/LevelAudit_Report.md";

        private static readonly (string label, string path)[] Databases =
        {
            ("Normal", "Assets/_Game/Data/Configs/LevelDatabase_Normal.asset"),
            ("TapJoy", "Assets/_Game/Data/Configs/LevelDatabase_TapJoy.asset")
        };

        private sealed class LevelResult
        {
            public int Slot;
            public LevelConfigSO Root;
            public int PhaseCount;
            public readonly List<string> Errors = new();
            public readonly List<string> Warnings = new();
        }

        private sealed class AddrInfo
        {
            public string Guid;
            public string AssetPath;
            public string Group;     // null = chưa Addressable
            public bool Implicit;    // nằm trong folder Addressable
            public bool IncludeInBuild = true;
        }

        private sealed class Context
        {
            public AddressableAssetSettings Settings;
            public readonly Dictionary<string, List<string>> PrefabIssues = new();      // asset path → lỗi prefab
            public readonly Dictionary<string, List<string>> PrefabWarnings = new();
            public readonly Dictionary<EntityDataSO, string> EntityIssues = new();       // null = OK
            public readonly HashSet<string> UsedGuids = new();                           // guid Addressable mà level dùng
            // map prefab guid → (group, levels dùng)
            public readonly Dictionary<string, (AddrInfo info, SortedSet<string> users, MapType mapType)> MapPrefabs = new();
            public readonly HashSet<MapGraphSO> UsedGraphs = new();
            public readonly HashSet<LevelConfigSO> UsedConfigs = new();
            public readonly HashSet<MapType> UsedMapTypes = new();
        }

        [MenuItem("Tools/Level/Level Audit (read-only)")]
        private static void RunFromMenu()
        {
            var summary = Run(DefaultReportPath);
            Debug.Log($"[LevelAudit] {summary}\nReport: {Path.GetFullPath(DefaultReportPath)}");
            EditorUtility.RevealInFinder(DefaultReportPath);
        }

        // Trả về dòng tóm tắt; báo cáo đầy đủ ghi ra reportPath (markdown).
        public static string Run(string reportPath)
        {
            var ctx = new Context { Settings = AddressableAssetSettingsDefaultObject.Settings };
            var sb = new StringBuilder();
            var summary = new List<string>();

            sb.AppendLine("# Level Audit (read-only)");
            sb.AppendLine();
            sb.AppendLine($"Thời điểm: {System.DateTime.Now:yyyy-MM-dd HH:mm}");
            sb.AppendLine();
            sb.AppendLine("Kiểm tra tĩnh, bỏ qua Power: đi tới đích nếu mọi Door/Fog trên đường mở được bằng Lever tới được (Teleport đi theo Pair Id). " +
                          "Map đọc từ prefab **Addressable** (bản chạy trên máy thật); nếu ref Addressable hỏng thì dùng Map Prefab Editor để kiểm tra tiếp.");
            sb.AppendLine();

            if (ctx.Settings == null)
                sb.AppendLine("> ⛔ Không tìm thấy AddressableAssetSettings — bỏ qua phần Addressable.\n");

            var dbSections = new StringBuilder();
            foreach (var (label, path) in Databases)
            {
                var db = AssetDatabase.LoadAssetAtPath<LevelDatabaseSO>(path);
                if (db == null)
                {
                    summary.Add($"{label}: ⛔ không tìm thấy database {path}");
                    dbSections.AppendLine($"## Bộ {label}\n\n⛔ Không tìm thấy `{path}`.\n");
                    continue;
                }

                var results = AuditDatabase(label, db, ctx);
                int err = results.Count(r => r.Errors.Count > 0);
                int warn = results.Count(r => r.Errors.Count == 0 && r.Warnings.Count > 0);
                int ok = results.Count - err - warn;
                summary.Add($"{label}: {results.Count} level — OK {ok}, chỉ cảnh báo {warn}, LỖI {err}");
                WriteDatabaseSection(dbSections, label, path, db, results);
            }

            var otherDbs = AssetDatabase.FindAssets("t:LevelDatabaseSO")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => Databases.All(d => d.path != p))
                .ToList();

            sb.AppendLine("## Tóm tắt");
            sb.AppendLine();
            foreach (var line in summary)
                sb.AppendLine($"- {line}");
            if (otherDbs.Count > 0)
                sb.AppendLine($"- LevelDatabaseSO khác trong project (không kiểm tra): {string.Join(", ", otherDbs.Select(p => $"`{p}`"))}");
            sb.AppendLine();

            sb.Append(dbSections);

            CheckBackgrounds(ctx, sb);
            WriteMapAddressables(ctx, sb, out var missingAddr);
            WriteUnusedEntries(ctx, sb, out var unusedCount);
            WriteSharedPrefabIssues(ctx, sb);

            summary.Add($"Map prefab thiếu/hỏng Addressable: {missingAddr}");
            summary.Add($"Entry Addressable level/map không DB nào dùng: {unusedCount}");

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(reportPath)) ?? ".");
            File.WriteAllText(reportPath, sb.ToString(), new UTF8Encoding(false));
            return string.Join(" | ", summary);
        }

        // ─── Database / level ────────────────────────────────────────────────────

        private static List<LevelResult> AuditDatabase(string label, LevelDatabaseSO db, Context ctx)
        {
            var results = new List<LevelResult>();
            var all = db.GetAll();
            var seen = new Dictionary<LevelConfigSO, int>();

            for (int slot = 0; slot < all.Count; slot++)
            {
                var root = all[slot];
                var result = new LevelResult { Slot = slot, Root = root };
                results.Add(result);

                if (root == null)
                {
                    result.Errors.Add("Slot trống / trỏ tới asset không tồn tại (Missing).");
                    continue;
                }

                if (seen.TryGetValue(root, out var firstSlot))
                    result.Warnings.Add($"Dùng lại config của slot {firstSlot} (level {firstSlot + 1}).");
                else
                    seen[root] = slot;

                if (root.levelId != slot)
                    result.Warnings.Add($"levelId = {root.levelId} nhưng nằm ở slot {slot} — chưa Sync Level IDs.");

                AuditLevel(root, $"{label} L{slot + 1}", result, ctx);
            }

            if (db.LoopStartLevel > all.Count)
                results.Last().Warnings.Add($"Database loopStartLevel = {db.LoopStartLevel} > số level {all.Count}.");

            return results;
        }

        private static void AuditLevel(LevelConfigSO root, string user, LevelResult result, Context ctx)
        {
            ctx.UsedConfigs.Add(root);

            foreach (var issue in LevelPhaseValidator.Validate(root))
                (issue.Severity == PhaseIssueSeverity.Error ? result.Errors : result.Warnings).Add("Multi-Phase: " + issue.Message);

            var phases = new PhaseRunState(root).Phases;
            result.PhaseCount = phases.Count;

            for (int i = 0; i < phases.Count; i++)
            {
                var config = phases[i];
                if (config == null) continue;
                ctx.UsedConfigs.Add(config);

                string prefix = phases.Count > 1 ? $"Phase {i + 1} ('{config.name}')" : "Level";
                bool isLast = i == phases.Count - 1;

                if (i == 0 && config.playerStartPower < 1)
                    result.Errors.Add($"{prefix}: playerStartPower < 1.");
                if (string.IsNullOrEmpty(config.playerStartNodeId))
                    result.Errors.Add($"{prefix}: chưa chọn playerStartNodeId.");

                CheckSpawnEntries(config, prefix, result, ctx);

                var graph = config.mapGraphSO;
                if (graph == null)
                {
                    result.Errors.Add($"{prefix}: thiếu MapGraphSO (field null hoặc Missing).");
                    continue;
                }

                ctx.UsedGraphs.Add(graph);
                ctx.UsedMapTypes.Add(config.mapType);
                CheckGraph(graph, prefix, result);

                var map = ResolveShippingMap(graph, config, prefix, user, result, ctx);
                if (map == null) continue;

                CheckMapPrefab(map, prefix, result, ctx);

                var issues = new BalanceIssues();
                var source = ReadMapSource(map, prefix, result);
                var phase = BalanceLevelReader.BuildPhase(config, graph, source, i, issues);

                string readerGoalError = $"Phase {i + 1}: không có goal";
                foreach (var e in issues.Errors)
                {
                    if (!isLast && e.StartsWith(readerGoalError)) continue; // phase giữa: đích là cửa thoát phase
                    result.Errors.Add(Rename(e, i, prefix));
                }

                foreach (var w in issues.Warnings.Where(w => !issues.Limits.Contains(w)))
                    result.Warnings.Add(Rename(w, i, prefix));

                CheckReachability(phase, isLast, prefix, result);
            }
        }

        private static string Rename(string message, int phaseIndex, string prefix)
        {
            string tag = $"Phase {phaseIndex + 1}";
            return message.StartsWith(tag) ? prefix + message.Substring(tag.Length) : message;
        }

        private static void CheckSpawnEntries(LevelConfigSO config, string prefix, LevelResult result, Context ctx)
        {
            if (config.spawnConfigs == null) return;

            for (int s = 0; s < config.spawnConfigs.Count; s++)
            {
                var spawn = config.spawnConfigs[s];
                if (spawn == null) { result.Errors.Add($"{prefix}: spawnConfigs[{s}] null."); continue; }
                if (string.IsNullOrEmpty(spawn.nodeId)) result.Errors.Add($"{prefix}: spawnConfigs[{s}] có nodeId rỗng.");
                if (spawn.entities == null) continue;

                for (int e = 0; e < spawn.entities.Count; e++)
                {
                    var entry = spawn.entities[e];
                    if (entry == null || entry.data == null)
                    {
                        result.Errors.Add($"{prefix}/{spawn.nodeId}: entity[{e}] trống (data null hoặc Missing) — runtime bỏ qua.");
                        continue;
                    }

                    CheckEntityData(entry.data, $"{prefix}/{spawn.nodeId}", result, ctx);

                    if (entry.data is RewardRoomDataSO room)
                    {
                        var ambush = entry.overrideRewardRoomContent && entry.rewardRoomAmbushEnemyDataOverride != null
                            ? entry.rewardRoomAmbushEnemyDataOverride
                            : room.HasAmbushEnemy ? room.ambushEnemyData : null;
                        if (ambush != null)
                            CheckEntityData(ambush, $"{prefix}/{spawn.nodeId} (ambush)", result, ctx);
                    }
                }
            }
        }

        // Như EntitySpawner.ResolvePrefab: Enemy/Boss BẮT BUỘC addressablePrefab (Editor có fallback, máy thật thì không);
        // Item / Decor / Door / TeleportGate dùng addressablePrefab nếu có, không thì field prefab; loại khác dùng field prefab.
        private static void CheckEntityData(EntityDataSO data, string where, LevelResult result, Context ctx)
        {
            if (!ctx.EntityIssues.TryGetValue(data, out var issue))
            {
                issue = null;
                AssetReferenceGameObject reference = data switch
                {
                    EnemyDataSO enemy => enemy.addressablePrefab,
                    ItemDataSO item => item.addressablePrefab,
                    DecorDataSO decor => decor.addressablePrefab,
                    IAddressableEntityData addressable => addressable.AddressablePrefab,
                    _ => null
                };

                bool hasRef = reference != null && reference.RuntimeKeyIsValid();
                bool usesAddressable = data is EnemyDataSO || hasRef;
                if (usesAddressable)
                {
                    if (!hasRef)
                        issue = $"'{data.name}' (Enemy) chưa gán addressablePrefab — chỉ chạy trong Editor (fallback), máy thật không spawn được.";
                    else
                    {
                        var info = Describe(ctx, reference.AssetGUID);
                        ctx.UsedGuids.Add(reference.AssetGUID);
                        if (info.AssetPath == null)
                            issue = $"'{data.name}'.addressablePrefab trỏ tới asset không tồn tại (guid {reference.AssetGUID}).";
                        else if (info.Group == null)
                            issue = $"'{data.name}'.addressablePrefab ({info.AssetPath}) chưa được đánh dấu Addressable.";
                        else if (!info.IncludeInBuild)
                            issue = $"'{data.name}'.addressablePrefab nằm trong group '{info.Group}' đang tắt Include In Build.";
                    }
                }
                else if (data.prefab == null)
                {
                    issue = $"'{data.name}' ({data.GetType().Name}) thiếu field prefab.";
                }

                ctx.EntityIssues[data] = issue;
            }

            if (issue != null)
                result.Errors.Add($"{where}: {issue}");
        }

        // ─── Graph ───────────────────────────────────────────────────────────────

        private static void CheckGraph(MapGraphSO graph, string prefix, LevelResult result)
        {
            string g = $"{prefix} graph '{graph.name}'";
            var nodes = graph.Nodes.Where(n => n != null).ToList();
            if (nodes.Count != graph.Nodes.Count)
                result.Errors.Add($"{g}: có node null.");

            var empty = nodes.Count(n => string.IsNullOrEmpty(n.id));
            if (empty > 0) result.Errors.Add($"{g}: {empty} node không có id.");

            var ids = new HashSet<string>();
            foreach (var n in nodes.Where(n => !string.IsNullOrEmpty(n.id)))
            {
                if (!ids.Add(n.id))
                    result.Errors.Add($"{g}: node id '{n.id}' bị trùng.");
            }

            foreach (var n in nodes)
            {
                if (n.neighborIds == null) continue;
                foreach (var nb in n.neighborIds.Where(nb => !ids.Contains(nb ?? "")))
                    result.Errors.Add($"{g}: node '{n.id}' link tới '{nb}' không tồn tại trong graph (link gãy).");
                if (n.neighborIds.Contains(n.id))
                    result.Warnings.Add($"{g}: node '{n.id}' tự link vào chính nó.");
            }

            foreach (var n in nodes.Where(n => n.neighborIds == null || n.neighborIds.Count == 0))
                result.Warnings.Add($"{g}: node '{n.id}' không có link nào (cô lập).");

            foreach (var c in graph.Connections)
            {
                if (c == null) continue;
                if (!ids.Contains(c.fromId ?? "") || !ids.Contains(c.toId ?? ""))
                    result.Warnings.Add($"{g}: connection {c.fromId}↔{c.toId} trỏ tới node không tồn tại (dữ liệu thừa).");
            }

            // Link trong neighborIds nhưng không có connection → đi được nhưng không có waypoint (đi thẳng).
            foreach (var n in nodes)
            {
                if (n.neighborIds == null) continue;
                foreach (var nb in n.neighborIds.Where(ids.Contains))
                {
                    if (string.CompareOrdinal(n.id, nb) < 0 && graph.GetConnectionData(n.id, nb) == null)
                        result.Warnings.Add($"{g}: link {n.id}↔{nb} không có connection data (không có waypoint).");
                }
            }
        }

        // ─── Map prefab ──────────────────────────────────────────────────────────

        private static MapController ResolveShippingMap(MapGraphSO graph, LevelConfigSO config, string prefix, string user,
            LevelResult result, Context ctx)
        {
            var reference = graph.MapPrefabReference;
            var editorMap = graph.MapPrefabEditor;
            string g = $"{prefix} graph '{graph.name}'";

            if (reference == null || !reference.RuntimeKeyIsValid())
            {
                result.Errors.Add($"{g}: chưa gán Map Prefab Reference (Addressable) — máy thật không load được map" +
                                  (editorMap != null ? $" (Editor đang dùng fallback '{editorMap.name}')." : "."));
                if (editorMap == null)
                    result.Errors.Add($"{g}: Map Prefab Editor cũng trống — không có map nào.");
                return editorMap;
            }

            var info = Describe(ctx, reference.AssetGUID);
            if (info.AssetPath == null)
            {
                result.Errors.Add($"{g}: Map Prefab Reference trỏ tới asset không tồn tại (guid {reference.AssetGUID}).");
                return editorMap;
            }

            ctx.UsedGuids.Add(reference.AssetGUID);
            if (!ctx.MapPrefabs.TryGetValue(reference.AssetGUID, out var usage))
            {
                usage = (info, new SortedSet<string>(new NaturalComparer()), config.mapType);
                ctx.MapPrefabs[reference.AssetGUID] = usage;
            }

            usage.users.Add(user);

            if (info.Group == null)
                result.Errors.Add($"{g}: map prefab '{info.AssetPath}' CHƯA được đánh dấu Addressable — máy thật load lỗi.");
            else if (!info.IncludeInBuild)
                result.Errors.Add($"{g}: map prefab nằm trong group '{info.Group}' đang tắt Include In Build.");
            else
            {
                string expected = ExpectedMapGroup(config.mapType);
                if (expected != null && info.Group != expected)
                    result.Warnings.Add($"{g}: map prefab nằm ở group '{info.Group}', theo mapType {config.mapType} lẽ ra là '{expected}'.");
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(info.AssetPath);
            var map = prefab != null ? prefab.GetComponent<MapController>() : null;
            if (map == null)
            {
                result.Errors.Add($"{g}: prefab Addressable '{info.AssetPath}' không có MapController ở root.");
                return editorMap;
            }

            if (editorMap != null && editorMap != map)
                result.Warnings.Add($"{g}: Map Prefab Editor ('{editorMap.name}') khác prefab Addressable ('{map.name}') — Editor và máy thật có thể chạy map khác nhau.");

            return map;
        }

        private static string ExpectedMapGroup(MapType type) => type switch
        {
            MapType.Map1 => "Map_Theme1",
            MapType.Map2 => "Map_Theme2",
            MapType.Map3 => "Map_Theme3",
            MapType.Map4 => "Map_Theme4",
            _ => null
        };

        private static void CheckMapPrefab(MapController map, string prefix, LevelResult result, Context ctx)
        {
            string path = AssetDatabase.GetAssetPath(map.gameObject);
            if (!ctx.PrefabIssues.TryGetValue(path, out var errors))
            {
                errors = new List<string>();
                var warnings = new List<string>();
                ScanPrefab(map.gameObject, errors, warnings);

                var so = new SerializedObject(map);
                var nodes = so.FindProperty("allNodes");
                if (nodes != null)
                {
                    for (int i = 0; i < nodes.arraySize; i++)
                    {
                        if (nodes.GetArrayElementAtIndex(i).objectReferenceValue == null)
                            errors.Add($"MapController.allNodes[{i}] null/Missing — runtime lỗi khi Initialize.");
                    }
                }

                var fogs = so.FindProperty("fogAreas");
                if (fogs != null)
                {
                    for (int i = 0; i < fogs.arraySize; i++)
                    {
                        if (fogs.GetArrayElementAtIndex(i).objectReferenceValue == null)
                            warnings.Add($"MapController.fogAreas[{i}] null/Missing.");
                    }
                }

                if (so.FindProperty("powerDisplayPrefab")?.objectReferenceValue == null)
                    warnings.Add("MapController.powerDisplayPrefab trống.");

                ctx.PrefabIssues[path] = errors;
                ctx.PrefabWarnings[path] = warnings;
            }

            foreach (var e in errors)
                result.Errors.Add($"{prefix} prefab '{map.name}': {e}");
            foreach (var w in ctx.PrefabWarnings[path])
                result.Warnings.Add($"{prefix} prefab '{map.name}': {w}");
        }

        private static void ScanPrefab(GameObject root, List<string> errors, List<string> warnings)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                var go = t.gameObject;
                string goPath = HierarchyPath(go.transform, root.transform);

                int missingScripts = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
                if (missingScripts > 0)
                    errors.Add($"'{goPath}' có {missingScripts} script Missing.");

                if (PrefabUtility.IsPrefabAssetMissing(go) || go.name.Contains("(Missing Prefab"))
                    errors.Add($"'{goPath}' là nested prefab bị Missing.");

                foreach (var component in go.GetComponents<Component>())
                {
                    if (component == null) continue;
                    var so = new SerializedObject(component);
                    var prop = so.GetIterator();
                    while (prop.Next(true))
                    {
                        if (prop.propertyType != SerializedPropertyType.ObjectReference) continue;
                        if (prop.objectReferenceValue == null && prop.objectReferenceInstanceIDValue != 0)
                            errors.Add($"'{goPath}' {component.GetType().Name}.{prop.propertyPath} → Missing reference.");
                    }
                }
            }
        }

        private static string HierarchyPath(Transform t, Transform root)
        {
            var parts = new List<string>();
            for (var cur = t; cur != null && cur != root; cur = cur.parent)
                parts.Add(cur.name);
            parts.Add(root.name);
            parts.Reverse();
            return string.Join("/", parts);
        }

        // Như BalanceLevelReader.ReadMapSource nhưng đọc prefab Addressable và vẫn chạy tiếp khi có node lỗi.
        private static BalanceMapSource ReadMapSource(MapController map, string prefix, LevelResult result)
        {
            var nodes = map.GetAllNodes()?.ToList() ?? new List<MapNode>();
            if (nodes.Count == 0)
                nodes = map.GetComponentsInChildren<MapNode>(true).ToList();

            nodes = nodes.Where(n => n != null).ToList();
            foreach (var n in nodes.Where(n => string.IsNullOrEmpty(n.NodeId)))
                result.Errors.Add($"{prefix} prefab '{map.name}': MapNode '{n.name}' thiếu NodeId.");

            var valid = nodes.Where(n => !string.IsNullOrEmpty(n.NodeId)).ToList();
            foreach (var dup in valid.GroupBy(n => n.NodeId).Where(g => g.Count() > 1))
                result.Errors.Add($"{prefix} prefab '{map.name}': NodeId '{dup.Key}' bị trùng ({dup.Count()} node) — runtime bỏ qua bản sau.");

            var inChildren = map.GetComponentsInChildren<MapNode>(true).Where(n => !string.IsNullOrEmpty(n.NodeId)).Select(n => n.NodeId);
            var registered = new HashSet<string>(valid.Select(n => n.NodeId));
            var unregistered = inChildren.Where(id => !registered.Contains(id)).Distinct().ToList();
            if (unregistered.Count > 0)
                result.Warnings.Add($"{prefix} prefab '{map.name}': MapNode có trong prefab nhưng không nằm trong MapController.allNodes: {string.Join(", ", unregistered)}.");

            var source = new BalanceMapSource { NodeIds = valid.Select(n => n.NodeId).Distinct().ToList() };

            foreach (var fog in map.GetComponentsInChildren<FogArea>(true))
            {
                var covered = new SerializedObject(fog).FindProperty("coveredNodes");
                var nodeIds = new List<string>();
                if (covered != null)
                {
                    for (int i = 0; i < covered.arraySize; i++)
                    {
                        if (covered.GetArrayElementAtIndex(i).objectReferenceValue is MapNode node && !string.IsNullOrEmpty(node.NodeId))
                            nodeIds.Add(node.NodeId);
                    }
                }

                source.Fogs.Add((nodeIds, fog.RequiredTriggerIds.ToList()));
            }

            return source;
        }

        // ─── Đường đi ────────────────────────────────────────────────────────────

        private static void CheckReachability(BalancePhase phase, bool isLast, string prefix, LevelResult result)
        {
            if (phase == null || string.IsNullOrEmpty(phase.StartNodeId) || !phase.Nodes.ContainsKey(phase.StartNodeId))
                return; // lỗi start node đã được báo

            var reached = BalancePhaseState.StaticReachable(phase, null, out var triggers);

            var goals = isLast
                ? phase.Nodes.Values.Where(n => n.IsGoal(phase.LevelType)).ToList()
                : phase.Nodes.Values.Where(n => n.Has(BalanceEntityKind.PhaseDoor)).ToList();

            string goalName = isLast ? "đích (EndRoom / Princess / Boss)" : "cửa thoát phase";
            if (goals.Count == 0)
            {
                if (!isLast) result.Errors.Add($"{prefix}: không có {goalName}.");
            }
            else if (!goals.Any(n => reached.Contains(n.Id)))
            {
                result.Errors.Add($"{prefix}: KHÔNG đi tới được {goalName} ({string.Join(", ", goals.Select(n => n.Id))}) từ start '{phase.StartNodeId}' — " +
                                  "graph đứt hoặc Door/Fog chặn không mở được.");
            }

            foreach (var node in phase.Nodes.Values)
            {
                foreach (var door in node.Entities.Where(e => e.Kind == BalanceEntityKind.Door))
                {
                    var locked = door.RequiredTriggerIds.Where(id => !triggers.Contains(id)).ToList();
                    if (door.RequiredTriggerIds.Count > 0 && locked.Count > 0)
                        result.Warnings.Add($"{prefix}/{node.Id}: Door cần Trigger {string.Join(", ", locked)} nhưng Lever đó không tới được — cửa không bao giờ mở.");
                }
            }

            var unreached = phase.Nodes.Values.Where(n => !reached.Contains(n.Id)).ToList();
            if (unreached.Count > 0)
            {
                var withEntities = unreached.Where(n => n.Entities.Count > 0).Select(n => n.Id).ToList();
                result.Warnings.Add($"{prefix}: {unreached.Count} node không bao giờ tới được: {string.Join(", ", unreached.Select(n => n.Id).OrderBy(x => x, new NaturalComparer()))}" +
                                    (withEntities.Count > 0 ? $" (có entity ở: {string.Join(", ", withEntities)})." : "."));
            }
        }

        // ─── Background theo MapType ─────────────────────────────────────────────

        private static void CheckBackgrounds(Context ctx, StringBuilder sb)
        {
            var configs = AssetDatabase.FindAssets("t:MapTypeVisualConfigSO")
                .Select(g => AssetDatabase.LoadAssetAtPath<MapTypeVisualConfigSO>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(c => c != null).ToList();

            sb.AppendLine("## Background theo MapType (MapTypeVisualConfigSO)");
            sb.AppendLine();
            if (configs.Count == 0)
            {
                sb.AppendLine("Không có MapTypeVisualConfigSO.\n");
                return;
            }

            foreach (var cfg in configs)
            {
                sb.AppendLine($"`{AssetDatabase.GetAssetPath(cfg)}`");
                sb.AppendLine();
                foreach (var type in ctx.UsedMapTypes.OrderBy(t => t))
                {
                    var entry = cfg.GetEntry(type);
                    string status;
                    if (entry == null) status = "⚠️ không có entry";
                    else if (entry.addressablePrefab == null || !entry.addressablePrefab.RuntimeKeyIsValid()) status = "⚠️ chưa gán addressablePrefab";
                    else
                    {
                        var info = Describe(ctx, entry.addressablePrefab.AssetGUID);
                        ctx.UsedGuids.Add(entry.addressablePrefab.AssetGUID);
                        status = info.AssetPath == null ? "⛔ asset không tồn tại"
                            : info.Group == null ? $"⛔ `{info.AssetPath}` chưa Addressable"
                            : $"OK — `{info.AssetPath}` (group {info.Group})";
                    }

                    sb.AppendLine($"- {type}: {status}");
                }

                sb.AppendLine();
            }
        }

        // ─── Addressable ─────────────────────────────────────────────────────────

        private static AddrInfo Describe(Context ctx, string guid)
        {
            var info = new AddrInfo { Guid = guid };
            var path = AssetDatabase.GUIDToAssetPath(guid);
            info.AssetPath = string.IsNullOrEmpty(path) || AssetDatabase.LoadMainAssetAtPath(path) == null ? null : path;
            if (ctx.Settings == null) return info;

            var entry = ctx.Settings.FindAssetEntry(guid, true);
            if (entry == null) return info;

            info.Group = entry.parentGroup != null ? entry.parentGroup.Name : "(không group)";
            info.Implicit = entry.guid != guid;
            var schema = entry.parentGroup != null ? entry.parentGroup.GetSchema<BundledAssetGroupSchema>() : null;
            info.IncludeInBuild = schema == null || schema.IncludeInBuild;
            return info;
        }

        private static void WriteMapAddressables(Context ctx, StringBuilder sb, out int missing)
        {
            missing = 0;
            sb.AppendLine("## Map prefab mà database đang dùng — trạng thái Addressable");
            sb.AppendLine();
            sb.AppendLine("| Map prefab | Group | Dùng bởi |");
            sb.AppendLine("|---|---|---|");

            foreach (var pair in ctx.MapPrefabs.OrderBy(p => p.Value.info.AssetPath, new NaturalComparer()))
            {
                var (info, users, _) = pair.Value;
                string group = info.Group == null ? "⛔ CHƯA Addressable"
                    : !info.IncludeInBuild ? $"⛔ {info.Group} (tắt Include In Build)"
                    : info.Group + (info.Implicit ? " (qua folder)" : "");
                if (info.Group == null || !info.IncludeInBuild) missing++;
                sb.AppendLine($"| `{Path.GetFileNameWithoutExtension(info.AssetPath)}` | {group} | {CompactUsers(users)} |");
            }

            sb.AppendLine();
            var byGroup = ctx.MapPrefabs.Values.GroupBy(v => v.info.Group ?? "(chưa Addressable)")
                .Select(g => $"{g.Key}: {g.Count()}");
            sb.AppendLine($"Tổng {ctx.MapPrefabs.Count} map prefab — theo group: {string.Join(", ", byGroup)}.");
            sb.AppendLine();
        }

        private static string CompactUsers(SortedSet<string> users)
        {
            // "Normal L1", "Normal L2", "TapJoy L1" → "Normal L1, L2; TapJoy L1"
            return string.Join("; ", users.GroupBy(u => u.Split(' ')[0])
                .Select(g => g.Key + " " + string.Join(", ", g.Select(u => u.Substring(g.Key.Length + 1)))));
        }

        private static void WriteUnusedEntries(Context ctx, StringBuilder sb, out int count)
        {
            count = 0;
            sb.AppendLine("## Entry Addressable liên quan level / map mà không database nào dùng");
            sb.AppendLine();
            if (ctx.Settings == null)
            {
                sb.AppendLine("(không có Addressable settings)\n");
                return;
            }

            // Map graph không thuộc DB nào nhưng trỏ tới prefab → để ghi chú nguồn gốc.
            var orphanGraphRefs = new Dictionary<string, List<string>>();
            foreach (var guid in AssetDatabase.FindAssets("t:MapGraphSO"))
            {
                var graph = AssetDatabase.LoadAssetAtPath<MapGraphSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (graph == null || ctx.UsedGraphs.Contains(graph)) continue;
                var r = graph.MapPrefabReference;
                if (r == null || string.IsNullOrEmpty(r.AssetGUID)) continue;
                if (!orphanGraphRefs.TryGetValue(r.AssetGUID, out var list))
                    orphanGraphRefs[r.AssetGUID] = list = new List<string>();
                list.Add(graph.name);
            }

            var rows = new List<(string group, string path, string why)>();
            foreach (var group in ctx.Settings.groups.Where(g => g != null))
            {
                bool levelGroup = group.Name.Contains("Map") || group.Name.Contains("Level");
                foreach (var entry in group.entries.ToList())
                {
                    var gathered = new List<AddressableAssetEntry>();
                    if (AssetDatabase.IsValidFolder(entry.AssetPath))
                        entry.GatherAllAssets(gathered, false, true, false);
                    else
                        gathered.Add(entry);

                    foreach (var e in gathered)
                    {
                        if (ctx.UsedGuids.Contains(e.guid)) continue;

                        var type = AssetDatabase.GetMainAssetTypeAtPath(e.AssetPath);
                        string why = null;
                        if (type == typeof(GameObject))
                        {
                            var go = AssetDatabase.LoadAssetAtPath<GameObject>(e.AssetPath);
                            if (go != null && go.GetComponent<MapController>() != null) why = "map prefab";
                        }
                        else if (type == typeof(LevelConfigSO) || type == typeof(MapGraphSO) || type == typeof(LevelDatabaseSO))
                            why = type.Name + " (không cần Addressable — được tham chiếu trực tiếp)";

                        if (why == null && levelGroup) why = "nằm trong group map/level";
                        if (why == null) continue;

                        if (orphanGraphRefs.TryGetValue(e.guid, out var graphs))
                            why += $"; chỉ graph ngoài DB trỏ tới: {string.Join(", ", graphs)}";
                        else if (why == "map prefab")
                            why += "; không graph nào trỏ tới";

                        string folderNote = e == entry ? "" : $" (trong folder `{entry.AssetPath}`)";
                        rows.Add((group.Name, e.AssetPath + folderNote, why));
                    }
                }
            }

            count = rows.Count;
            if (rows.Count == 0)
            {
                sb.AppendLine("Không có.\n");
                return;
            }

            sb.AppendLine("| # | Group | Asset | Ghi chú |");
            sb.AppendLine("|---|---|---|---|");
            int i = 1;
            foreach (var row in rows.OrderBy(r => r.group).ThenBy(r => r.path, new NaturalComparer()))
                sb.AppendLine($"| {i++} | {row.group} | `{row.path}` | {row.why} |");
            sb.AppendLine();
        }

        private static void WriteSharedPrefabIssues(Context ctx, StringBuilder sb)
        {
            var bad = ctx.PrefabIssues.Where(p => p.Value.Count > 0).ToList();
            if (bad.Count == 0) return;

            sb.AppendLine("## Map prefab có lỗi reference (gộp)");
            sb.AppendLine();
            foreach (var pair in bad.OrderBy(p => p.Key, new NaturalComparer()))
            {
                sb.AppendLine($"- `{pair.Key}`");
                foreach (var e in pair.Value.Distinct())
                    sb.AppendLine($"  - {e}");
            }

            sb.AppendLine();
        }

        // ─── Báo cáo theo level ──────────────────────────────────────────────────

        private static void WriteDatabaseSection(StringBuilder sb, string label, string path, LevelDatabaseSO db, List<LevelResult> results)
        {
            sb.AppendLine($"## Bộ {label}");
            sb.AppendLine();
            sb.AppendLine($"`{path}` — {db.TotalLevels} slot, loopStartLevel {db.LoopStartLevel}.");
            sb.AppendLine();
            sb.AppendLine("| Level | Config | Phase | Kết quả |");
            sb.AppendLine("|---|---|---|---|");
            foreach (var r in results)
            {
                string status = r.Errors.Count > 0 ? $"⛔ {r.Errors.Count} lỗi" + (r.Warnings.Count > 0 ? $", {r.Warnings.Count} cảnh báo" : "")
                    : r.Warnings.Count > 0 ? $"⚠️ {r.Warnings.Count} cảnh báo" : "✅ OK";
                sb.AppendLine($"| {r.Slot + 1} | {(r.Root != null ? r.Root.name : "—")} | {r.PhaseCount} | {status} |");
            }

            sb.AppendLine();
            foreach (var r in results.Where(r => r.Errors.Count + r.Warnings.Count > 0))
            {
                sb.AppendLine($"### {label} — Level {r.Slot + 1} ({(r.Root != null ? r.Root.name : "slot trống")})");
                sb.AppendLine();
                foreach (var e in r.Errors.Distinct()) sb.AppendLine($"- ⛔ {e}");
                foreach (var w in r.Warnings.Distinct()) sb.AppendLine($"- ⚠️ {w}");
                sb.AppendLine();
            }
        }

        private sealed class NaturalComparer : IComparer<string>
        {
            public int Compare(string a, string b) => EditorUtility.NaturalCompare(a ?? "", b ?? "");
        }
    }
}
