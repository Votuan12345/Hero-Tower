using System.Collections.Generic;
using System.Linq;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Relic;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static HeroTower.Tests.PowerBalancer.BalanceTestLevels;

namespace HeroTower.Tests.PowerBalancer
{
    // Spec 2026-10-20 §6: tường relic chỉ ở Boss / enemy đích, nâng tới khi đủ hướng nhờ relic.
    public class BalanceRelicWallTests
    {
        private readonly List<Object> _assets = new();
        private BalanceConfigSO _config;
        private BalanceSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _config = BalanceConfigSO.CreateDefault();
            _settings = new BalanceSettings { runs = 200, seed = 3, difficulty = BalanceDifficulty.Normal, policy = BalancePolicy.Random };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
            foreach (var asset in _assets.Where(a => a != null))
                Object.DestroyImmediate(asset);
            _assets.Clear();
        }

        private T So<T>(string relicId) where T : RelicDataSO
        {
            var asset = ScriptableObject.CreateInstance<T>();
            asset.relicId = relicId;
            _assets.Add(asset);
            return asset;
        }

        // P1: s - e(5) - g(Princess) - exit (kill 1 lần → chọn relic). P2 (Boss): s - boss, kèm nhánh phụ cho Power khác nhau.
        private BalanceLevel WallLevel(bool twoRoutes = false)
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

            var second = Phase(1, LevelType.Boss);
            Add(second, "boss", Boss(90));
            if (twoRoutes)
            {
                Add(second, "x", Buff(1));
                Add(second, "y", Buff(50));
                Chain(second, "s", "x", "boss");
                Chain(second, "s", "y", "boss");
            }
            else
            {
                Add(second, "i", Buff(30));
                Link(second, "s", "i");
                Link(second, "s", "boss");
            }

