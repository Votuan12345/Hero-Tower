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

        private static BalanceRunResult Win(params string[] kills)
        {
            var result = new BalanceRunResult { Won = true, FinalPower = 100 };
            foreach (var kill in kills)
                result.Signature.AddKill(0, kill);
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

        [Test]
        public void RelicContributed_ExcludesRoutesAlreadyInBaseline()
        {
            var baseline = Report(2);
            var relic = Report(3, relics: "first");

            var contributed = BalanceDifficultyEvaluator.RelicContributedRoutes(baseline, new[] { relic });

            Assert.AreEqual(1, contributed.Count);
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
            var relic = Report(5, relics: "first");
            var ok = BalanceDifficultyEvaluator.Evaluate(BalanceDifficulty.Normal, _config, baseline, new[] { relic }, true);

            var bigBaseline = Report(5);
            var noContribution = BalanceDifficultyEvaluator.Evaluate(BalanceDifficulty.Normal, _config, bigBaseline, new[] { Report(5, relics: "first") }, true);

            Assert.IsTrue(ok.Passed, string.Join("; ", ok.Notes));
            Assert.AreEqual(2, ok.RelicRoutes);
            Assert.IsFalse(noContribution.Passed);
            Assert.AreEqual(-1, noContribution.Direction);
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
    }
}
