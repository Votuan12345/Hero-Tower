// TẠM — Analyze / thử số / ghi số cho một level qua Unity CLI, xoá sau khi dùng.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HeroTower.Entities;
using HeroTower.Level;
using HeroTower.Map;
using HeroTower.Relic;
using UnityEditor;

namespace HeroTower.Editor.PowerBalancer
{
    public static class ZZ_LevelCheck
    {
        private static BalanceConfigSO _config;
        private static RelicDatabaseSO _db;
        private static readonly BalanceSettings Settings = new() { runs = 1000, seed = 31, difficulty = BalanceDifficulty.Normal };

        public static BalanceLevel Load(string rootPath, BalanceIssues issues = null)
        {
            _config = AssetDatabase.LoadAssetAtPath<BalanceConfigSO>("Assets/_Game/Data/Configs/PowerBalancer/BalanceConfig.asset");
            _db = AssetDatabase.LoadAssetAtPath<RelicDatabaseSO>("Assets/_Game/Data/Configs/Relic/_RelicDatabase.asset");
            var root = AssetDatabase.LoadAssetAtPath<LevelConfigSO>(rootPath);
            var level = BalanceLevelReader.Read(root, _db, issues ?? new BalanceIssues(), true);
            var phases = new PhaseRunState(root).Phases;
            foreach (var phase in level.Phases)
            {
                int v = phase.Index < phases.Count
                    ? EditorPrefs.GetInt("HeroTower.PowerBalancer.PhaseDifficulty." + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(phases[phase.Index])), -1)
                    : -1;
                phase.Difficulty = v < 0 ? null : (BalanceDifficulty)v;
            }

            // TẠM: nối node thiếu link (vd "1:Node_10-Node_16") để mô phỏng qua được cửa phase.
            foreach (var link in (System.Environment.GetEnvironmentVariable("ZZ_LINKS") ?? ExtraLinks).Split(';').Where(x => x.Contains("-")))
            {
                var ph = level.Phases[int.Parse(link.Split(':')[0])];
                var ab = link.Split(':')[1].Split('-');
                if (!ph.Nodes[ab[0]].Neighbors.Contains(ab[1])) ph.Nodes[ab[0]].Neighbors.Add(ab[1]);
                if (!ph.Nodes[ab[1]].Neighbors.Contains(ab[0])) ph.Nodes[ab[1]].Neighbors.Add(ab[0]);
            }

            return level;
        }

        public static string ExtraLinks = ""; // vd "1:Node_10-Node_16" khi map thiếu link cửa phase

