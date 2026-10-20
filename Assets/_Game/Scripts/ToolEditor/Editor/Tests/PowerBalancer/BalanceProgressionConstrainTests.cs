using System.Collections.Generic;
using System.Linq;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Shared;
using NUnit.Framework;
using static HeroTower.Tests.PowerBalancer.BalanceTestLevels;

namespace HeroTower.Tests.PowerBalancer
{
    // Spec 2026-10-20 §4–§5: sàn / trần kẹp số enemy sau khi đặt theo tỉ lệ.
    public class BalanceProgressionConstrainTests
    {
        private BalanceConfigSO _config;
        private BalanceSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _config = BalanceConfigSO.CreateDefault();
            _settings = new BalanceSettings { runs = 50, seed = 1, difficulty = BalanceDifficulty.Normal };
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_config);

        private List<BalanceConflict> Constrain(BalanceLevel level, Dictionary<string, BalanceNodeBounds> bounds = null)
        {
            var baseline = BalanceScenarioRunner.Run(level, BalanceScenarioRunner.Baseline(_settings), _config, null);
            return BalanceProgression.Constrain(level, baseline, _config, _settings.difficulty, bounds);
        }

        // P1: s - b(Boss 2222) - door. P2: s - <p2 nodes> - g(Boss 9000).
        private static BalanceLevel TwoPhases(int start, params BalanceEntity[] opening)
        {
            var p1 = Phase(0, LevelType.Boss);
            Add(p1, "b", Boss(2222));
            Add(p1, "door", Of(BalanceEntityKind.PhaseDoor));
            Chain(p1, "s", "b", "door");

            var p2 = Phase(1, LevelType.Boss);
            Add(p2, "a", opening);
            Add(p2, "g", Boss(9000));
            Chain(p2, "s", "a", "g");
            return MakeLevel(start, p1, p2);
        }

        private static BalanceLevel Line(int start, params (string id, BalanceEntity[] entities)[] nodes)
        {
            var phase = Phase(type: LevelType.Boss);
            foreach (var (id, entities) in nodes)
                Add(phase, id, entities);
            Chain(phase, new[] { "s" }.Concat(nodes.Select(n => n.id)).ToArray());
            return MakeLevel(start, phase);
        }

        private static int Total(BalanceLevel level, int phase, string node) => level.Phases[phase].Nodes[node].TotalEnemyPower;

        [Test]
        public void Constrain_OpeningBelowAnchor_RaisedAboveAnchor()
        {
            var level = TwoPhases(3000, Enemy(50));

            Constrain(level);

            int value = Total(level, 1, "a");
            Assert.Greater(value, 2222);
            Assert.AreEqual(0, value % 10);
        }

        [Test]
        public void Constrain_AboveCeiling_Lowered()
        {
            var level = Line(1000, ("a", new[] { Enemy(900) }), ("g", new[] { Boss(500) }));

            Constrain(level);

            Assert.LessOrEqual(Total(level, 0, "a"), 490);
        }

        [Test]
        public void Constrain_PaceDrop_Raised()
        {
            var level = Line(1000, ("a", new[] { Enemy(400) }), ("b", new[] { Enemy(100) }), ("g", new[] { Boss(5000) }));

            Constrain(level);

            Assert.GreaterOrEqual(Total(level, 0, "b"), 320);
        }

        // Normal: (0.8 + 0.2) × Power lúc tới, và luôn < Power lúc tới (combat cần Power > enemy).
        [Test]
        public void Constrain_Spike_Lowered()
        {
            var level = Line(1000, ("a", new[] { Enemy(1500) }), ("g", new[] { Boss(5000) }));

            Constrain(level);

            Assert.Less(Total(level, 0, "a"), 1000);
        }

        [Test]
        public void Constrain_Locked_ReportsConflict()
        {
            var level = TwoPhases(3000, Enemy(50));
            level.Phases[1].Nodes["a"].Entities[0].Locked = true;

            var conflicts = Constrain(level);

            Assert.AreEqual(50, Total(level, 1, "a"));
            Assert.IsTrue(conflicts.Any(c => c.Constraint == BalanceConstraint.Continuity && c.NodeKey == "1:a"));
        }

        [Test]
        public void Constrain_FloorAboveCap_UsesCapAndNotes()
        {
            var a = Enemy(1200);
            a.Locked = true;
            var level = Line(3000, ("a", new[] { a }), ("b", new[] { Enemy(100) }), ("g", new[] { Boss(950) }));

            var conflicts = Constrain(level);

            Assert.AreEqual(1200, Total(level, 0, "a"));
            Assert.AreEqual(940, Total(level, 0, "b"));
            Assert.IsTrue(conflicts.Any(c => c.Constraint == BalanceConstraint.Pace && c.NodeKey == "0:b"));
            Assert.IsTrue(conflicts.Any(c => c.Constraint == BalanceConstraint.Ceiling && c.NodeKey == "0:a"));
        }