            var level = MakeLevel(100, first, second);
            level.Database = database;
            level.Pool.AddRange(new RelicDataSO[] { So<PowerBoostRelicSO>("a"), So<PowerBoostRelicSO>("b"), So<PowerBoostRelicSO>("c") });
            return level;
        }

        private static int BossValue(BalanceLevel level) => level.Phases[1].Nodes["boss"].TotalEnemyPower;

        [Test]
        public void Wall_SinglePhase_NoOp()
        {
            var phase = Phase(type: LevelType.Boss);
            Add(phase, "boss", Boss(50));
            Link(phase, "s", "boss");
            var level = MakeLevel(100, phase);

            var result = BalanceRelicWall.Raise(level, _settings, _config, null);

            Assert.AreEqual(50, result.Level.Phases[0].Nodes["boss"].TotalEnemyPower);
            CollectionAssert.IsEmpty(result.Conflicts);
        }

        [Test]
        public void Wall_Easy_NoOp()
        {
            _settings.difficulty = BalanceDifficulty.Easy;

            var result = BalanceRelicWall.Raise(WallLevel(), _settings, _config, null);

            Assert.AreEqual(90, BossValue(result.Level));
            CollectionAssert.IsEmpty(result.WallNodes);
        }

        [Test]
        public void Wall_RaisesGoalBoss_UntilRelicRoutes()
        {
            var result = BalanceRelicWall.Raise(WallLevel(), _settings, _config, null);

            Assert.Greater(BossValue(result.Level), 90);
            Assert.Greater(result.Reports[0].Wins, 0);
            Assert.IsTrue(result.Score.RelicRoutes >= _config.normal.relicRoutesMin
                || result.Conflicts.Any(c => c.Constraint == BalanceConstraint.RelicRoutes), string.Join("; ", result.Score.Notes));
            CollectionAssert.Contains(result.WallNodes, "1:boss");
        }

        [Test]
        public void Wall_StopsBeforeLosingMainRoutes()
        {
            // Không đi ngược qua node đã xử lý → nhánh x luôn tới Boss với 106 (B7': đi x rồi y vẫn tính là hướng x).
            _settings.traverseCleared = false;
            var result = BalanceRelicWall.Raise(WallLevel(twoRoutes: true), _settings, _config, null);

            Assert.Less(BossValue(result.Level), 106);
            Assert.AreEqual(2, result.Score.PhaseRoutes[1]);
            Assert.IsTrue(result.Conflicts.Any(c => c.Constraint == BalanceConstraint.RelicRoutes));
        }

        [Test]
        public void Wall_LockedCeiling_Conflict()
        {
            var level = WallLevel();
            level.Phases[1].Nodes["boss"].Entities[0].Locked = true;

            var result = BalanceRelicWall.Raise(level, _settings, _config, null);

            Assert.AreEqual(90, BossValue(result.Level));
            Assert.IsTrue(result.Conflicts.Any(c => c.Constraint == BalanceConstraint.RelicRoutes && c.Message.Contains("Lock")));
        }

        // Boss là tường (1.05× Power lúc tới, ≤ relicWallRatioMax) → không cảnh báo Boss quá khó; 1.2× vẫn cảnh báo.
        [Test]
        public void Warnings_WallBoss_NoBossTooHard()
        {
            Assert.IsFalse(HasBossTooHard(BossLevel(105)));
            Assert.IsTrue(HasBossTooHard(BossLevel(120)));
        }

        // Review minor: pool rỗng thì tường không chạy → Boss 1.05× là quá khó thật.
        [Test]
        public void Warnings_NoPool_BossTooHardShown()
        {
            Assert.IsTrue(HasBossTooHard(BossLevel(105, pool: false)));
        }

        // Review minor: chỉ coi là tường khi đúng điều kiện chạy Raise (≥2 phase, includeRelics, không Easy, pool có relic).
        [Test]
        public void IsWall_OnlyWhenWallWouldRun()
        {
            Assert.IsTrue(IsWall(BossLevel(105)));
            Assert.IsFalse(IsWall(BossLevel(105, pool: false)));

            _settings.includeRelics = false;
            Assert.IsFalse(IsWall(BossLevel(105)));

            _settings.includeRelics = true;
            _settings.difficulty = BalanceDifficulty.Easy;
            Assert.IsFalse(IsWall(BossLevel(105)));
        }

        private bool IsWall(BalanceLevel level)
        {
            var phase = level.Phases[1];
            return BalanceRelicWall.IsWall(level, phase, phase.Nodes["boss"], 100, _settings, _config);
        }

        // P1: s - g(Princess) - exit. P2 (Boss): s - boss. Power lúc tới Boss = 100.
        private BalanceLevel BossLevel(int boss, bool pool = true)
        {
            var first = Phase(0);
            Add(first, "g", Of(BalanceEntityKind.Princess));
            Add(first, "exit", Of(BalanceEntityKind.PhaseDoor));
            Chain(first, "s", "g", "exit");
            var second = Phase(1, LevelType.Boss);
            Add(second, "boss", Boss(boss));
            Link(second, "s", "boss");
            var level = MakeLevel(100, first, second);
            if (pool)
                level.Pool.Add(So<PowerBoostRelicSO>("a"));
            return level;
        }

        private bool HasBossTooHard(BalanceLevel level)
        {
            var analysis = new BalanceAnalysis { Baseline = BalanceScenarioRunner.Run(level, BalanceScenarioRunner.Baseline(_settings), _config, null) };
            return BalanceWarnings.Build(level, analysis, _settings, _config).Any(w => w.Type == BalanceWarningType.BossTooHard);
        }

        // P2 chỉ một đường s - boss → Power lúc tới Boss cố định; Boss đặt theo tỉ lệ × Power lúc tới.
        private BalanceLevel SingleRoute(double bossRatio, out int arrival)
        {
            var level = WallLevel();
            var second = level.Phases[1];
            second.Nodes.Remove("i");
            second.Nodes["s"].Neighbors.Remove("i");
            level.StartPower = 1000;
            var enemy = level.Phases[0].Nodes["e"].Entities[0];
            enemy.Value = enemy.Current = 50;

            arrival = BalanceScenarioRunner.Run(level, BalanceScenarioRunner.Baseline(_settings), _config, null).MedianArrivalPower["1:boss"];
            var boss = second.Nodes["boss"].Entities[0];
            boss.Value = boss.Current = (int)System.Math.Round(bossRatio * arrival);
            return level;
        }

        // Review minor: Boss đang trên bossRatioMax (GD chỉnh tay) → tường bắt đầu từ tỉ lệ hiện tại, không hạ.
        [Test]
        public void Wall_BossAboveRatioMax_NeverLowered()
        {
            var level = SingleRoute(0.96, out _);
            int before = BossValue(level);

            var result = BalanceRelicWall.Raise(level, _settings, _config, null);

            Assert.GreaterOrEqual(BossValue(result.Level), before);
        }

        // Nâng thêm một bước làm baseline thua → lùi về bước trước, báo lý do.
        [Test]
        public void Wall_StepsBackWhenBaselineLoses()
        {
            var level = SingleRoute(0.85, out int arrival);

            var result = BalanceRelicWall.Raise(level, _settings, _config, null);

            Assert.Less(BossValue(result.Level), arrival);
            Assert.Greater(result.Reports[0].Wins, 0);
            Assert.IsTrue(result.Conflicts.Any(c => c.Constraint == BalanceConstraint.RelicRoutes && c.Message.Contains("baseline thua")),
                string.Join("; ", result.Conflicts));
        }
    }
}