        // Analyze số đang có trong asset (spec = edits "phase:node=value;..." áp lên nháp trước khi Analyze, rỗng = số hiện tại).
        public static string Check(string rootPath, string edits, string outPath)
        {
            var issues = new BalanceIssues();
            var original = Load(rootPath, issues);
            var level = original.Clone();
            Edit(level, edits);

            var sb = new StringBuilder();
            sb.AppendLine($"Start Power {level.StartPower} · {level.Phases.Count} phase · độ khó {string.Join(",", level.Phases.Select(p => p.Difficulty?.ToString() ?? "chung(Normal)"))} · pool {level.Pool.Count(r => r != null)} relic: {string.Join(",", level.Pool.Where(r => r != null).Select(r => r.relicId))}");
            if (issues.Errors.Count > 0) sb.AppendLine("LỖI ĐỌC: " + string.Join(" | ", issues.Errors));
            foreach (var w in issues.Warnings.Where(w => !w.Contains("Timer") && !w.Contains("Revive"))) sb.AppendLine("Đọc: " + w);
            if (issues.Errors.Count > 0) { File.WriteAllText(outPath, sb.ToString()); return "errors"; }

            var reports = BalanceSuggester.Analyze(level, Settings, _config, null, out var score);
            var rv = level.AllNodes.Any(n => n.Entities.Exists(e => e.IsRv))
                ? BalanceScenarioRunner.CompareRv(level, Settings).Select(s => BalanceScenarioRunner.Run(level, s, _config, null)).ToList()
                : new List<BalanceScenarioReport>();
            var analysis = new BalanceAnalysis { Baseline = reports[0], RelicReports = reports.Skip(1).ToList(), RvReports = rv, Score = score };
            analysis.Insights = BalanceNodeInsights.Build(level, analysis, Settings, _config);

            sb.AppendLine($"ĐIỂM: {(score.Passed ? "ĐẠT" : "CHƯA")} — {string.Join(" ", score.Notes)}");
            foreach (var r in reports)
                sb.AppendLine($"[{r.Label}] thắng {r.WinRate:P0} · Power cuối phase TB {string.Join(" / ", r.PhaseEndPowerMean.Select(v => v.ToString("N0")))} · qua phase {string.Join("/", r.PhaseCompletions)} · thua: {string.Join("; ", r.LoseReasons.OrderByDescending(x => x.Value).Take(3).Select(x => x.Key + "×" + x.Value))}");
            for (int p = 0; p < reports[0].PhaseMainRoutes.Count; p++)
                foreach (var route in reports[0].PhaseMainRoutes[p])
                    sb.AppendLine($"  Hướng P{p + 1}: {route.Share:P0} {route.KeyWithoutRelics}");
            foreach (var route in reports.Skip(1).SelectMany(r => r.RelicRoutes).GroupBy(r => r.Key))
                sb.AppendLine($"  Hướng nhờ relic: {route.Key}");
            var conflicts = BalanceProgression.Validate(level, reports[0], _config, Settings.difficulty);
            sb.AppendLine("Validate: " + (conflicts.Count == 0 ? "không vi phạm" : "\n  " + string.Join("\n  ", conflicts)));
            foreach (var f in BalanceSuggester.RvViolations(level, rv, _config)) sb.AppendLine("RV: " + f);
            foreach (var w in BalanceWarnings.Build(level, analysis, Settings, _config).Where(w => w.Type is BalanceWarningType.DominantRoute or BalanceWarningType.DeadRoute or BalanceWarningType.BossTooEasy or BalanceWarningType.BossTooHard or BalanceWarningType.RequiresRelic or BalanceWarningType.MandatoryRelic or BalanceWarningType.ImpossibleNode))
                sb.AppendLine("Cảnh báo: " + w.Type + ": " + w.Message);

            for (int p = 0; p < level.Phases.Count; p++)
            {
                var phase = level.Phases[p];
                var ceiling = BalanceProgression.Ceiling(phase);
                sb.AppendLine($"=== P{p + 1} ({phase.LevelType}, {phase.Difficulty?.ToString() ?? "chung"}): tổng {BalanceTargetPower.MapTotal(phase):N0} · mốc {BalanceProgression.Anchor(phase) ?? "-"} · trần {ceiling.NodeId ?? "-"}={ceiling.Value:N0} ({ceiling.Source}) · mở đầu {string.Join(",", BalanceProgression.OpeningEnemies(phase))}");
                foreach (var node in phase.Nodes.Values.OrderBy(n => n.Id.Length).ThenBy(n => n.Id))
                {
                    var numeric = node.Entities.Where(e => e.IsNumeric).ToList();
                    if (numeric.Count == 0) continue;
                    var old = original.Phases[p].Nodes[node.Id].Entities.Where(e => e.IsNumeric).ToList();
                    string ents = string.Join(" + ", numeric.Select((e, k) =>
                        $"{(e.Kind == BalanceEntityKind.Item ? e.ItemType + (e.IsRv ? "RV" : "") : e.Kind.ToString())} {old[k].Value:N0}{(old[k].Value != e.Value ? " → " + e.Value.ToString("N0") : "")}{(e.Locked ? "(L)" : "")}"));
                    string line = $"  {node.Id}: {ents}";
                    if (analysis.Insights.TryGetValue(node.Key, out var i))
                    {
                        line += i.ArrivalMedian.HasValue ? $" · tới {i.ArrivalMin:N0}/{i.ArrivalMedian:N0}/{i.ArrivalMax:N0} · {i.Ratio:P0} · {i.Status}" : " · chưa lượt nào tới";
                        foreach (var w in i.Warnings) line += "\n      ⚠ " + w.Type + ": " + w.Message;
                    }
                    else if (reports[0].MedianArrivalPower.TryGetValue(node.Key, out int m))
                        line += $" · tới TV {m:N0}";
                    else
                        line += " · chưa lượt nào tới";
                    sb.AppendLine(line);
                }
            }

            File.WriteAllText(outPath, sb.ToString());
            return "done";
        }

