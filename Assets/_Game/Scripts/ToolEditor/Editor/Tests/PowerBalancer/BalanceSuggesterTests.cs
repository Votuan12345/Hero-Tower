using System;
using System.Linq;
using HeroTower.Editor.PowerBalancer;
using NUnit.Framework;
using static HeroTower.Tests.PowerBalancer.BalanceTestLevels;

namespace HeroTower.Tests.PowerBalancer
{
    public class BalanceSuggesterTests
    {
        private BalanceConfigSO _config;
        private BalanceSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _config = BalanceConfigSO.CreateDefault();
            _settings = new BalanceSettings { runs = 200, seed = 1, difficulty = BalanceDifficulty.Normal };
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_config);

        private static BalanceLevel Line(int start, params (string id, BalanceEntity[] entities)[] nodes)
        {
            var phase = Phase();
            var ids = new[] { "s" }.Concat(nodes.Select(n => n.id)).Concat(new[] { "end" }).ToArray();
            foreach (var (id, entities) in nodes)
                Add(phase, id, entities);
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, ids);
            return MakeLevel(start, phase);
        }

        private static BalanceEntity E(BalanceLevel level, string node, int index = 0) => level.Phases[0].Nodes[node].Entities[index];

        [Test]
        public void SuggestEnemies_UsesRatioOfArrivalPower()
        {
            var level = Line(100, ("e", new[] { Enemy(10) }));

            var result = BalanceSuggester.SuggestEnemies(level, _settings, _config, null);

            Assert.AreEqual(80, E(result.Level, "e").Value);
        }

        // GD: mọi số tool sinh ra ≥ 10 phải chia hết cho 10 — cả Suggest Enemy + Boss (0.8 × 1234 = 987 → 990).
        [Test]
        public void SuggestEnemies_RoundsToMultipleOfTen()
        {
            var level = Line(1234, ("e", new[] { Enemy(10) }));

            var result = BalanceSuggester.SuggestEnemies(level, _settings, _config, null);

            Assert.AreEqual(990, E(result.Level, "e").Value);
        }

        // 0.3 × 1234 = 370.2 → 370; 0.25 × 1234 = 308.5 → 310.
        [Test]
        public void SuggestItems_RoundsToMultipleOfTen()
        {
            var level = Line(1234, ("b", new[] { Buff(10) }), ("d", new[] { Debuff(10) }));

            var result = BalanceSuggester.SuggestItems(level, _settings, _config, null);

            Assert.AreEqual(0, E(result.Level, "b").Value % 10, $"buff {E(result.Level, "b").Value}");
            Assert.AreEqual(0, E(result.Level, "d").Value % 10, $"debuff {E(result.Level, "d").Value}");
        }

        // 2 phase: mỗi phase s - x - g (Princess), phase 1 có thêm cửa phase sau g.
        private static BalanceLevel TwoPhase(int start, BalanceEntity first, BalanceEntity second,
            BalanceDifficulty? firstDifficulty, BalanceDifficulty? secondDifficulty)
        {
            var p0 = Phase(0);
            p0.Difficulty = firstDifficulty;
            Add(p0, "x", first);
            Add(p0, "g", Of(BalanceEntityKind.Princess));
            Add(p0, "exit", Of(BalanceEntityKind.PhaseDoor));
            Chain(p0, "s", "x", "g", "exit");
            var p1 = Phase(1);
            p1.Difficulty = secondDifficulty;
            Add(p1, "x", second);
            Add(p1, "g", Of(BalanceEntityKind.Princess));
            Chain(p1, "s", "x", "g");
            return MakeLevel(start, p0, p1);
        }

        [Test]
        public void SuggestEnemies_PerPhaseDifficulty_UsesEachPhaseRatio()
        {
            _config.suggestIterations = 1;
            _settings.includeRelics = false;
            var level = TwoPhase(100, Enemy(10), Enemy(10), BalanceDifficulty.Easy, BalanceDifficulty.Hard);

            var result = BalanceSuggester.SuggestEnemies(level, _settings, _config, null);

            Assert.AreEqual(60, result.Level.Phases[0].Nodes["x"].Entities[0].Value);
            Assert.AreEqual(100, result.Level.Phases[1].Nodes["x"].Entities[0].Value); // 99 → bội 10
        }

        [Test]
        public void SuggestItems_PerPhaseDifficulty_NullFallsBackToSettings()
        {
            _settings.includeRelics = false;
            var level = TwoPhase(100, Buff(5), Buff(5), BalanceDifficulty.Easy, null);

            var result = BalanceSuggester.SuggestItems(level, _settings, _config, null);

            Assert.AreEqual(40, result.Level.Phases[0].Nodes["x"].Entities[0].Value); // 35 → bội 10
            Assert.AreEqual(30, result.Level.Phases[1].Nodes["x"].Entities[0].Value); // 32 → bội 10
        }

        [Test]
        public void SuggestEnemies_MultiEnemyNode_SplitsByCurrentShare()
        {
            var level = Line(250, ("e", new[] { Enemy(300), Enemy(100) }));

            var result = BalanceSuggester.SuggestEnemies(level, _settings, _config, null);

            Assert.AreEqual(150, E(result.Level, "e", 0).Value);
            Assert.AreEqual(50, E(result.Level, "e", 1).Value);
        }

        [Test]
        public void SuggestEnemies_RespectsLock_SourceUnchanged()
        {
            var level = Line(100, ("a", new[] { Enemy(10) }), ("b", new[] { Enemy(20) }));
            E(level, "a").Locked = true;

            var result = BalanceSuggester.SuggestEnemies(level, _settings, _config, null);

            Assert.AreEqual(10, E(result.Level, "a").Value);
            Assert.AreNotEqual(20, E(result.Level, "b").Value);
            Assert.AreEqual(20, E(level, "b").Value);
        }

        [Test]
        public void SuggestEnemies_GatedNodes_ReachedAcrossIterations()
        {
            var level = Line(10, ("e1", new[] { Enemy(100) }), ("e2", new[] { Enemy(500) }));

            var result = BalanceSuggester.SuggestEnemies(level, _settings, _config, null);

            Assert.IsNotNull(result.Score, result.Note);
            Assert.Greater(result.Reports[0].Wins, 0);
            Assert.Less(E(result.Level, "e2").Value, 100);
        }

        [Test]
        public void SuggestEnemies_AllLockedImpossible_KeepsDraftAndExplains()
        {
            var level = Line(100, ("e", new[] { Enemy(1000) }));
            E(level, "e").Locked = true;

            var result = BalanceSuggester.SuggestEnemies(level, _settings, _config, null);

            Assert.AreEqual(1000, E(result.Level, "e").Value);
            Assert.IsFalse(result.ReachedTarget);
            Assert.IsFalse(string.IsNullOrEmpty(result.Note));
        }

        [Test]
        public void SuggestItems_BuffAndDebuffFromRatios()
        {
            var level = Line(100, ("b", new[] { Buff(5) }), ("d", new[] { Debuff(5) }));

            var result = BalanceSuggester.SuggestItems(level, _settings, _config, null);

            Assert.AreEqual(30, E(result.Level, "b").Value);
            Assert.AreEqual(30, E(result.Level, "d").Value); // 26 → bội 10
        }

        [Test]
        public void SuggestItems_MultiplierClampedToRange()
        {
            var level = Line(100, ("m", new[] { Multiplier(5) }));

            var result = BalanceSuggester.SuggestItems(level, _settings, _config, null);

            Assert.AreEqual(3, E(result.Level, "m").Value);
        }

        [Test]
        public void SuggestItems_DebuffBacksOffUntilBaselineWins()
        {
            _config.normal.debuffRatio = 1.2f;
            var level = Line(100, ("d", new[] { Debuff(5) }));

            var result = BalanceSuggester.SuggestItems(level, _settings, _config, null);

            Assert.AreEqual(90, E(result.Level, "d").Value);
        }

        [Test]
        public void SuggestItems_BaselineBrokenByBuffs_KeepsSuggestionWithNote()
        {
            var level = Line(10, ("b", new[] { Buff(50) }), ("e", new[] { Enemy(40) }));

            var result = BalanceSuggester.SuggestItems(level, _settings, _config, null);

            Assert.AreEqual(3, E(result.Level, "b").Value);
            Assert.IsFalse(result.ReachedTarget);
            StringAssert.Contains("Suggest Enemy", result.Note);
        }

        [Test]
        public void SuggestRv_UsesArrivalPower()
        {
            var rv = Buff(30);
            rv.IsRv = true;
            var level = Line(100, ("rv", new[] { rv }));

            var result = BalanceSuggester.SuggestRv(level, _settings, _config, null);

            // 75 → làm đẹp tròn xuống bội 10.
            Assert.AreEqual(70, E(result.Level, "rv").Value);
            Assert.AreEqual(30, E(level, "rv").Value);
        }

        [Test]
        public void SuggestRv_OpBudgetExceeded_Throws()
        {
            _config.rvOpBudget = 0;
            var rv = Buff(30);
            rv.IsRv = true;
            rv.RvAllowOp = true;
            var level = Line(100, ("rv", new[] { rv }));

            Assert.Throws<ArgumentException>(() => BalanceSuggester.SuggestRv(level, _settings, _config, null));
        }

        [Test]
        public void SuggestRv_CapsNewRoutesPerItem()
        {
            _config.rvArrivalBonus = 20f;
            var phase = Phase();
            var rv = Buff(1);
            rv.IsRv = true;
            Add(phase, "rv", rv);
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Link(phase, "s", "rv");
            // Không RV: chỉ đi được đường s > w > end.
            Add(phase, "w", Enemy(1));
            Chain(phase, "s", "w", "end");
            foreach (var id in new[] { "e1", "e2", "e3", "e4" })
            {
                // Mức RV thấp nhất sau 6 lần giảm (40) vẫn đủ hạ cả 4 enemy → mở 4 đường tới đích mới qua rv > e > end.
                Add(phase, id, Enemy(30));
                Chain(phase, "rv", id, "end");
            }

            var level = MakeLevel(10, phase);

            var result = BalanceSuggester.SuggestRv(level, _settings, _config, null);

            Assert.IsFalse(result.ReachedTarget);
            Assert.AreEqual(1, E(result.Level, "rv").Value);
            StringAssert.Contains("hướng mới", result.Note);
        }

        [Test]
        public void PrettyValue_TwoSignificantDigits()
        {
            Assert.AreEqual(1200, BalanceSuggester.PrettyValue(1234, 2, false, 10));
            Assert.AreEqual(990, BalanceSuggester.PrettyValue(999, 2, true, 10));
            Assert.AreEqual(1300, BalanceSuggester.PrettyValue(1250, 2, false, 10));
        }

        // Số ≥ 10 luôn chia hết cho 10 (dễ tính cho người chơi); số < 10 giữ nguyên để không phá level đầu.
        [Test]
        public void PrettyValue_MultipleOfTen_SmallKept()
        {
            Assert.AreEqual(50, BalanceSuggester.PrettyValue(47, 2, false, 10));
            Assert.AreEqual(40, BalanceSuggester.PrettyValue(47, 2, true, 10));
            Assert.AreEqual(100, BalanceSuggester.PrettyValue(95, 2, false, 10));
            Assert.AreEqual(10, BalanceSuggester.PrettyValue(12, 2, true, 10));
            Assert.AreEqual(7, BalanceSuggester.PrettyValue(7, 2, false, 10));
            Assert.AreEqual(1, BalanceSuggester.PrettyValue(1, 2, false, 10));
            Assert.AreEqual(150, BalanceSuggester.PrettyValue(153, 3, false, 10));
            Assert.AreEqual(47, BalanceSuggester.PrettyValue(47, 2, false, 1));
        }

        [Test]
        public void Prettify_KeepsLockedAndRoundsRvDown()
        {
            var rv = Buff(1299);
            rv.IsRv = true;
            var level = Line(100, ("e", new[] { Enemy(1234) }), ("l", new[] { Enemy(1234) }), ("rv", new[] { rv }));
            E(level, "l").Locked = true;

            var pretty = BalanceSuggester.Prettify(level, _config);

            Assert.AreEqual(1200, E(pretty, "e").Value);
            Assert.AreEqual(1234, E(pretty, "l").Value);
            Assert.AreEqual(1200, E(pretty, "rv").Value);
        }

        // Spec 2026-10-20 — P1: s - b(Boss 2222) - door; P2: s - a(Enemy) - g(Boss 9000).
        private static BalanceLevel AnchorLevel(int opening, bool lockOpening = false, bool lockBoss = true)
        {
            var p1 = Phase(0, HeroTower.Shared.LevelType.Boss);
            var boss = Boss(2222);
            boss.Locked = lockBoss;
            Add(p1, "b", boss);
            Add(p1, "door", Of(BalanceEntityKind.PhaseDoor));
            Chain(p1, "s", "b", "door");

            var p2 = Phase(1, HeroTower.Shared.LevelType.Boss);
            var a = Enemy(opening);
            a.Locked = lockOpening;
            Add(p2, "a", a);
            Add(p2, "g", Boss(9000));
            Chain(p2, "s", "a", "g");
            return MakeLevel(3000, p1, p2);
        }

        [Test]
        public void SuggestEnemies_TwoPhases_OpeningAboveAnchor()
        {
            var result = BalanceSuggester.SuggestEnemies(AnchorLevel(50), _settings, _config, null);

            Assert.Greater(result.Level.Phases[1].Nodes["a"].TotalEnemyPower, 2222);
        }

        [Test]
        public void SuggestEnemies_LockedConflict_NotPassed()
        {
            var result = BalanceSuggester.SuggestEnemies(AnchorLevel(50, lockOpening: true), _settings, _config, null);

            Assert.IsFalse(result.ReachedTarget);
            Assert.IsTrue(result.Conflicts.Any(c => c.NodeKey == "1:a"));
            StringAssert.Contains("1:a", result.Note);
            StringAssert.Contains("2,222", result.Note);
        }
    }
}
