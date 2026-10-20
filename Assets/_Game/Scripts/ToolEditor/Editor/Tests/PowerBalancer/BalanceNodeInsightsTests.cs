using System.Linq;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Shared;
using NUnit.Framework;
using static HeroTower.Tests.PowerBalancer.BalanceTestLevels;

namespace HeroTower.Tests.PowerBalancer
{
    // Spec 2026-10-20 §8: báo cáo theo node trong bảng Node (phương án A).
    public class BalanceNodeInsightsTests
    {
        private BalanceConfigSO _config;
        private BalanceSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _config = BalanceConfigSO.CreateDefault();
            _settings = new BalanceSettings { runs = 50, seed = 1, difficulty = BalanceDifficulty.Normal, includeRelics = false };
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_config);

        // P1: s - b(Boss 2222) - door. P2: s - a(Enemy) - g(Boss 7000, dưới bossRatioMax — không phải tường).
        private static BalanceLevel TwoPhases(int opening)
        {
            var p1 = Phase(0, LevelType.Boss);
            Add(p1, "b", Boss(2222));
            Add(p1, "door", Of(BalanceEntityKind.PhaseDoor));
            Chain(p1, "s", "b", "door");

            var p2 = Phase(1, LevelType.Boss);
            Add(p2, "a", Enemy(opening));
            Add(p2, "g", Boss(7000));
            Chain(p2, "s", "a", "g");
            return MakeLevel(3000, p1, p2);
        }

        private BalanceAnalysis Analyze(BalanceLevel level) =>
            new() { Baseline = BalanceScenarioRunner.Run(level, BalanceScenarioRunner.Baseline(_settings), _config, null) };

        [Test]
        public void Insights_AnchorAndCeilingLabeled()
        {
            var level = TwoPhases(3000);

            var insights = BalanceNodeInsights.Build(level, Analyze(level), _settings, _config);

            Assert.AreEqual(BalanceNodeStatus.Anchor, insights["0:b"].Status);
            Assert.AreEqual(BalanceNodeStatus.Ceiling, insights["1:g"].Status);
            Assert.AreEqual(3000, insights["0:b"].ArrivalMedian);
        }

        [Test]
        public void Insights_OpeningBelowAnchor_WarnsAndReasonNamesAnchor()
        {
            var level = TwoPhases(50);

            var insight = BalanceNodeInsights.Build(level, Analyze(level), _settings, _config)["1:a"];

            Assert.IsTrue(insight.Warnings.Any(w => w.Type == BalanceWarningType.BelowAnchor));
            Assert.IsTrue(insight.Reasons.Any(r => r.Contains("2,222")), string.Join("; ", insight.Reasons));
        }

        // Review minor: "một phần lượt tới không đánh nổi" có loại riêng, không dùng chung PaceSpike.
        [Test]
        public void Insights_OpeningAboveWeakestArrival_OwnWarningType()
        {
            var level = TwoPhases(6000);

            var insight = BalanceNodeInsights.Build(level, Analyze(level), _settings, _config)["1:a"];

            Assert.IsTrue(insight.Warnings.Any(w => w.Type == BalanceWarningType.PartlyUnbeatable), string.Join("; ", insight.Warnings.Select(w => w.Message)));
            Assert.IsFalse(insight.Warnings.Any(w => w.Type == BalanceWarningType.PaceSpike && w.Message.Contains("một phần")));
        }

        // Phase cuối không có PhaseDoor (đích Princess): không có mốc; trần = enemy bắt buộc mạnh nhất.
        [Test]
        public void Insights_LastPhaseWithoutPhaseDoor_NoAnchorCeilingFromMandatory()
        {
            var p1 = Phase(0, LevelType.Boss);
            Add(p1, "b", Boss(2222));
            Add(p1, "door", Of(BalanceEntityKind.PhaseDoor));
            Chain(p1, "s", "b", "door");

            var p2 = Phase(1);
            Add(p2, "a", Enemy(3000));
            Add(p2, "m", Enemy(4000));
            Add(p2, "p", Of(BalanceEntityKind.Princess));
            Chain(p2, "s", "a", "m", "p");
            var level = MakeLevel(3000, p1, p2);

            var insights = BalanceNodeInsights.Build(level, Analyze(level), _settings, _config);

            Assert.AreEqual(BalanceNodeStatus.Ceiling, insights["1:m"].Status);
            Assert.IsFalse(insights.Where(i => i.Key.StartsWith("1:")).Any(i => i.Value.Status == BalanceNodeStatus.Anchor));
            Assert.AreEqual(BalanceNodeStatus.Anchor, insights["0:b"].Status);
        }

        [Test]
        public void Insights_PaceDropAlongMainRoute()
        {
            var phase = Phase(type: LevelType.Boss);
            Add(phase, "a", Enemy(400));
            Add(phase, "b", Enemy(100));
            Add(phase, "g", Boss(1400));
            Chain(phase, "s", "a", "b", "g");
            var level = MakeLevel(1000, phase);

            var insights = BalanceNodeInsights.Build(level, Analyze(level), _settings, _config);

            Assert.IsTrue(insights["0:b"].Warnings.Any(w => w.Type == BalanceWarningType.PaceDrop));
            Assert.IsFalse(insights["0:a"].Warnings.Any(w => w.Type == BalanceWarningType.PaceDrop));
        }

        [Test]
        public void Insights_UnreachedNode_Unverified()
        {
            var phase = Phase(type: LevelType.Boss);
            Add(phase, "a", Enemy(5000));
            Add(phase, "b", Enemy(10));
            Add(phase, "g", Boss(9000));
            Chain(phase, "s", "a", "b", "g");
            var level = MakeLevel(100, phase);

            var insight = BalanceNodeInsights.Build(level, Analyze(level), _settings, _config)["0:b"];

            Assert.AreEqual(BalanceNodeStatus.Unverified, insight.Status);
            Assert.IsNull(insight.ArrivalMedian);
        }

        [Test]
        public void Insights_DoesNotMutateDraft()
        {
            var level = TwoPhases(50);

            BalanceNodeInsights.Build(level, Analyze(level), _settings, _config);

            Assert.AreEqual(50, level.Phases[1].Nodes["a"].TotalEnemyPower);
        }

        [Test]
        public void Warnings_Build_IncludesProgressionTypes()
        {
            var level = TwoPhases(50);

            var warnings = BalanceWarnings.Build(level, Analyze(level), _settings, _config);

            Assert.IsTrue(warnings.Any(w => w.Type == BalanceWarningType.BelowAnchor && w.NodeKey == "1:a"));
        }
    }
}
