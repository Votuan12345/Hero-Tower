using System;
using System.Collections.Generic;
using System.Linq;
using HeroTower.Editor.PowerBalancer;
using NUnit.Framework;
using UnityEngine;
using static HeroTower.Tests.PowerBalancer.BalanceTestLevels;

namespace HeroTower.Tests.PowerBalancer
{
    public class BalanceScenarioTests
    {
        private BalanceConfigSO _config;

        [SetUp]
        public void SetUp() => _config = BalanceConfigSO.CreateDefault();

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_config);

        // Lượt thắng đi theo đường phase i: s > paths[i] > end.
        private static BalanceRunResult Win(params string[] paths)
        {
            var result = new BalanceRunResult { Won = true, FinalPower = 100 };
            for (int p = 0; p < paths.Length; p++)
                result.Signature.SetPath(p, new[] { "s", paths[p], "end" });
            return result;
        }

        private static BalanceScenario Scenario(string label = "test") =>
            new() { Label = label, Runs = 1, Seed = 1, Options = new BalanceRunOptions { Policy = BalancePolicy.Sensible, TraverseCleared = true } };

        // Report giả: n hướng chính khác nhau, mỗi hướng 10 lượt thắng; thêm lượt thua để đạt winRate.
        private BalanceScenarioReport Report(int routes, double winRate = 1.0, string prefix = "r", params string[] relics)
        {
            var results = new List<BalanceRunResult>();
            for (int r = 0; r < routes; r++)
            {
                for (int i = 0; i < 10; i++)
                {
                    var win = Win(prefix + r);
                    foreach (var relic in relics)
                        win.Signature.AddRelic(relic);
                    results.Add(win);
                }
            }

            int wins = results.Count;
            int attempts = winRate <= 0 ? Math.Max(1, wins) : (int)Math.Round(wins / winRate);
            for (int i = wins; i < attempts; i++)
                results.Add(new BalanceRunResult { Won = false, Reason = "lose" });

            return BalanceScenarioRunner.Summarize(Scenario(), results, _config);
        }

        // Spec 2026-10-20 §8: báo cáo theo node cần khoảng Power lúc tới, không chỉ trung vị.
        [Test]
        public void Report_ArrivalMinMax_SpanRuns()
        {
            var results = new[] { 100, 150, 120 }
                .Select(p => new BalanceRunResult { ArrivalPower = { ["0:x"] = p } })
                .ToList();

            var report = BalanceScenarioRunner.Summarize(Scenario(), results, _config);

            Assert.AreEqual(100, report.MinArrivalPower["0:x"]);
            Assert.AreEqual(150, report.MaxArrivalPower["0:x"]);
            Assert.AreEqual(120, report.MedianArrivalPower["0:x"]);
        }

        [Test]
        public void Routes_BelowMinShare_AreMinor()
        {
            var results = Enumerable.Range(0, 99).Select(_ => Win("a")).ToList();
            results.Add(Win("b"));

            var report = BalanceScenarioRunner.Summarize(Scenario(), results, _config);

            Assert.AreEqual(1, report.MainRoutes.Count);
            Assert.AreEqual(1, report.MinorRoutes.Count);
            Assert.AreEqual(0.99, report.MainRoutes[0].Share, 1e-9);
            Assert.AreEqual(100, report.Wins);
        }

        // Hướng chính đếm theo từng phase: 2 đường P1 × 2 đường P2 = 4 tổ hợp nhưng mỗi phase chỉ 2 hướng.
        [Test]
        public void Summarize_PhaseRoutes_CountedPerPhase()
        {
            var results = new List<BalanceRunResult>();
            foreach (var a in new[] { "a1", "a2" })
            foreach (var b in new[] { "b1", "b2" })
                results.AddRange(Enumerable.Range(0, 10).Select(_ => Win(a, b)));

            var report = BalanceScenarioRunner.Summarize(Scenario(), results, _config);

            Assert.AreEqual(4, report.MainRoutes.Count);
            Assert.AreEqual(2, report.PhaseMainRoutes.Count);
            Assert.AreEqual(2, report.PhaseMainRoutes[0].Count);
            Assert.AreEqual(2, report.PhaseMainRoutes[1].Count);
            Assert.IsTrue(report.PhaseMainRoutes[0].Any(r => r.KeyWithoutRelics == "s>a1>end"));
        }

