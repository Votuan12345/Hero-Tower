using System;
using System.Linq;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Shared;
using NUnit.Framework;
using static HeroTower.Tests.PowerBalancer.BalanceTestLevels;

namespace HeroTower.Tests.PowerBalancer
{
    public class BalanceTargetPowerTests
    {
        private static BalanceEntity Rv(BalanceEntity entity)
        {
            entity.IsRv = true;
            return entity;
        }

        // Tổng map (spec §4): Enemy + Boss + Buff không RV + Ambush; DeBuff / Multiplier / RV không tính.
        [Test]
        public void MapTotal_CountsEnemyBossBuffAmbush_SkipsDebuffMultiplierRv()
        {
            var phase = Phase();
            Add(phase, "e", Enemy(100));
            Add(phase, "b", Boss(300));
            Add(phase, "buff", Buff(50));
            Add(phase, "rv", Rv(Buff(1000)));
            Add(phase, "de", Debuff(40));
            Add(phase, "x", Multiplier(3));
            Add(phase, "am", new BalanceEntity { Kind = BalanceEntityKind.Ambush, AmbushPower = 70 });

            Assert.AreEqual(520, BalanceTargetPower.MapTotal(phase));
        }

        [Test]
        public void MapTotal_LockedAndUnreachableStillCount()
        {
            var phase = Phase();
            var locked = Enemy(200);
            locked.Locked = true;
            Add(phase, "island", locked);

            Assert.AreEqual(200, BalanceTargetPower.MapTotal(phase));
        }

        [Test]
        public void Split_ByShares_SumsToTotal()
        {
            CollectionAssert.AreEqual(new long[] { 1000, 3000, 6000 }, BalanceTargetPower.Split(10000, new[] { 1.0, 3.0, 6.0 }));
            Assert.AreEqual(1001, BalanceTargetPower.Split(1001, new[] { 1.0, 1.0, 1.0 }).Sum());
        }

        [Test]
        public void Split_ZeroShares_SplitsEvenly()
        {
            CollectionAssert.AreEqual(new long[] { 300, 300, 300 }, BalanceTargetPower.Split(900, new[] { 0.0, 0.0, 0.0 }));
        }

        [Test]
        public void CurrentShares_EmptyLevel_IsEven()
        {
            var level = MakeLevel(10, Phase(0), Phase(1));

            CollectionAssert.AreEqual(new[] { 0.5, 0.5 }, BalanceTargetPower.CurrentShares(level));
        }

        // ─── Suggest theo Target ─────────────────────────────────────────

        private BalanceConfigSO _config;
        private BalanceSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _config = BalanceConfigSO.CreateDefault();
            _settings = new BalanceSettings { runs = 200, seed = 1, difficulty = BalanceDifficulty.Normal, includeRelics = false };
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_config);

        private static BalanceTargetInput PerPhase(params long[] targets) =>
            new() { Mode = BalanceTargetMode.PerPhase, PhaseTargets = targets.ToList() };

