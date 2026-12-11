using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Entities;
using HeroTower.Level;
using HeroTower.Map;
using HeroTower.Relic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HeroTower.Editor.LevelValidation
{
    public enum IssueSeverity
    {
        Error,
        Warning
    }

    public sealed class LevelIssue
    {
        public IssueSeverity Severity;
        public string Message;
        public Object Target;
    }

    public sealed class LevelCheckEntry
    {
        public string Database;
        public int Slot;
        public LevelConfigSO Root;
        public int PhaseCount;
        public WinCheckResult Win;
        public readonly List<LevelIssue> Issues = new();

        public int Errors => Issues.Count(i => i.Severity == IssueSeverity.Error);
        public int Warnings => Issues.Count(i => i.Severity == IssueSeverity.Warning);
    }

    [Serializable]
    public sealed class LevelValidatorSettings
    {
        public bool simulate = true;
        public int runs = 300;
        public int seed = 12345;
    }

    // Quét CHỈ ĐỌC mọi level trong LevelDatabase Normal + TapJoy: đích theo levelType, theme ↔ map, entity Missing, có thắng được không.
    public static class LevelValidator
    {
        public const string DefaultReportPath = "Temp/LevelValidator_Report.md";

        public static readonly (string label, string path)[] Databases =
        {
            ("Normal", "Assets/_Game/Data/Configs/LevelDatabase_Normal.asset"),
            ("TapJoy", "Assets/_Game/Data/Configs/LevelDatabase_TapJoy.asset")
        };

        // cancel(label, progress) trả true để huỷ.
        public static List<LevelCheckEntry> Run(LevelValidatorSettings settings, Func<string, float, bool> cancel = null)
        {
            var entries = new List<LevelCheckEntry>();
            var balanceConfig = settings.simulate ? FindFirst<BalanceConfigSO>() : null;
            var relicDb = settings.simulate ? FindFirst<RelicDatabaseSO>() : null;
            var winCache = new Dictionary<LevelConfigSO, (List<LevelIssue> issues, WinCheckResult win)>();

            if (settings.simulate && balanceConfig == null)
                balanceConfig = ScriptableObject.CreateInstance<BalanceConfigSO>();

            var jobs = new List<(string label, LevelDatabaseSO db, int slot)>();
            foreach (var (label, path) in Databases)
            {
                var db = AssetDatabase.LoadAssetAtPath<LevelDatabaseSO>(path);
                if (db == null)
                {
                    var missing = new LevelCheckEntry { Database = label, Slot = -1 };
                    missing.Issues.Add(new LevelIssue { Severity = IssueSeverity.Error, Message = $"Không tìm thấy database {path}." });
                    entries.Add(missing);
                    continue;
                }

                for (int slot = 0; slot < db.TotalLevels; slot++)
                    jobs.Add((label, db, slot));
            }

            for (int j = 0; j < jobs.Count; j++)
            {
                var (label, db, slot) = jobs[j];
                var root = db.GetAll()[slot];
                if (cancel != null && cancel($"{label} — Level {slot + 1} ({(root != null ? root.name : "trống")})", (float)j / jobs.Count))
                    throw new OperationCanceledException("Đã huỷ quét level.");

                var entry = new LevelCheckEntry { Database = label, Slot = slot, Root = root };
                entries.Add(entry);

                if (root == null)
                {
                    Add(entry, IssueSeverity.Error, "Slot trống hoặc trỏ tới asset không tồn tại (Missing).", db);
                    continue;
                }

                CheckStructure(entry);

                if (!settings.simulate) continue;
                if (!winCache.TryGetValue(root, out var cached))
                {
                    cached = Simulate(root, relicDb, balanceConfig, settings);
                    winCache[root] = cached;
                }

                entry.Win = cached.win;
                entry.Issues.AddRange(cached.issues);
            }

            return entries;
        }

        // ─── Luật nội dung ───────────────────────────────────────────────────────

        private static void CheckStructure(LevelCheckEntry entry)
        {
            var root = entry.Root;
            foreach (var issue in LevelPhaseValidator.Validate(root))
                Add(entry, issue.Severity == PhaseIssueSeverity.Error ? IssueSeverity.Error : IssueSeverity.Warning, "Multi-Phase: " + issue.Message, root);

            var phases = new PhaseRunState(root).Phases;
            entry.PhaseCount = phases.Count;

            for (int i = 0; i < phases.Count; i++)
            {
                var config = phases[i];
                if (config == null) continue;

                string prefix = phases.Count > 1 ? $"Phase {i + 1} ({config.name}): " : "";
                CheckPhase(entry, config, prefix, i == 0);
            }
        }

        private static void CheckPhase(LevelCheckEntry entry, LevelConfigSO config, string prefix, bool isFirst)
        {
            if (config.mapGraphSO == null)
                Add(entry, IssueSeverity.Error, prefix + "thiếu MapGraphSO.", config);
            if (string.IsNullOrEmpty(config.playerStartNodeId))
                Add(entry, IssueSeverity.Error, prefix + "chưa chọn playerStartNodeId.", config);
            if (isFirst && config.playerStartPower < 1)
                Add(entry, IssueSeverity.Error, prefix + "playerStartPower < 1.", config);

            var expectedMap = LevelRules.ExpectedMap(config.enemyTheme);
            if (config.mapType != expectedMap)
                Add(entry, IssueSeverity.Error, prefix + $"enemyTheme = {config.enemyTheme} phải đi với {expectedMap}, đang là {config.mapType}.", config);

            // Chỉ node có thật trong prefab map mới được runtime spawn; spawn/graph thừa trong SO bị bỏ qua.
            if (config.mapGraphSO == null) return;
            var map = MapGraphPrefabSync.ResolvePrefab(config.mapGraphSO, out var mapError);
            if (map == null)
            {
                Add(entry, IssueSeverity.Error, prefix + mapError, config.mapGraphSO);
                return;
            }

            var realNodes = MapGraphPrefabSync.ReadNodeIds(map);
            if (!realNodes.Contains(config.playerStartNodeId ?? ""))
                Add(entry, IssueSeverity.Error, prefix + $"start node '{config.playerStartNodeId}' không có trong prefab '{map.name}'.", config);

            var ghosts = MapGraphPrefabSync.Analyze(config.mapGraphSO, realNodes, new[] { config });
            if (ghosts.HasCleanable)
                Add(entry, IssueSeverity.Warning, prefix + $"SO có dữ liệu thừa so với prefab '{map.name}' (bỏ qua khi kiểm tra): "
                    + string.Join(" ", MapGraphPrefabSync.Describe(ghosts).Where(l => !l.Contains("start node")))
                    + " → mở LevelConfig / MapGraph, bấm \"Kiểm tra node / đường thừa\" để xoá.", config);

            int endRooms = 0, bosses = 0, princesses = 0;
            var offTheme = new Dictionary<EntityDataSO, List<string>>();

            foreach (var spawn in config.spawnConfigs ?? new List<NodeSpawnConfig>())
            {
                if (spawn?.entities == null || !realNodes.Contains(spawn.nodeId ?? "")) continue;

                for (int e = 0; e < spawn.entities.Count; e++)
                {
                    var data = spawn.entities[e]?.data;
                    if (data == null)
                    {
                        Add(entry, IssueSeverity.Error, prefix + $"{spawn.nodeId}: entity[{e}] trống hoặc Missing — runtime bỏ qua, node không có gì.", config);
                        continue;
                    }

                    switch (data)
                    {
                        case BossEntityDataSO: bosses++; break;
                        case PrincessDataSO: princesses++; break;
                        case EndRoomDataSO: endRooms++; break;
                    }

                    TrackTheme(data, config, spawn.nodeId, offTheme);
                    var item = spawn.entities[e];
                    if (data is RewardRoomDataSO room && BalanceLevelReader.Classify(item, config.levelType, out _) == BalanceEntityKind.Ambush)
                    {
                        var ambush = item.overrideRewardRoomContent && item.rewardRoomAmbushEnemyDataOverride != null
                            ? item.rewardRoomAmbushEnemyDataOverride
                            : room.ambushEnemyData;
                        if (ambush != null)
                            TrackTheme(ambush, config, spawn.nodeId + " (phục kích)", offTheme);
                    }
                }
            }

            var warnings = new List<string>();
            foreach (var error in LevelRules.CheckGoal(config.levelType, endRooms, bosses, princesses, warnings))
                Add(entry, IssueSeverity.Error, prefix + error, config);
            foreach (var warning in warnings)
                Add(entry, IssueSeverity.Warning, prefix + warning, config);

            foreach (var pair in offTheme)
            {
                var theme = LevelRules.ThemeFromAssetName(pair.Key.name);
                Add(entry, IssueSeverity.Warning,
                    prefix + $"'{pair.Key.name}' (theme {theme}) nằm trong level theme {config.enemyTheme} — node {string.Join(", ", pair.Value.Distinct())}.", config);
            }
        }

        private static void TrackTheme(EntityDataSO data, LevelConfigSO config, string nodeId, Dictionary<EntityDataSO, List<string>> offTheme)
        {
            if (data is not EnemyDataSO) return;

            var theme = LevelRules.ThemeFromAssetName(data.name);
            if (theme == null || theme == config.enemyTheme) return;

            if (!offTheme.TryGetValue(data, out var nodes))
                offTheme[data] = nodes = new List<string>();
            nodes.Add(nodeId);
        }

        // ─── Thắng được không ───────────────────────────────────────────────────

        private static (List<LevelIssue>, WinCheckResult) Simulate(LevelConfigSO root, RelicDatabaseSO relicDb, BalanceConfigSO config,
            LevelValidatorSettings settings)
        {
            var issues = new List<LevelIssue>();
            var readIssues = new BalanceIssues();
            BalanceLevel level;
            try
            {
                level = BalanceLevelReader.Read(root, relicDb, readIssues, relicDb != null);
            }
            catch (Exception ex)
            {
                issues.Add(Issue(IssueSeverity.Error, $"Không đọc được level để mô phỏng: {ex.Message}", root));
                return (issues, null);
            }

            if (level == null || readIssues.HasErrors || level.Phases.Count == 0)
            {
                foreach (var error in readIssues.Errors.Distinct())
                    issues.Add(Issue(IssueSeverity.Error, "Mô phỏng: " + error, root));
                issues.Add(Issue(IssueSeverity.Error, "Không mô phỏng được (lỗi ở trên) — coi như KHÔNG thắng được, sửa rồi quét lại.", root));
                return (issues, null);
            }

            var win = LevelWinCheck.Run(level, config, Mathf.Max(10, settings.runs), settings.seed);
            switch (win.Verdict)
            {
                case WinVerdict.NoWinFound:
                    issues.Add(Issue(IssueSeverity.Error,
                        $"KHÔNG THẮNG ĐƯỢC: {win.Attempts} lượt mô phỏng (không RV, không Booster, không Revive, có thử cả relic) không lượt nào thắng. " +
                        $"Lý do thua nhiều nhất: {win.MainLoseReason} {win.FurthestLoss}", root));
                    break;
                case WinVerdict.OnlyWithRelic:
                    issues.Add(Issue(IssueSeverity.Warning,
                        $"Chỉ thắng được nhờ relic — không relic thì {win.Attempts} lượt không lượt nào thắng. Lý do thua: {win.MainLoseReason} {win.FurthestLoss}", root));
                    break;
            }

            return (issues, win);
        }

        // ─── Báo cáo ────────────────────────────────────────────────────────────

        public static string ToMarkdown(List<LevelCheckEntry> entries, LevelValidatorSettings settings)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Level Validator");
            sb.AppendLine();
            sb.AppendLine($"Thời điểm: {DateTime.Now:yyyy-MM-dd HH:mm} — mô phỏng: {(settings.simulate ? $"bật, {settings.runs} lượt/kịch bản" : "tắt")}");
            sb.AppendLine();

            foreach (var group in entries.GroupBy(e => e.Database))
            {
                var list = group.ToList();
                int err = list.Count(e => e.Errors > 0);
                int warn = list.Count(e => e.Errors == 0 && e.Warnings > 0);
                sb.AppendLine($"## Bộ {group.Key}: {list.Count} level — LỖI {err}, chỉ cảnh báo {warn}, OK {list.Count - err - warn}");
                sb.AppendLine();

                foreach (var e in list.Where(e => e.Issues.Count > 0))
                {
                    sb.AppendLine($"### Level {e.Slot + 1} ({(e.Root != null ? e.Root.name : "slot trống")}){WinText(e)}");
                    foreach (var issue in e.Issues.OrderBy(i => i.Severity))
                        sb.AppendLine($"- {(issue.Severity == IssueSeverity.Error ? "⛔" : "⚠️")} {issue.Message}");
                    sb.AppendLine();
                }
            }

            return sb.ToString();
        }

        public static string WinText(LevelCheckEntry e) =>
            e.Win == null ? "" : e.Win.Verdict == WinVerdict.Winnable ? $" — thắng {e.Win.SensibleWinRate:P0} (Sensible)" : "";

        // Cho CLI / eval: quét, ghi báo cáo, trả dòng tóm tắt.
        public static string RunToFile(string reportPath = DefaultReportPath, int runs = 300)
        {
            var settings = new LevelValidatorSettings { runs = runs };
            var entries = Run(settings);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(reportPath)) ?? ".");
            File.WriteAllText(reportPath, ToMarkdown(entries, settings), new UTF8Encoding(false));
            return string.Join(" | ", entries.GroupBy(e => e.Database)
                .Select(g => $"{g.Key}: {g.Count(e => e.Errors > 0)} level lỗi / {g.Count()}"));
        }

        private static void Add(LevelCheckEntry entry, IssueSeverity severity, string message, Object target) =>
            entry.Issues.Add(Issue(severity, message, target));

        private static LevelIssue Issue(IssueSeverity severity, string message, Object target) =>
            new() { Severity = severity, Message = message, Target = target };

        private static T FindFirst<T>() where T : Object
        {
            var guid = AssetDatabase.FindAssets("t:" + typeof(T).Name).FirstOrDefault();
            return guid == null ? null : AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
        }
    }
}