        [Test]
        public void Constrain_MultiEnemyNode_KeepsLockedPart()
        {
            var locked = Enemy(30);
            locked.Locked = true;
            var level = TwoPhases(3000, locked, Enemy(20));

            Constrain(level);

            Assert.AreEqual(30, level.Phases[1].Nodes["a"].Entities[0].Value);
            Assert.Greater(Total(level, 1, "a"), 2222);
        }

        [Test]
        public void Constrain_SinglePhase_NoContinuityRule()
        {
            var level = Line(3000, ("a", new[] { Enemy(50) }), ("g", new[] { Boss(9000) }));

            var conflicts = Constrain(level);

            Assert.AreEqual(50, Total(level, 0, "a"));
            CollectionAssert.IsEmpty(conflicts);
        }

        [Test]
        public void Constrain_UnreachedNode_Untouched()
        {
            var level = Line(100, ("a", new[] { Enemy(5000) }), ("b", new[] { Enemy(10) }), ("g", new[] { Boss(9000) }));

            Constrain(level);

            Assert.AreEqual(10, Total(level, 0, "b"));
        }

        [Test]
        public void FeasibleEnemyTotals_SumsFloorsAndCaps()
        {
            var level = TwoPhases(3000, Enemy(50));
            var bounds = new Dictionary<string, BalanceNodeBounds>();
            Constrain(level, bounds);

            var (min, max, _) = BalanceProgression.FeasibleEnemyTotals(level.Phases[1], bounds);

            Assert.AreEqual(bounds["1:a"].Floor + bounds["1:g"].Floor, min);
            Assert.GreaterOrEqual(max, min);
        }

        [Test]
        public void PrettyAtLeastAndAtMost_RespectBounds()
        {
            // 2 chữ số có nghĩa: 2,223 → 2,200 < sàn → bước kế tiếp 2,300.
            Assert.AreEqual(2300, BalanceSuggester.PrettyAtLeast(2223, 2223, _config));
            Assert.AreEqual(940, BalanceSuggester.PrettyAtMost(949, 949, _config));
            Assert.AreEqual(1000, BalanceSuggester.PrettyAtLeast(991, 991, _config));
        }

        // Review fix 2: phase đích Princess không có node bắt buộc (không có trần) vẫn áp luật tăng đột ngột.
        [Test]
        public void Constrain_NoCeiling_StillCapsSpike()
        {
            var phase = Phase();
            Add(phase, "a", Enemy(1500));
            Add(phase, "b", Enemy(10));
            Add(phase, "p", Of(BalanceEntityKind.Princess));
            Chain(phase, "s", "a", "p");
            Chain(phase, "s", "b", "p");
            var level = MakeLevel(1000, phase);

            Constrain(level);

            // Sensible ăn b (10) trước → tới a với 1,010; trần mềm = 1,009 → 1,000.
            Assert.LessOrEqual(Total(level, 0, "a"), 1010);
        }

        // Review fix 2: enemy bắt buộc mạnh nhất (trần StrongestMandatory) không được thoát luật tăng đột ngột.
        [Test]
        public void Constrain_StrongestMandatoryCeiling_StillCapsSpike()
        {
            var level = Line(1000, ("a", new[] { Enemy(5000) }), ("p", new[] { Of(BalanceEntityKind.Princess) }));
            level.Phases[0].LevelType = LevelType.Normal;

            Constrain(level);

            Assert.Less(Total(level, 0, "a"), 1000);
        }

        // Review fix 4: khung hẹp (sàn 2,223, trần 2,249) — thêm chữ số có nghĩa thay vì phá sàn / trần.
        [Test]
        public void FitPretty_NarrowWindow_UsesFinerStep()
        {
            Assert.AreEqual(2230, BalanceProgression.FitPretty(2223, 2223, 2249, _config));
            Assert.IsNull(BalanceProgression.FitPretty(2225, 2223, 2226, _config));
        }

        // Review fix 3: kiểm lại sau mô phỏng — số vi phạm luật thành xung đột.
        [Test]
        public void Validate_ReportsViolationOnFinalNumbers()
        {
            var level = TwoPhases(3000, Enemy(50));
            var baseline = BalanceScenarioRunner.Run(level, BalanceScenarioRunner.Baseline(_settings), _config, null);

            var conflicts = BalanceProgression.Validate(level, baseline, _config, _settings.difficulty);

            Assert.IsTrue(conflicts.Any(c => c.Constraint == BalanceConstraint.Continuity && c.NodeKey == "1:a"));
            Assert.AreEqual(50, Total(level, 1, "a"));
        }
    }
}