        private BalanceScenarioReport PhaseReport(params int[] routesPerPhase)
        {
            var results = new List<BalanceRunResult>();
            int combos = routesPerPhase.Max();
            for (int r = 0; r < combos; r++)
                results.AddRange(Enumerable.Range(0, 10).Select(_ => Win(routesPerPhase.Select((n, p) => $"p{p}r{r % n}").ToArray())));
            return BalanceScenarioRunner.Summarize(Scenario(), results, _config);
        }

        [Test]
        public void Evaluate_MultiPhase_EachPhaseNeedsTarget()
        {
            var noRelic = Array.Empty<BalanceScenarioReport>();

            var ok = BalanceDifficultyEvaluator.Evaluate(BalanceDifficulty.Normal, _config, PhaseReport(3, 5, 4), noRelic, true, false);
            var phaseShort = BalanceDifficultyEvaluator.Evaluate(BalanceDifficulty.Normal, _config, PhaseReport(4, 1, 4), noRelic, true, false);

            Assert.IsTrue(ok.Passed, string.Join("; ", ok.Notes));
            CollectionAssert.AreEqual(new[] { 3, 5, 4 }, ok.PhaseRoutes);
            Assert.IsFalse(phaseShort.Passed);
            Assert.AreEqual(-1, phaseShort.Direction);
            Assert.AreEqual(1, phaseShort.BaselineRoutes);
            Assert.IsTrue(phaseShort.Notes.Any(n => n.Contains("P2 1")), string.Join("; ", phaseShort.Notes));
        }

        // Độ khó riêng của phase quyết định mục tiêu số hướng của phase đó.
        [Test]
        public void Evaluate_PhaseDifficulty_UsesPhaseTargets()
        {
            var noRelic = Array.Empty<BalanceScenarioReport>();
            var hard = _config.Get(BalanceDifficulty.Hard);
            int hardMax = hard.multiPhaseRoutesMax;
            var report = PhaseReport(3, hardMax + 1);

            var levelNormal = BalanceDifficultyEvaluator.Evaluate(BalanceDifficulty.Normal, _config, report, noRelic, true, false);
            var phase2Hard = BalanceDifficultyEvaluator.Evaluate(BalanceDifficulty.Normal, _config, report, noRelic, true, false,
                new BalanceDifficulty?[] { null, BalanceDifficulty.Hard });

            Assume.That(hardMax + 1 <= _config.Get(BalanceDifficulty.Normal).multiPhaseRoutesMax);
            Assert.IsTrue(levelNormal.Passed, string.Join("; ", levelNormal.Notes));
            Assert.IsFalse(phase2Hard.Passed);
            Assert.AreEqual(1, phase2Hard.Direction);
        }

        [Test]
        public void Summarize_PercentilesAndPhaseEndPower()
        {
            var results = new List<BalanceRunResult>();
            for (int i = 1; i <= 10; i++)
            {
                var result = Win("a");
                result.FinalPower = i * 10;
                result.PhaseEndPower.Add(i);
                results.Add(result);
            }

            var report = BalanceScenarioRunner.Summarize(Scenario(), results, _config);

            Assert.AreEqual(10, report.P10);
            Assert.AreEqual(50, report.P50);
            Assert.AreEqual(90, report.P90);
            Assert.AreEqual(5.5, report.PhaseEndPowerMean[0], 1e-9);
            Assert.AreEqual(10, report.PhaseCompletions[0]);
        }

        // Power cuối chỉ tính lượt thắng: lượt thua (Power 0 / dở dang) không kéo P10 xuống.
        [Test]
        public void Summarize_Percentiles_WinsOnly()
        {
            var results = new List<BalanceRunResult>();
            for (int i = 1; i <= 5; i++)
            {
                var result = Win("a");
                result.FinalPower = 100 + i;
                results.Add(result);
            }

            for (int i = 0; i < 5; i++)
                results.Add(new BalanceRunResult { Won = false, Reason = "lose", FinalPower = 0 });

            var report = BalanceScenarioRunner.Summarize(Scenario(), results, _config);

            Assert.AreEqual(101, report.P10);
            Assert.AreEqual(103, report.P50);
            Assert.AreEqual(104, report.P90);
        }

        [Test]
        public void Summarize_NoWins_PercentilesZero()
        {
            var results = new List<BalanceRunResult> { new() { Won = false, Reason = "lose", FinalPower = 50 } };

            var report = BalanceScenarioRunner.Summarize(Scenario(), results, _config);

            Assert.AreEqual(0, report.P50);
        }

