using System.Collections.Generic;
using System.Linq;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Relic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static HeroTower.Tests.PowerBalancer.BalanceTestLevels;

namespace HeroTower.Tests.PowerBalancer
{
    public class BalanceAnalysisTests
    {
        private readonly List<Object> _assets = new();
        private BalanceConfigSO _config;

        [SetUp]
        public void SetUp() => _config = BalanceConfigSO.CreateDefault();

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
            foreach (var asset in _assets)
            {
                if (asset != null)
                    Object.DestroyImmediate(asset);
            }

            _assets.Clear();
        }

        private T So<T>(string relicId) where T : RelicDataSO
        {
            var asset = ScriptableObject.CreateInstance<T>();
            asset.relicId = relicId;
            _assets.Add(asset);
            return asset;
        }

        private BalanceLevel BoostLevel()
        {
            var database = ScriptableObject.CreateInstance<RelicDatabaseSO>();
            _assets.Add(database);
            var serialized = new SerializedObject(database);
            serialized.FindProperty("maxEnergy").intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var first = Phase(0);
            Add(first, "e", Enemy(5));
            Add(first, "g", Of(BalanceEntityKind.Princess));
            Add(first, "exit", Of(BalanceEntityKind.PhaseDoor));
            Chain(first, "s", "e", "g", "exit");
            var second = Phase(1);
            Add(second, "g", Of(BalanceEntityKind.Princess));
            Chain(second, "s", "g");

            var level = MakeLevel(100, first, second);
            level.Database = database;
            level.Pool.AddRange(new RelicDataSO[] { So<PowerBoostRelicSO>("a"), So<PowerBoostRelicSO>("b"), So<PowerBoostRelicSO>("c") });
            return level;
        }

        private BalanceScenarioReport RelicReport(BalanceLevel level, int runs)
        {
            var scenario = new BalanceScenario
            {
                Label = "relic",
                Runs = runs,
                Seed = 2,
                Options = new BalanceRunOptions { Policy = BalancePolicy.Sensible, TraverseCleared = true, RelicCap = 3 }
            };
            return BalanceScenarioRunner.Run(level, scenario, _config, null);
        }

        private BalanceScenarioReport Baseline(BalanceLevel level) =>
            BalanceScenarioRunner.Run(level, BalanceScenarioRunner.Baseline(new BalanceSettings { runs = 20 }), _config, null);

        [Test]
        public void Analyze_PairedReplay_AttributesGainToRelic()
        {
            var level = BoostLevel();

            var impacts = BalanceRelicAnalyzer.Analyze(level, RelicReport(level, 20), Baseline(level), _config, null);

            Assert.IsNotEmpty(impacts);
            foreach (var impact in impacts.Where(i => i.Samples >= 5))
            {
                Assert.AreEqual(1.5, impact.MedianGain, 0.05, impact.RelicId);
                Assert.AreEqual(BalanceRelicTier.High, impact.Tier);
            }

            Assert.AreEqual(20, impacts.Sum(i => i.Samples));
        }

        [Test]
        public void Analyze_FewSamples_NoData()
        {
            var level = BoostLevel();

            var impacts = BalanceRelicAnalyzer.Analyze(level, RelicReport(level, 3), Baseline(level), _config, null);

            Assert.IsTrue(impacts.All(i => i.Tier == BalanceRelicTier.NoData));
        }

        [Test]
        public void TopCombos_GroupsByRelicSet()
        {
            var level = BoostLevel();

            var combos = BalanceRelicAnalyzer.TopCombos(RelicReport(level, 20), 5);

            Assert.AreEqual(20, combos.Sum(c => c.Wins));
            Assert.IsTrue(combos.All(c => c.MeanFinalPower > 200));
        }

        [Test]
        public void Replay_IllegalStep_EndsWithReason()
        {
            var phase = Phase();
            Add(phase, "e", Enemy(50));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "e", "end");
            var options = new BalanceRunOptions { Policy = BalancePolicy.Sensible, TraverseCleared = true, Replay = new[] { "0:end" } };

            var result = BalanceRunSimulator.Run(MakeLevel(100, phase), options, _config, new System.Random(1));