        // s - b - e1 - b2 - e2 - e3 - end (đi thẳng, mọi node đều qua).
        private static BalanceLevel LineLevel(int start = 100, BalanceEntity firstBuff = null)
        {
            var phase = Phase();
            Add(phase, "b", firstBuff ?? Buff(10));
            Add(phase, "e1", Enemy(10));
            Add(phase, "b2", Buff(10));
            Add(phase, "e2", Enemy(10));
            Add(phase, "e3", Enemy(10));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "b", "e1", "b2", "e2", "e3", "end");
            return MakeLevel(start, phase);
        }

        // 2 phase: s - x - g (Princess) [- exit].
        private static BalanceLevel TwoPhase(int start, BalanceEntity first, BalanceEntity second)
        {
            var p0 = Phase(0);
            Add(p0, "x", first);
            Add(p0, "g", Of(BalanceEntityKind.Princess));
            Add(p0, "exit", Of(BalanceEntityKind.PhaseDoor));
            Chain(p0, "s", "x", "g", "exit");
            var p1 = Phase(1);
            Add(p1, "x", second);
            Add(p1, "g", Of(BalanceEntityKind.Princess));
            Chain(p1, "s", "x", "g");
            return MakeLevel(start, p0, p1);
        }

        private BalanceTargetResult Suggest(BalanceLevel level, BalanceTargetInput input) =>
            BalanceTargetPower.Suggest(level, input, _settings, _config, null);

        [Test]
        public void Suggest_SinglePhase_ReachesTargetWithinTolerance()
        {
            var result = Suggest(LineLevel(), PerPhase(2000));

            var phase = result.Phases[0];
            Assert.IsTrue(phase.Passed, BalanceTargetPower.Describe(result));
            Assert.LessOrEqual(Math.Abs(phase.Achieved - 2000), 200);
            Assert.AreEqual(BalanceTargetPower.MapTotal(result.Level.Phases[0]), phase.Achieved);
        }

        [Test]
        public void Suggest_AllValuesAtLeastTenAreMultiplesOfTen()
        {
            var result = Suggest(LineLevel(), PerPhase(2000));

            foreach (var entity in result.Level.AllNodes.SelectMany(n => n.Entities).Where(e => e.IsNumeric && e.ItemType != ItemType.Multiplier))
                Assert.IsTrue(entity.Value < 10 || entity.Value % 10 == 0, $"{entity.Kind} = {entity.Value}");
        }

        // Target dưới mức Buff tối thiểu (Buff ≈ 0 vẫn ra ~490) → phải hạ tỉ lệ enemy trong band mới chạm 380.
        [Test]
        public void Suggest_TargetBelowBuffRange_LowersEnemyRatio()
        {
            var result = Suggest(LineLevel(), PerPhase(380));

            Assert.IsTrue(result.Phases[0].Passed, BalanceTargetPower.Describe(result));
        }

        // Dao động quanh Target (đã thấy tổng trên và dưới) → lý do không được nói "tối thiểu > Target".
        // Buff đã về sát biên dưới (0) mà tổng vẫn cao → phải chuyển sang hạ tỉ lệ enemy, không nhích Buff mãi.
        [Test]
        public void NextStep_BuffNearMin_MovesEnemyOffsetDown()
        {
            var (scale, offset) = BalanceTargetPower.NextStep(0.01, 0, total: 490, target: 380, accepted: true, hasBuff: true, _config);

            Assert.AreEqual(_config.targetBuffScaleMin, scale, 1e-9);
            Assert.Less(offset, 0);
        }

        // Buff đã về 0 nhưng tổng lại thiếu → phải tăng Buff lại được (0 × gì cũng = 0).
        [Test]
        public void NextStep_BuffAtZero_CanRiseAgain()
        {
            var (scale, offset) = BalanceTargetPower.NextStep(0, 0, total: 100, target: 400, accepted: true, hasBuff: true, _config);

            Assert.Greater(scale, 0);
            Assert.AreEqual(0, offset, 1e-9);
        }

        // Phase 2 không qua được nếu phase 1 giảm tới Target (Lock 1700 > Power vào mới) → không trả bản thua.
        // Chọn theo Rank (baseline thắng > Target): giữ bản phase 1 còn thắng, phase 1 Chưa với lý do baseline thua.
        [Test]
        public void Suggest_LaterPhaseImpassable_KeepsWinningVersionNotPassed()
        {
            var locked = Enemy(1700);
            locked.Locked = true;
            var level = TwoPhase(1000, Enemy(800), locked);

            var result = Suggest(level, PerPhase(650, 1700));

            Assert.IsFalse(result.Passed, BalanceTargetPower.Describe(result));
            Assert.Greater(BalanceScenarioRunner.Run(result.Level, BalanceScenarioRunner.Baseline(_settings), _config, null).Wins, 0);
            Assert.IsFalse(result.Phases[0].Passed);
            StringAssert.Contains("baseline thua", result.Phases[0].Reason, BalanceTargetPower.Describe(result));
            StringAssert.DoesNotContain("Chưa hội tụ", result.Phases[0].Reason);
        }

        [Test]
        public void NextStep_BuffInRange_ScalesBuffOnly()
        {
            var (scale, offset) = BalanceTargetPower.NextStep(1, 0, total: 1000, target: 4000, accepted: true, hasBuff: true, _config);

            Assert.AreEqual(2, scale, 1e-9);
            Assert.AreEqual(0, offset, 1e-9);
        }

        [Test]
        public void MissReason_TargetBetweenMinAndMax_SaysNotConverged()
        {
            string reason = BalanceTargetPower.MissReason(641000, 479903, 160200, 641000, 19954);

            StringAssert.Contains("Chưa hội tụ", reason);
            StringAssert.DoesNotContain("quá lớn", reason);
            StringAssert.Contains("quá lớn", BalanceTargetPower.MissReason(900, 100, 800, 900, 10));
            StringAssert.Contains("quá nhỏ", BalanceTargetPower.MissReason(50, 100, 40, 50, 10));
        }

        // GD chốt 2026-10-19: Target được hạ enemy xuống thấp hơn nhiều so với Power lúc tới (chấp nhận dễ hơn) — mặc định band rộng.
        [Test]
        public void Suggest_ManyEnemies_DefaultBandReachesSmallTarget()
        {
            var phase = Phase();
            var ids = new[] { "s", "e1", "e2", "e3", "e4", "e5", "e6", "end" };
            for (int i = 1; i <= 6; i++)
                Add(phase, "e" + i, Enemy(500));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, ids);

            var result = Suggest(MakeLevel(1000, phase), PerPhase(1500));

            Assert.IsTrue(result.Phases[0].Passed, BalanceTargetPower.Describe(result));
        }

        [Test]
        public void Suggest_BaselineStillWins()
        {
            var result = Suggest(LineLevel(), PerPhase(2000));

            Assert.Greater(BalanceScenarioRunner.Run(result.Level, BalanceScenarioRunner.Baseline(_settings), _config, null).Wins, 0);
        }

        [Test]
        public void Suggest_LockedEntityUnchangedButCounted()
        {
            var locked = Buff(500);
            locked.Locked = true;

            var result = Suggest(LineLevel(firstBuff: locked), PerPhase(3000));

            Assert.AreEqual(500, result.Level.Phases[0].Nodes["b"].Entities[0].Value);
            Assert.AreEqual(BalanceTargetPower.MapTotal(result.Level.Phases[0]), result.Phases[0].Achieved);
            Assert.GreaterOrEqual(result.Phases[0].Achieved, 500);
        }

        [Test]
        public void Suggest_DoesNotMutateSource()
        {
            var level = LineLevel();

            Suggest(level, PerPhase(2000));

            Assert.IsTrue(level.AllNodes.SelectMany(n => n.Entities).Where(e => e.IsNumeric).All(e => e.Value == 10));
        }

        // Giảm số phase 1 không bị chặn vì phase 2 còn số cũ quá to (chỉ xét qua được phase đang cân).
        [Test]
        public void Suggest_ShrinkPhase1_NotBlockedByBloatedPhase2()
        {
            var level = TwoPhase(1000, Enemy(5000), Enemy(14000));

            var result = Suggest(level, PerPhase(600, 1000));

            Assert.Less(result.Phases[0].Achieved, 5000);
            Assert.Greater(BalanceScenarioRunner.Run(result.Level, BalanceScenarioRunner.Baseline(_settings), _config, null).Wins, 0,
                BalanceTargetPower.Describe(result));
        }

        // Chế độ Cả level: phase 1 vượt (Lock 3000) → phase 2 nhận Target còn lại.
        [Test]
        public void Suggest_LevelMode_LaterPhaseCompensates()
        {
            var locked = Enemy(3000);
            locked.Locked = true;
            var level = TwoPhase(4000, locked, Enemy(10));
            var input = new BalanceTargetInput { Mode = BalanceTargetMode.Level, LevelTarget = 4000, Shares = { 0.5, 0.5 } };

            var result = Suggest(level, input);

            Assert.AreEqual(4000 - result.Phases[0].Achieved, result.Phases[1].Target);
            Assert.AreEqual(result.Phases[0].Achieved + result.Phases[1].Achieved, result.LevelAchieved);
        }

        [Test]
        public void Suggest_UnreachableTarget_KeepsClosestWithReason()
        {
            var phase = Phase();
            Add(phase, "e", Enemy(10));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "e", "end");

            var result = Suggest(MakeLevel(1000, phase), PerPhase(10));

            Assert.IsFalse(result.Phases[0].Passed);
            StringAssert.Contains("quá lớn", result.Phases[0].Reason);
            Assert.Greater(BalanceScenarioRunner.Run(result.Level, BalanceScenarioRunner.Baseline(_settings), _config, null).Wins, 0);
        }

        [Test]
        public void Suggest_UnreachedNode_ScaledAndListed()
        {
            var phase = Phase();
            Add(phase, "e", Enemy(10));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Add(phase, "door", Door(9));
            Add(phase, "behind", Enemy(900));
            Chain(phase, "s", "e", "end");
            Chain(phase, "s", "door", "behind");

            var result = Suggest(MakeLevel(100, phase), PerPhase(1000));

            CollectionAssert.Contains(result.Phases[0].UnreachedNodes, "behind");
            Assert.AreEqual(900, result.Level.Phases[0].Nodes["behind"].Entities[0].Value);
        }

        [Test]
        public void Describe_FormatsThousands()
        {
            var result = new BalanceTargetResult { Mode = BalanceTargetMode.PerPhase };
            result.Phases.Add(new BalancePhaseTargetResult { Phase = 1, Target = 50000, Achieved = 49800, Passed = true });

            string text = BalanceTargetPower.Describe(result);

            StringAssert.Contains("49,800 / 50,000", text);
            StringAssert.Contains("Đạt", text);
        }

        // Spec 2026-10-20 — P1: s - b(Boss 2222, Lock) - door; P2: s - a(Enemy 50) - g(Boss 9000).
        private static BalanceLevel AnchorLevel()
        {
            var p1 = Phase(0, LevelType.Boss);
            var boss = Boss(2222);
            boss.Locked = true;
            Add(p1, "b", boss);
            Add(p1, "door", Of(BalanceEntityKind.PhaseDoor));
            Chain(p1, "s", "b", "door");

            var p2 = Phase(1, LevelType.Boss);
            Add(p2, "a", Enemy(50));
            Add(p2, "g", Boss(9000));
            Chain(p2, "s", "a", "g");
            return MakeLevel(3000, p1, p2);
        }

        [Test]
        public void Target_SmallTarget_ReportsContinuityConflict()
        {
            var result = Suggest(AnchorLevel(), PerPhase(2222, 500));

            var p2 = result.Phases[1];
            Assert.IsFalse(p2.Passed);
            StringAssert.Contains("tổng tối thiểu", p2.Reason);
            StringAssert.Contains("mốc", p2.Reason);
            Assert.IsFalse(result.Passed);
        }

        [Test]
        public void Target_RespectsFloorDespiteBand()
        {
            var result = Suggest(AnchorLevel(), PerPhase(2222, 3000));

            Assert.Greater(result.Level.Phases[1].Nodes["a"].TotalEnemyPower, 2222);
        }

        // Review minor: chọn bản tốt nhất theo bậc ưu tiên (Rank) như SuggestEnemies, không theo số conflict.
        [Test]
        public void BetterAttempt_HigherRankWins_EvenWithMoreConflicts()
        {
            var winning = new BalanceScenarioReport { Wins = 1 };
            var pace = new BalanceConflict { Constraint = BalanceConstraint.Pace };
            var continuity = new BalanceConflict { Constraint = BalanceConstraint.Continuity };
            int twoPace = BalanceProgression.Rank(winning, new[] { pace, pace });
            int oneContinuity = BalanceProgression.Rank(winning, new[] { continuity });

            Assert.IsTrue(BalanceTargetPower.BetterAttempt(twoPace, 500, oneContinuity, 1000, 1000));
            Assert.IsFalse(BalanceTargetPower.BetterAttempt(oneContinuity, 1000, twoPace, 500, 1000));
            Assert.IsTrue(BalanceTargetPower.BetterAttempt(twoPace, 990, twoPace, 500, 1000));
            Assert.IsFalse(BalanceTargetPower.BetterAttempt(twoPace, 500, twoPace, 990, 1000));
        }

        // Review minor: tường relic đẩy phase ra khỏi sai số → lý do là nhường cho tường, không phải "Chưa hội tụ".
        [Test]
        public void ApplyWall_PhasePushedOut_ReasonSaysYieldedToWall()
        {
            var level = TwoPhase(1000, Enemy(100), Enemy(100));
            var result = new BalanceTargetResult { Level = level };
            result.Phases.Add(new BalancePhaseTargetResult { Phase = 1, Target = 100, Achieved = 100, Passed = true });
            result.Phases.Add(new BalancePhaseTargetResult { Phase = 2, Target = 100, Achieved = 100, Passed = true });
            var walled = level.Clone();
            walled.Phases[1].Nodes["x"].Entities[0].Value = 200;

            BalanceTargetPower.ApplyWall(result, walled, new System.Collections.Generic.List<string> { "1:x" }, _config);

            Assert.AreEqual(100, result.Phases[0].Achieved);
            Assert.IsTrue(result.Phases[0].Passed);
            Assert.IsNull(result.Phases[0].Reason);
            var p2 = result.Phases[1];
            Assert.AreEqual(200, p2.Achieved);
            Assert.IsFalse(p2.Passed);
            StringAssert.Contains("nhường cho tường relic", p2.Reason);
            StringAssert.Contains("1:x", p2.Reason);
            StringAssert.DoesNotContain("Chưa hội tụ", p2.Reason);
            Assert.AreSame(walled, result.Level);
        }

        // Review fix 6: Boss không có trần (tăng tự do) → không được kết luận "tổng tối đa" do luật tiến trình.
        [Test]
        public void Target_HugeTarget_BossUnbounded_NoProgressionMaxConflict()
        {
            var phase = Phase(type: LevelType.Boss);
            Add(phase, "e", Enemy(10));
            Add(phase, "g", Boss(50));
            Chain(phase, "s", "e", "g");
            var level = MakeLevel(100, phase);

            var result = Suggest(level, PerPhase(1000000));

            Assert.IsFalse(result.Phases[0].Passed);
            StringAssert.DoesNotContain("tổng tối đa", result.Phases[0].Reason ?? "");
        }
    }
}