        // Kịch bản relic giả: mỗi bộ relic quyết định 10 lượt thắng, cùng một đường (đường baseline đã có).
        private BalanceScenarioReport RelicReport(params string[] relicSets)
        {
            var results = new List<BalanceRunResult>();
            foreach (var set in relicSets)
            {
                for (int i = 0; i < 10; i++)
                {
                    var win = Win("r0");
                    foreach (var relic in set.Split('+'))
                        win.Signature.AddRelic(relic);
                    results.Add(win);
                }
            }

            return BalanceScenarioRunner.Summarize(Scenario(), results, _config);
        }

        // Spec B18 (sửa 2026-10-19): đi đường baseline đã có vẫn tính hướng nhờ relic; gom theo bộ relic quyết định.
        [Test]
        public void RelicContributed_GroupsByDecisiveRelic_EvenOnBaselinePath()
        {
            var relic = RelicReport("first", "boost", "first");

            var contributed = BalanceDifficultyEvaluator.RelicContributedRoutes(new[] { relic });

            Assert.AreEqual(2, contributed.Count);
            Assert.AreEqual(20, relic.RelicRoutes.Single(r => r.Key == "R[first]").Wins);
        }

        [Test]
        public void RelicContributed_NonDecisiveRelic_NotCounted()
        {
            var results = Enumerable.Range(0, 10).Select(_ => Win("r0")).ToList();
            foreach (var win in results)
            {
                win.Signature.AddRelic("first");
                win.Signature.AddRelic("noop");
                win.Signature.SetDecisive(new[] { "first" });
            }

            var summarized = BalanceScenarioRunner.Summarize(Scenario(), results, _config);

            CollectionAssert.AreEqual(new[] { "R[first]" }, summarized.RelicRoutes.Select(r => r.Key));
        }

        [Test]
        public void Evaluate_Easy_NeedsWinRateAndThreeRoutes()
        {
            var noRelic = Array.Empty<BalanceScenarioReport>();

            var fewRoutes = BalanceDifficultyEvaluator.Evaluate(BalanceDifficulty.Easy, _config, Report(2, 0.9), noRelic, false);
            var ok = BalanceDifficultyEvaluator.Evaluate(BalanceDifficulty.Easy, _config, Report(3, 0.9), noRelic, false);
            var lowWin = BalanceDifficultyEvaluator.Evaluate(BalanceDifficulty.Easy, _config, Report(5, 0.8), noRelic, false);

            Assert.IsFalse(fewRoutes.Passed);
            Assert.AreEqual(-1, fewRoutes.Direction);
            Assert.IsTrue(ok.Passed);
            Assert.AreEqual(0, ok.Direction);
            Assert.AreEqual(0d, ok.Distance);
            Assert.IsFalse(lowWin.Passed);
            Assert.AreEqual(-1, lowWin.Direction);
        }

        [Test]
        public void Evaluate_HardSinglePhase_OneToTwoRoutes()
        {
            var noRelic = Array.Empty<BalanceScenarioReport>();

            var tooMany = BalanceDifficultyEvaluator.Evaluate(BalanceDifficulty.Hard, _config, Report(3), noRelic, false);
            var none = BalanceDifficultyEvaluator.Evaluate(BalanceDifficulty.Hard, _config, Report(0, 0), noRelic, false);
            var ok = BalanceDifficultyEvaluator.Evaluate(BalanceDifficulty.Hard, _config, Report(2), noRelic, false);

            Assert.AreEqual(1, tooMany.Direction);
            Assert.AreEqual(-1, none.Direction);
            Assert.IsTrue(ok.Passed);
            Assert.AreEqual(2, ok.BaselineRoutes);
        }

        [Test]
        public void Evaluate_NormalMultiPhase_NeedsRelicRoutes()
        {
            var baseline = Report(3);
            var relic = RelicReport("first", "boost");
            var ok = BalanceDifficultyEvaluator.Evaluate(BalanceDifficulty.Normal, _config, baseline, new[] { relic }, true);

            var bigBaseline = Report(5);
            var noContribution = BalanceDifficultyEvaluator.Evaluate(BalanceDifficulty.Normal, _config, bigBaseline, new[] { Report(5) }, true);

            Assert.IsTrue(ok.Passed, string.Join("; ", ok.Notes));
            Assert.AreEqual(2, ok.RelicRoutes);
            Assert.IsFalse(noContribution.Passed);
            // Spec 2026-10-20 §10b + review: thiếu hướng nhờ relic không kéo hướng chỉnh (0) — tường relic xử lý.
            Assert.AreEqual(0, noContribution.Direction);
        }