            Assert.IsFalse(result.Won);
            Assert.AreEqual(BalanceRunSimulator.ReasonReplay, result.Reason);
        }

        [Test]
        public void Replay_FollowsGivenOrder()
        {
            var phase = Phase();
            Add(phase, "a", Buff(1));
            Add(phase, "b", Buff(2));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "a", "end");
            Chain(phase, "s", "b");
            var options = new BalanceRunOptions { Policy = BalancePolicy.Sensible, TraverseCleared = true, Replay = new[] { "0:b", "0:a", "0:end" } };

            var result = BalanceRunSimulator.Run(MakeLevel(100, phase), options, _config, new System.Random(1));

            Assert.IsTrue(result.Won, result.Reason);
            CollectionAssert.AreEqual(new[] { "0:b", "0:a", "0:end" }, result.Trace.Select(t => t.NodeKey).ToArray());
        }

        private static BalanceAnalysis Analysis(BalanceScenarioReport baseline = null) =>
            new() { Baseline = baseline ?? new BalanceScenarioReport() };

        private List<BalanceWarning> Warnings(BalanceLevel level, BalanceAnalysis analysis) =>
            BalanceWarnings.Build(level, analysis, new BalanceSettings(), _config);

        [Test]
        public void Warnings_ImpossibleNode_BehindUnreachableLever()
        {
            var phase = Phase();
            var lever = Add(phase, "lever", Lever(1));
            lever.FogTriggerIds.Add(1);
            Add(phase, "door", Door(1));
            Add(phase, "x", Enemy(3));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "lever");
            Chain(phase, "s", "door", "x");
            Chain(phase, "s", "end");

            var warnings = Warnings(MakeLevel(10, phase), Analysis());

            Assert.IsTrue(warnings.Any(w => w.Type == BalanceWarningType.ImpossibleNode && w.NodeKey == "0:x"));
            Assert.IsFalse(warnings.Any(w => w.NodeKey == "0:end"));
        }

        [Test]
        public void Warnings_RequiresRelic()
        {
            var analysis = Analysis(new BalanceScenarioReport { Attempts = 10, Wins = 0 });
            analysis.RelicReports.Add(new BalanceScenarioReport { Attempts = 10, Wins = 4 });

            var warnings = Warnings(MakeLevel(10, Phase()), analysis);

            Assert.IsTrue(warnings.Any(w => w.Type == BalanceWarningType.RequiresRelic));
        }

        [Test]
        public void Warnings_DeadRoute_ForkWithoutWins()
        {
            var baseline = new BalanceScenarioReport { Attempts = 50, Wins = 25 };
            baseline.Forks["0:a"] = (25, 0);
            baseline.Forks["0:b"] = (25, 25);

            var warnings = Warnings(MakeLevel(10, Phase()), Analysis(baseline));

            Assert.AreEqual(1, warnings.Count(w => w.Type == BalanceWarningType.DeadRoute));
            Assert.IsTrue(warnings.Any(w => w.Type == BalanceWarningType.DeadRoute && w.NodeKey == "0:a"));
        }

        [Test]
        public void Warnings_RelicUseless_NoBomb()
        {
            var level = MakeLevel(10, Phase());
            var relic = So<BoomMasterRelicSO>("boom");
            relic.requiredMechanic = RelicMechanic.Bomb;
            level.Pool.Add(relic);

            var warnings = Warnings(level, Analysis());

            Assert.IsTrue(warnings.Any(w => w.Type == BalanceWarningType.RelicUseless && w.Message.Contains("boom")));
        }

        [Test]
        public void Warnings_BossRange_UsesPhaseDifficulty()
        {
            var phase = Phase(type: HeroTower.Shared.LevelType.Boss);
            phase.Difficulty = BalanceDifficulty.Easy;
            Add(phase, "boss", Boss(60));
            Chain(phase, "s", "boss");
            var baseline = new BalanceScenarioReport();
            baseline.MedianArrivalPower["0:boss"] = 100;

            var warnings = Warnings(MakeLevel(100, phase), Analysis(baseline));

            Assert.IsFalse(warnings.Any(w => w.Type is BalanceWarningType.BossTooEasy or BalanceWarningType.BossTooHard));
        }

        [Test]
        public void Warnings_BossTooEasy()
        {
            var phase = Phase(type: HeroTower.Shared.LevelType.Boss);
            Add(phase, "boss", Boss(10));
            Chain(phase, "s", "boss");
            var baseline = new BalanceScenarioReport();
            baseline.MedianArrivalPower["0:boss"] = 100;

            var warnings = Warnings(MakeLevel(100, phase), Analysis(baseline));

            Assert.IsTrue(warnings.Any(w => w.Type == BalanceWarningType.BossTooEasy && w.NodeKey == "0:boss"));
        }

        [Test]
        public void Warnings_RelicTooStrong_OffByDefault()
        {
            var analysis = Analysis(new BalanceScenarioReport { P90 = 100 });
            analysis.RelicReports.Add(new BalanceScenarioReport { P90 = 100000 });

            Assert.IsFalse(Warnings(MakeLevel(10, Phase()), analysis).Any(w => w.Type == BalanceWarningType.RelicTooStrong));

            _config.relicTooStrongFactor = 2f;
            Assert.IsTrue(Warnings(MakeLevel(10, Phase()), analysis).Any(w => w.Type == BalanceWarningType.RelicTooStrong));
        }
    }
}
