using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HeroTower.Editor.LevelGenerator;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Editor.GraphToMap
{
    // Cú pháp: spec 2026-11-06-graph-to-map-design.md §4.
    public static class GraphSpecParser
    {
        private static readonly Dictionary<string, GenEntityKind> Kinds = new(StringComparer.OrdinalIgnoreCase)
        {
            ["start"] = GenEntityKind.None,
            ["enemy"] = GenEntityKind.Enemy,
            ["range"] = GenEntityKind.Range,
            ["bomber"] = GenEntityKind.Bomber,
            ["boss"] = GenEntityKind.Boss,
            ["buff"] = GenEntityKind.Buff,
            ["buffrv"] = GenEntityKind.BuffRv,
            ["trap"] = GenEntityKind.BombTrap,
            ["reward"] = GenEntityKind.RewardRoom,
            ["ambush"] = GenEntityKind.Ambush,
            ["endroom"] = GenEntityKind.EndRoom,
            ["princess"] = GenEntityKind.Princess,
        };

        private static readonly HashSet<string> Unsupported = new(StringComparer.OrdinalIgnoreCase) { "teleport", "lever", "door", "fog" };

        private static readonly HashSet<string> NoValueKinds = new(StringComparer.OrdinalIgnoreCase) { "start", "endroom", "princess" };

        public static ParseResult Parse(string text)
        {
            var result = new ParseResult { Spec = new GraphSpec() };
            var spec = result.Spec;
            var errors = result.Errors;
            bool hasLevel = false;
            string goalLine = null;
            int goalLineNo = 0;
            var rawEdges = new List<(string a, string b, int line)>();

            var lines = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                int lineNo = i + 1;
                string line = lines[i];
                int hash = line.IndexOf('#');
                if (hash >= 0) line = line.Substring(0, hash);
                var tokens = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (tokens.Length == 0) continue;

                string head = tokens[0].ToLowerInvariant();
                if (tokens.Length == 2 && head is "level" or "theme" or "start" or "floors" && TryInt(tokens[1], out int number))
                {
                    switch (head)
                    {
                        case "level": spec.Level = number; hasLevel = true; break;
                        case "theme":
                            if (number < 1 || number > 3) errors.Add($"dòng {lineNo}: theme phải từ 1 đến 3");
                            spec.Theme = number;
                            break;
                        case "start": spec.StartPower = number; break;
                        case "floors":
                            if (number < 2 || number > 4) errors.Add($"dòng {lineNo}: floors phải từ 2 đến 4");
                            spec.Floors = number;
                            break;
                    }

                    continue;
                }

                if (tokens.Length == 2 && head == "enemy" && Enum.TryParse(tokens[1], true, out EnemyTheme theme) && !TryInt(tokens[1], out _))
                {
                    spec.Enemy = theme;
                    continue;
                }

                if (tokens.Length == 2 && head == "goal")
                {
                    goalLine = tokens[1];
                    goalLineNo = lineNo;
                    continue;
                }

                if (tokens.All(t => t.Contains('-') && t.IndexOf('-') > 0 && t.IndexOf('-') < t.Length - 1) && !tokens.Any(t => Kinds.ContainsKey(t)))
                {
                    foreach (var t in tokens)
                    {
                        int dash = t.IndexOf('-');
                        rawEdges.Add((t.Substring(0, dash), t.Substring(dash + 1), lineNo));
                    }

                    continue;
                }

                ParseNode(tokens, lineNo, result);
            }

            if (!hasLevel) errors.Add("Thiếu dòng 'level N'");

            var labels = new HashSet<string>(spec.Nodes.Select(n => n.Label));
            var seen = new HashSet<(string, string)>();
            foreach (var (a, b, line) in rawEdges)
            {
                if (a == b) { errors.Add($"dòng {line}: cạnh {a}-{b} tự nối"); continue; }
                if (!labels.Contains(a)) { errors.Add($"dòng {line}: cạnh {a}-{b} tới id không có: {a}"); continue; }
                if (!labels.Contains(b)) { errors.Add($"dòng {line}: cạnh {a}-{b} tới id không có: {b}"); continue; }
                var key = string.CompareOrdinal(a, b) < 0 ? (a, b) : (b, a);
                if (!seen.Add(key)) { result.Warnings.Add($"dòng {line}: cạnh {a}-{b} bị lặp, đã gộp"); continue; }
                spec.Edges.Add((a, b));
            }

            var starts = spec.Nodes.Where(n => n.IsStart).ToList();
            if (starts.Count != 1) errors.Add($"Phải có đúng 1 Start, đang có {starts.Count}" + string.Concat(starts.Skip(1).Select(s => $" (dòng {s.Line})")));

            if (goalLine != null)
            {
                if (!labels.Contains(goalLine)) errors.Add($"dòng {goalLineNo}: đích '{goalLine}' không có trong danh sách node");
                else spec.GoalLabel = goalLine;
            }
            else
            {
                var goals = spec.Nodes.Where(n => n.IsGoalKind).ToList();
                if (goals.Count == 1) spec.GoalLabel = goals[0].Label;
                else errors.Add($"Phải có đúng 1 đích (boss / endroom / princess) hoặc dòng 'goal <id>', đang có {goals.Count}");
            }

            if (starts.Count == 1 && spec.Nodes.Count > 0)
            {
                var reached = new HashSet<string> { starts[0].Label };
                var queue = new Queue<string>(reached);
                while (queue.Count > 0)
                    foreach (var n in spec.Neighbors(queue.Dequeue()))
                        if (reached.Add(n)) queue.Enqueue(n);
                var lost = spec.Nodes.Where(n => !reached.Contains(n.Label)).Select(n => n.Label).ToList();
                if (lost.Count > 0) errors.Add("Sơ đồ không liên thông, không tới được từ Start: " + string.Join(", ", lost));
            }

            return result;
        }

        private static void ParseNode(string[] tokens, int lineNo, ParseResult result)
        {
            var spec = result.Spec;
            if (tokens.Length < 2) { result.Errors.Add($"dòng {lineNo}: không hiểu '{string.Join(" ", tokens)}'"); return; }

            string label = tokens[0], kindText = tokens[1];
            if (Unsupported.Contains(kindText)) { result.Errors.Add($"dòng {lineNo}: loại '{kindText}' chưa hỗ trợ"); return; }
            if (!Kinds.TryGetValue(kindText, out var kind)) { result.Errors.Add($"dòng {lineNo}: loại '{kindText}' không có"); return; }
            if (spec.Node(label) != null) { result.Errors.Add($"dòng {lineNo}: id '{label}' bị trùng"); return; }

            var node = new SpecNode { Label = label, Kind = kind, IsStart = kindText.Equals("start", StringComparison.OrdinalIgnoreCase), Line = lineNo };
            int k = 2;
            bool hasValue = false;
            if (k < tokens.Length && TryInt(tokens[k], out int value))
            {
                node.Value = Math.Abs(value);
                hasValue = true;
                k++;
            }

            for (; k < tokens.Length; k++)
            {
                string t = tokens[k];
                if (t == "!") node.Pinned = true;
                else if (t.StartsWith("floor=", StringComparison.OrdinalIgnoreCase) && TryInt(t.Substring(6), out int floor)) node.ForcedFloor = floor;
                else if (t.StartsWith("@"))
                {
                    string coord = t.Length > 1 ? t.Substring(1) : (k + 1 < tokens.Length ? tokens[++k] : "");
                    var parts = coord.Split(',');
                    if (parts.Length == 2 && float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
                                          && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y))
                        node.Diagram = new Vector2(x, y);
                    else result.Errors.Add($"dòng {lineNo}: toạ độ '{coord}' sai, cần dạng @ x,y");
                }
                else result.Errors.Add($"dòng {lineNo}: không hiểu '{t}'");
            }

            if (!hasValue && !NoValueKinds.Contains(kindText)) result.Errors.Add($"dòng {lineNo}: node '{label}' ({kindText}) thiếu số");
            spec.Nodes.Add(node);
        }

        private static bool TryInt(string s, out int value) =>
            int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }
}