        // Tắt "Tính relic": level ≥2 phase chỉ chấm tổng hướng chính, không chấm mục tiêu hướng nhờ relic.
        [Test]
        public void Evaluate_MultiPhase_RelicsOff_SkipsRelicTarget()
        {
            var score = BalanceDifficultyEvaluator.Evaluate(BalanceDifficulty.Normal, _config, Report(4),
                Array.Empty<BalanceScenarioReport>(), true, includeRelics: false);

            Assert.IsTrue(score.Passed, string.Join("; ", score.Notes));
            Assert.IsFalse(score.Notes.Any(n => n.StartsWith("Hướng nhờ relic")));
        }

        [Test]
        public void RelicScenarios_RelicsOff_Empty()
        {
            var level = MakeLevel(10, Phase(0), Phase(1));
            var settings = new BalanceSettings { includeRelics = false };

            Assert.IsTrue(level.IsMultiPhase);
            CollectionAssert.IsEmpty(BalanceScenarioRunner.RelicScenarios(level, settings, _config));
            CollectionAssert.IsNotEmpty(BalanceScenarioRunner.RelicScenarios(level, new BalanceSettings(), _config));
        }

        [Test]
        public void Evaluate_MultiPhase_BaselineZero_NotesRequiresRelic()
        {
            var score = BalanceDifficultyEvaluator.Evaluate(BalanceDifficulty.Normal, _config, Report(0, 0), new[] { Report(3, relics: "x") }, true);

            Assert.AreEqual(-1, score.Direction);
            Assert.IsTrue(score.Notes.Any(n => n.Contains("relic")));
        }

        private static BalanceLevel SinglePhaseLevel()
        {
            var phase = Phase();
            Add(phase, "e", Enemy(5));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "e", "end");
            return MakeLevel(10, phase);
        }

        [Test]
        public void Scenarios_SinglePhase_IgnoresRelicCap()
        {
            var scenario = Scenario();
            scenario.Runs = 5;
            scenario.Options.RelicCap = 3;

            var report = BalanceScenarioRunner.Run(SinglePhaseLevel(), scenario, _config, null);

            Assert.AreEqual(5, report.Attempts);
            Assert.AreEqual(0, report.Options.RelicCap);
            Assert.IsTrue(report.Limits.Any(l => l.Contains("≥2 phase")));
            CollectionAssert.IsEmpty(BalanceScenarioRunner.RelicScenarios(SinglePhaseLevel(), new BalanceSettings(), _config));
        }

        [Test]
        public void Run_Cancel_Throws_LevelUnchanged()
        {
            var level = SinglePhaseLevel();
            var scenario = Scenario();
            scenario.Runs = 100;

            Assert.Throws<OperationCanceledException>(() => BalanceScenarioRunner.Run(level, scenario, _config, _ => true));
            Assert.AreEqual(5, level.Phases[0].Nodes["e"].Entities[0].Value);
        }

        [Test]
        public void CompareRv_BaselineEachAndAll()
        {
            var phase = Phase();
            var rv1 = Buff(10);
            rv1.IsRv = true;
            var rv2 = Buff(20);
            rv2.IsRv = true;
            Add(phase, "a", rv1);
            Add(phase, "b", rv2);
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "a", "b", "end");

            var scenarios = BalanceScenarioRunner.CompareRv(MakeLevel(10, phase), new BalanceSettings());

            Assert.AreEqual(4, scenarios.Count);
            Assert.IsNull(scenarios[0].Options.OnlyRvKey);
            Assert.IsFalse(scenarios[0].Options.ClaimAllRv);
            CollectionAssert.AreEquivalent(new[] { "0:a", "0:b" }, scenarios.Skip(1).Take(2).Select(s => s.Options.OnlyRvKey));
            Assert.IsTrue(scenarios[3].Options.ClaimAllRv);
        }

        // Spec 2026-10-20 §10b: thiếu hướng nhờ relic do tường relic xử lý — không kéo Suggest về "dễ hơn".
        [Test]
        public void Evaluate_RelicShortOnly_DirectionNotEasier()
        {
            var report = PhaseReport(4, 4);

            var score = BalanceDifficultyEvaluator.Evaluate(BalanceDifficulty.Normal, _config, report, new[] { report }, true, true);

            Assert.IsFalse(score.Passed);
            // Review fix 1: chỉ thiếu relic → không kéo Suggest khó hơn hay dễ hơn (0), tường relic xử lý.
            Assert.AreEqual(0, score.Direction);
            Assert.AreEqual(0, score.Distance - score.RelicGap, 1e-9);
        }
    }
}