        // Ghi edits vào LevelConfig giống Apply của tool (Undo được).
        public static string Apply(string rootPath, string edits)
        {
            var root = AssetDatabase.LoadAssetAtPath<LevelConfigSO>(rootPath);
            var level = Load(rootPath);
            Edit(level, edits);
            int written = BalanceApply.Apply(level, BalanceApply.Fingerprint(root, _db), null);
            AssetDatabase.SaveAssets();
            return "written " + written;
        }

        // "1:Node_6=9900;2:Node_9=120000" — node có 1 entity số (enemy tổng chia theo tỉ lệ; item ghi thẳng). "1:Node_6#1=…" = entity số thứ 2.
        private static void Edit(BalanceLevel level, string edits)
        {
            if (string.IsNullOrWhiteSpace(edits)) return;
            foreach (var part in edits.Split(';').Where(s => s.Contains("=")))
            {
                var kv = part.Split('=');
                string key = kv[0].Trim();
                int value = int.Parse(kv[1].Trim());
                if (key == "start") { level.StartPower = value; continue; } // "start=V" = Start Power của level
                if (key.Contains("!"))
                {
                    // "p:Node_x!amb=V" = sức phục kích; "p:Node_x!rwK=V" = value của reward thứ K (thay bằng bản copy, không đụng SO).
                    string what = key.Split('!')[1];
                    if (what == "type")
                    {
                        foreach (var it in level.FindNode(key.Split('!')[0]).Entities.Where(e => e.Kind == BalanceEntityKind.Item)) it.ItemType = (HeroTower.Shared.ItemType)value;
                        continue;
                    }

                    if (what == "rng")
                    {
                        foreach (var r in level.FindNode(key.Split('!')[0]).Entities.Where(e => e.RangedRadius > 0)) r.RangedDamage = value;
                        continue;
                    }

                    var room = level.FindNode(key.Split('!')[0]).Entities.First(e => e.Kind is BalanceEntityKind.Ambush or BalanceEntityKind.RewardRoom);
                    if (what == "amb") room.AmbushPower = value;
                    else if (what.StartsWith("rwm"))
                    {
                        int k = int.Parse(what.Substring(3));
                        var src = room.Rewards[k];
                        room.Rewards[k] = new RewardRoomRewardEntry { rewardType = src.rewardType, itemData = src.itemData, powerMode = (RewardRoomPowerMode)value, value = src.value };
                    }
                    else
                    {
                        int k = int.Parse(what.Substring(2));
                        var src = room.Rewards[k];
                        room.Rewards[k] = new RewardRoomRewardEntry { rewardType = src.rewardType, itemData = src.itemData, powerMode = src.powerMode, value = value };
                    }
                    continue;
                }
                int index = -1;
                if (key.Contains("#")) { index = int.Parse(key.Split('#')[1]); key = key.Split('#')[0]; }
                var node = level.FindNode(key);
                var numeric = node.Entities.Where(e => e.IsNumeric).ToList();
                if (index >= 0) { numeric[index].Value = value; continue; }

                var enemies = node.Entities.Where(e => e.IsEnemy && !e.Locked).ToList();
                if (enemies.Count > 0) BalanceSuggester.Split(enemies, value);
                else numeric[0].Value = value;
            }
        }

