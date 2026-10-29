using System;
using System.Collections.Generic;
using HeroTower.Editor.PowerBalancer;
using UnityEngine;

namespace HeroTower.Editor.LevelGenerator
{
    public sealed class GenVariant
    {
        public int Seed;
        public GenMap Map;
        public GenAssets Assets;
        public GenScore Score;
        public GenKnobs Knobs;
        public bool Passed;
        public List<string> Reasons = new();
    }

    // Luồng sinh (spec §5): sơ đồ → cơ chế → vai trò → số → mô phỏng → chỉnh núm.
    public static class LevelGenerator
    {
        public static List<GenVariant> Generate(GenRequest request, LevelGeneratorConfigSO cfg)
        {
            var result = new List<GenVariant>();
            for (int i = 0; i < Mathf.Max(1, request.Variants); i++)
                result.Add(One(request, cfg, request.Seed + i));
            return result;
        }

        public static void Discard(IEnumerable<GenVariant> variants)
        {
            foreach (var v in variants)
                v?.Assets?.Destroy();
        }

        private static GenVariant One(GenRequest request, LevelGeneratorConfigSO cfg, int seed)
        {
            var v = new GenVariant { Seed = seed };
            // Mồi phải < Power vào và ≥ 1 → Power vào tối thiểu 2.
            if (request.StartPower < 2)
            {
                v.Reasons.Add("Start Power phải ≥ 2 (mồi phải nhỏ hơn Power vào).");
                return v;
            }

            var rng = new System.Random(seed);
            try
            {
                v.Map = GenGraphBuilder.Build(request, rng);
            }
            catch (InvalidOperationException e)
            {
                v.Reasons.Add(e.Message);
                return v;
            }

            GenMechanics.Place(v.Map, request, cfg, rng);
            if (v.Map.Failed)
            {
                v.Reasons.AddRange(v.Map.Failures);
                return v;
            }

            v.Assets = GenAssetFactory.Create(v.Map, request, cfg);
            var issues = new BalanceIssues();
            var level = GenAssetFactory.ToBalance(v.Assets, issues);
            if (issues.HasErrors)
            {
                v.Reasons.AddRange(issues.Errors);
                return v;
            }

            var baseKnobs = cfg.Knobs(request.Difficulty);
            var k = Copy(baseKnobs);
            v.Knobs = k;
            int powerIn = request.StartPower;
            GenRoles.Assign(v.Map, level.Phases[0]);

            List<string> unvisited;
            for (int t = 0; ; t++)
            {
                // Lượt mẫu luôn dùng cùng seed → cùng request + seed ra cùng số.
                unvisited = GenNumbers.Initial(v.Map, powerIn, k, new System.Random(seed * 7919 + 17));
                GenAssetFactory.WriteValues(v.Map, v.Assets, cfg, request.LevelNumber);
                for (int r = 0; r < cfg.maxNumberRounds; r++)
                {
                    v.Score = Evaluate(v, cfg, out issues);
                    bool changed = GenNumbers.Refine(v.Map, v.Score, powerIn, k);
                    GenAssetFactory.WriteValues(v.Map, v.Assets, cfg, request.LevelNumber);
                    if (!changed) break;
                }

                v.Score = Evaluate(v, cfg, out issues);
                if (InBand(v.Score, k) || t >= cfg.maxTuneRounds) break;

                // Dễ quá (điểm thấp) → chặt cổng, giảm độ dư, nhiều enemy bậc thang hơn; khó quá hoặc baseline thua → ngược lại.
                bool tooEasy = v.Score.WinSensible >= 1f && v.Score.Score < k.scoreBand.x;
                float dir = tooEasy ? 1f : -1f;
                k.gate = Mathf.Clamp(k.gate + 0.03f * dir, 0.5f, 0.99f);
                k.margin = Mathf.Clamp(k.margin - 0.02f * dir, 1.005f, 1.4f);
                k.aboveEntryRatio = Mathf.Clamp(k.aboveEntryRatio + 0.05f * dir, 0.2f, 1f);
            }

            if (issues.HasErrors) v.Reasons.AddRange(issues.Errors);
            if (unvisited.Count > 0) v.Reasons.Add("Node không tới được trong lượt mẫu: " + string.Join(", ", unvisited));
            if (v.Score.WinSensible < 1f) v.Reasons.Add($"Baseline thắng {v.Score.WinSensible:P0}");
            if (v.Score.Score < k.scoreBand.x || v.Score.Score > k.scoreBand.y)
                v.Reasons.Add($"Điểm {v.Score.Score} ngoài {k.scoreBand.x:0}–{k.scoreBand.y:0}");
            v.Passed = v.Reasons.Count == 0;
            return v;
        }

        private static GenScore Evaluate(GenVariant v, LevelGeneratorConfigSO cfg, out BalanceIssues issues)
        {
            issues = new BalanceIssues();
            var level = GenAssetFactory.ToBalance(v.Assets, issues);
            return GenScorer.Evaluate(level, cfg.balanceConfig, cfg.simRuns);
        }

        private static bool InBand(GenScore s, GenKnobs k) =>
            s.WinSensible >= 1f && s.Score >= k.scoreBand.x && s.Score <= k.scoreBand.y;

        private static GenKnobs Copy(GenKnobs k) => new()
        {
            gate = k.gate, margin = k.margin, aboveEntryRatio = k.aboveEntryRatio, buff = k.buff, trap = k.trap, scoreBand = k.scoreBand
        };
    }
}
