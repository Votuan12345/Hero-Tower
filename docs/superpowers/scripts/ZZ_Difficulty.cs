// TẠM — chấm độ khó toàn bộ level qua Unity CLI, xoá sau khi dùng.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeroTower.Level;
using HeroTower.Relic;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor.PowerBalancer
{
    public static class ZZ_Difficulty
    {
        [Serializable] public class Count { public string key; public int n; public int win; }

        [Serializable]
        public class PhaseOut
        {
            public string name;
            public string levelType;
            public string ceilingNode;
            public string ceilingSource;
            public int ceilingValue;
            public int arrivalMin = -1;
            public int arrivalMedian = -1;
            public int reachSensible;
            public int clearSensible;
            public int clearRandom;
            public int nodes;
            public int enemies;
        }

        [Serializable]
        public class LevelOut
        {
            public int index;
            public string root;
            public int startPower;
            public int runs;
            public int winSensible;
            public int winRandom;
            public int winGreedy;
            public string error;
            public List<PhaseOut> phases = new();
            public List<Count> reasonsSensible = new();
            public List<Count> reasonsRandom = new();
            public List<Count> reasonsGreedy = new();
            public List<Count> forks = new();
            public List<Count> stuckAfter = new();
        }

        [Serializable] public class Output { public List<LevelOut> levels = new(); }

        public static string Run(string dbPath, int from, int to, int runs, string outPath)
        {
            var config = AssetDatabase.LoadAssetAtPath<BalanceConfigSO>("Assets/_Game/Data/Configs/PowerBalancer/BalanceConfig.asset");
            var relicDb = AssetDatabase.LoadAssetAtPath<RelicDatabaseSO>("Assets/_Game/Data/Configs/Relic/_RelicDatabase.asset");
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabaseSO>(dbPath);
            var output = new Output();
            var all = db.GetAll();

            for (int i = Math.Max(1, from); i <= Math.Min(to, all.Count); i++)
            {
                var root = all[i - 1];
                var lo = new LevelOut { index = i, root = root != null ? root.name : "?", runs = runs };
                output.levels.Add(lo);
                try
                {
                    var issues = new BalanceIssues();
                    var level = BalanceLevelReader.Read(root, relicDb, issues, false);
                    if (issues.Errors.Count > 0) { lo.error = string.Join(" | ", issues.Errors); continue; }
                    lo.startPower = level.StartPower;
                    Simulate(level, config, runs, lo);
                }
                catch (Exception e)
                {
                    lo.error = e.GetType().Name + ": " + e.Message;
                }
            }

            File.WriteAllText(outPath, JsonUtility.ToJson(output, true));
            return "done " + output.levels.Count;
        }

        private static void Simulate(BalanceLevel level, BalanceConfigSO config, int runs, LevelOut lo)
        {
            var ceilings = level.Phases.Select(BalanceProgression.Ceiling).ToList();
            var arrivals = level.Phases.Select(_ => new List<int>()).ToList();
            foreach (var (phase, ceiling) in level.Phases.Zip(ceilings, (p, c) => (p, c)))
            {
                lo.phases.Add(new PhaseOut
                {
                    name = phase.Config != null ? phase.Config.name : "P" + (phase.Index + 1),
                    levelType = phase.LevelType.ToString(),
                    ceilingNode = ceiling.NodeId ?? "",
                    ceilingSource = ceiling.Source.ToString(),
                    ceilingValue = ceiling.Value,
                    nodes = phase.Nodes.Count,
                    enemies = phase.Nodes.Values.Count(n => n.HasCombat)
                });
            }

            var reasonsS = new Dictionary<string, int>();
            var reasonsR = new Dictionary<string, int>();
            var reasonsG = new Dictionary<string, int>();
            var forks = new Dictionary<string, Count>();
            var stuck = new Dictionary<string, Count>();

            foreach (var policy in new[] { BalancePolicy.Sensible, BalancePolicy.Greedy, BalancePolicy.Random })
            {
                var rng = new System.Random(31);
                var options = new BalanceRunOptions { Policy = policy, TraverseCleared = true, Bomb = BalanceBombScenario.TakeHitAfterCombat };
                for (int r = 0; r < runs; r++)
                {
                    var result = BalanceRunSimulator.Run(level, options, config, rng);
                    int cleared = result.Won ? level.Phases.Count : result.PhaseEndPower.Count;
                    for (int p = 0; p < lo.phases.Count; p++)
                    {
                        if (p >= cleared) break;
                        if (policy == BalancePolicy.Sensible) lo.phases[p].clearSensible++;
                        else if (policy == BalancePolicy.Random) lo.phases[p].clearRandom++;
                    }

                    var reasons = policy == BalancePolicy.Sensible ? reasonsS : policy == BalancePolicy.Greedy ? reasonsG : reasonsR;
                    if (result.Won)
                    {
                        if (policy == BalancePolicy.Sensible) lo.winSensible++;
                        else if (policy == BalancePolicy.Greedy) lo.winGreedy++;
                        else lo.winRandom++;
                    }
                    else
                    {
                        reasons.TryGetValue(result.Reason ?? "", out int c);
                        reasons[result.Reason ?? ""] = c + 1;
                    }

                    if (policy == BalancePolicy.Sensible)
                    for (int p = 0; p < level.Phases.Count; p++)
                    {
                        var ceiling = ceilings[p];
                        if (string.IsNullOrEmpty(ceiling.NodeId)) continue;
                        if (result.Trace.Exists(t => t.NodeKey == p + ":" + ceiling.NodeId))
                        {
                            lo.phases[p].reachSensible++;
                            arrivals[p].Add(result.ArrivalPower[p + ":" + ceiling.NodeId]);
                        }
                    }

                    if (policy == BalancePolicy.Sensible)
                    foreach (var key in result.ForkChoices)
                    {
                        if (!forks.TryGetValue(key, out var f)) forks[key] = f = new Count { key = key };
                        f.n++;
                        if (result.Won) f.win++;
                    }

                    if (policy == BalancePolicy.Sensible && !result.Won && result.Reason == BalanceRunSimulator.ReasonStuck && result.Trace.Count > 0)
                    {
                        string last = result.Trace[^1].NodeKey;
                        if (!stuck.TryGetValue(last, out var s)) stuck[last] = s = new Count { key = last };
                        s.n++;
                    }
                }
            }

            for (int p = 0; p < arrivals.Count; p++)
            {
                if (arrivals[p].Count == 0) continue;
                arrivals[p].Sort();
                lo.phases[p].arrivalMin = arrivals[p][0];
                lo.phases[p].arrivalMedian = arrivals[p][arrivals[p].Count / 2];
            }

            lo.reasonsSensible = reasonsS.Select(x => new Count { key = x.Key, n = x.Value }).OrderByDescending(x => x.n).ToList();
            lo.reasonsRandom = reasonsR.Select(x => new Count { key = x.Key, n = x.Value }).OrderByDescending(x => x.n).ToList();
            lo.reasonsGreedy = reasonsG.Select(x => new Count { key = x.Key, n = x.Value }).OrderByDescending(x => x.n).ToList();
            lo.forks = forks.Values.OrderBy(x => x.key).ToList();
            lo.stuckAfter = stuck.Values.OrderByDescending(x => x.n).Take(8).ToList();
        }
    }
}