        // Thử số theo từng bước: "key=value" (cố định) hoặc "key@ratio" (× Power lúc tới trung vị, mô phỏng lại sau mỗi bước).
        // Cuối cùng kẹp bằng Constrain theo Power lúc tới mới, rồi in Check + chuỗi edits để Apply đúng số đã kiểm.
        public static string Tune(string rootPath, string steps, string outPath)
        {
            var original = Load(rootPath);
            var level = original.Clone();
            foreach (var step in steps.Split(';').Select(x => x.Trim()).Where(x => x.Length > 0))
            {
                if (step.StartsWith("OP:")) { foreach (var e in level.FindNode(step.Substring(3)).Entities.Where(e => e.IsRv)) e.RvAllowOp = true; continue; }
                if (step.StartsWith("ITEMS"))
                {
                    // "ITEMS:2" = chỉ gợi ý item của phase index 2 (khoá tạm item phase khác).
                    int only = step.Contains(":") ? int.Parse(step.Split(':')[1]) : -1;
                    var temp = level.AllNodes.Where(n => only >= 0 && n.Phase != only).SelectMany(n => n.Entities).Where(e => e.Kind == BalanceEntityKind.Item && !e.Locked).ToList();
                    foreach (var e in temp) e.Locked = true;
                    level = BalanceSuggester.SuggestItems(level, Settings, _config, null).Level;
                    foreach (var n in level.AllNodes.Where(n => only >= 0 && n.Phase != only))
                    foreach (var e in n.Entities.Where(e => e.Kind == BalanceEntityKind.Item)) e.Locked = original.FindNode(n.Key).Entities[n.Entities.IndexOf(e)].Locked;
                    continue;
                }
                if (step == "RV") { var rvr = BalanceSuggester.SuggestRv(level, Settings, _config, null); System.IO.File.WriteAllText(outPath + ".rv.txt", rvr.Note ?? ""); level = rvr.Level; continue; }
                if (step.Contains("="))
                {
                    Edit(level, step);
                    continue;
                }

                var kv = step.Split('@');
                var report = BalanceScenarioRunner.Run(level, BalanceScenarioRunner.Baseline(Settings), _config, null);
                if (!report.MedianArrivalPower.TryGetValue(kv[0], out int arrival)) continue;
                var node = level.FindNode(kv[0]);
                var enemies = node.Entities.Where(e => e.IsEnemy && !e.Locked).ToList();
                BalanceSuggester.Split(enemies, (int)System.Math.Round(double.Parse(kv[1], System.Globalization.CultureInfo.InvariantCulture) * arrival));
                foreach (var e in enemies) e.Value = BalanceSuggester.PrettyAtLeast(e.Value, 1, _config);
            }

            for (int pass = 0; pass < 3; pass++)
            {
                var report = BalanceScenarioRunner.Run(level, BalanceScenarioRunner.Baseline(Settings), _config, null);
                if (BalanceProgression.Constrain(level, report, _config, Settings.difficulty).Count == 0
                    && BalanceProgression.Validate(level, BalanceScenarioRunner.Run(level, BalanceScenarioRunner.Baseline(Settings), _config, null), _config, Settings.difficulty).Count == 0)
                    break;
            }

            var edits = new List<string>();
            foreach (var node in level.AllNodes)
            {
                var now = node.Entities.Where(e => e.IsNumeric).ToList();
                var old = original.FindNode(node.Key).Entities.Where(e => e.IsNumeric).ToList();
                for (int k = 0; k < now.Count; k++)
                    if (now[k].Value != old[k].Value)
                        edits.Add($"{node.Key}#{k}={now[k].Value}");
            }

            edits.AddRange(steps.Split(';').Select(x => x.Trim()).Where(x => x.Contains("!")));
            string joined = string.Join(";", edits);
            Check(rootPath, joined, outPath);
            File.AppendAllText(outPath, System.Environment.NewLine + "EDITS: " + joined + System.Environment.NewLine);
            return "done";
        }

        public static string Dump(string rootPath, string edits, string outPath)
        {
            var level = Load(rootPath).Clone();
            Edit(level, edits);
            var sb = new StringBuilder();
            foreach (var phase in level.Phases)
            {
                sb.AppendLine($"=== P{phase.Index + 1} {phase.LevelType} start {phase.StartNodeId}");
                foreach (var n in phase.Nodes.Values.OrderBy(n => n.Id.Length).ThenBy(n => n.Id))
                    sb.AppendLine($"  {n.Id} [{string.Join(",", n.Neighbors)}]{(n.FogTriggerIds.Count > 0 ? " fog" + string.Join("/", n.FogTriggerIds) + (n.FogPermanent ? "P" : "") : "")}: " + string.Join(" + ", n.Entities.Select(e =>
                        $"{e.Kind}{(e.Kind == BalanceEntityKind.Item ? "/" + e.ItemType : "")} {e.Value}{(e.IsRv ? " RV" : "")}{(e.RvAllowOp ? "(OP)" : "")}{(e.Locked ? "(L)" : "")}{(e.LeverTriggerId >= 0 ? " lever" + e.LeverTriggerId : "")}{(e.RequiredTriggerIds.Count > 0 ? " req" + string.Join("/", e.RequiredTriggerIds) : "")}{(e.TeleportPairId >= 0 ? " tp" + e.TeleportPairId : "")}{(e.Rewards.Count > 0 ? " rewards " + string.Join("/", e.Rewards.Select(w => w.rewardType + ":" + w.powerMode + ":" + w.value)) : "")}{(e.AmbushPower > 0 ? " ambush" + e.AmbushPower : "")}{(e.RangedDamage >= 0 ? " ranged" + e.RangedDamage + "/r" + e.RangedRadius : "")}{(e.IsBombTrap || e.BombRadius > 0 ? " bomb r" + e.BombRadius : "")}{(e.IsWeapon ? " weapon" : "")}")));
            }
            var r = BalanceScenarioRunner.Run(level, BalanceScenarioRunner.Baseline(Settings), _config, null);
            foreach (var ex in r.Examples.Take(3))
                sb.AppendLine($"EX {ex.Won} {ex.Reason} end {string.Join("/", ex.PhaseEndPower)}: " + string.Join(" > ", ex.Trace.Select(t => t.NodeKey + "(" + t.Before + "->" + t.After + ")")));
            File.WriteAllText(outPath, sb.ToString());
            return "done";
        }

        // TẠM: ghi "p:Node_x!amb=V" / "p:Node_x!rwK=V" vào override Reward Room của spawn (copy nội dung SO gốc nếu chưa override).
        public static string ApplyRooms(string rootPath, string edits)
        {
            var root = AssetDatabase.LoadAssetAtPath<LevelConfigSO>(rootPath);
            var phases = new PhaseRunState(root).Phases;
            var log = new StringBuilder();
            foreach (var part in edits.Split(';').Where(x => x.Contains("!")))
            {
                var kv = part.Split('=');
                int value = int.Parse(kv[1]);
                string nodeKey = kv[0].Split('!')[0], what = kv[0].Split('!')[1];
                var cfg = phases[int.Parse(nodeKey.Split(':')[0])];
                if (what == "type")
                {
                    Undo.RecordObject(cfg, "ZZ ApplyRooms");
                    foreach (var ie in cfg.spawnConfigs.First(c => c.nodeId == nodeKey.Split(':')[1]).entities.Where(e => e.data is ItemDataSO))
                    {
                        ie.useItemTypeOverride = true;
                        ie.itemTypeOverride = (HeroTower.Shared.ItemType)value;
                    }

                    EditorUtility.SetDirty(cfg);
                    log.Append(cfg.name + " " + part + "; ");
                    continue;
                }

                if (what == "rng")
                {
                    Undo.RecordObject(cfg, "ZZ ApplyRooms");
                    foreach (var re in cfg.spawnConfigs.First(c => c.nodeId == nodeKey.Split(':')[1]).entities.Where(e => e.data is RangeEnemyDataSO)) re.rangeAttackDamageOverride = value;
                    EditorUtility.SetDirty(cfg);
                    log.Append(cfg.name + " " + part + "; ");
                    continue;
                }

                var entry = cfg.spawnConfigs.First(c => c.nodeId == nodeKey.Split(':')[1]).entities.First(e => e.data is RewardRoomDataSO);
                var room = (RewardRoomDataSO)entry.data;
                Undo.RecordObject(cfg, "ZZ ApplyRooms");
                if (!entry.overrideRewardRoomContent)
                {
                    entry.overrideRewardRoomContent = true;
                    entry.rewardRoomContentModeOverride = room.contentMode;
                    entry.rewardRoomMysteryOverride = room.mystery;
                    entry.rewardRoomRewardsOverride = room.rewards.Select(r => new RewardRoomRewardEntry { rewardType = r.rewardType, itemData = r.itemData, powerMode = r.powerMode, value = r.value }).ToList();
                    entry.rewardRoomAmbushEnemyDataOverride = room.ambushEnemyData;
                    entry.rewardRoomAmbushPowerOverride = room.ambushPowerOverride;
                    entry.rewardRoomAmbushSpawnOffsetOverride = room.ambushSpawnOffset;
                }

                if (what == "amb") entry.rewardRoomAmbushPowerOverride = value;
                else if (what.StartsWith("rwm")) entry.rewardRoomRewardsOverride[int.Parse(what.Substring(3))].powerMode = (RewardRoomPowerMode)value;
                else entry.rewardRoomRewardsOverride[int.Parse(what.Substring(2))].value = value;
                EditorUtility.SetDirty(cfg);
                log.Append(cfg.name + " " + part + "; ");
            }

            AssetDatabase.SaveAssets();
            return log.ToString();
        }
    }
}
