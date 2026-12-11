using System.Collections.Generic;
using HeroTower.Editor.LevelValidation;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEngine;
using static HeroTower.Tests.PowerBalancer.BalanceTestLevels;

namespace HeroTower.Tests.LevelValidation
{
    public class LevelRulesTests
    {
        private static List<string> Goal(LevelType type, int end, int boss, int princess) =>
            LevelRules.CheckGoal(type, end, boss, princess, new List<string>());

        [TestCase(LevelType.Normal, 1, 0, 0)]
        [TestCase(LevelType.SaveTheGirl, 0, 1, 1)]
        [TestCase(LevelType.Boss, 0, 1, 0)]
        public void MatchingContent_NoError(LevelType type, int end, int boss, int princess) =>
            Assert.IsEmpty(Goal(type, end, boss, princess));

        [TestCase(LevelType.Boss, 1, 0, 0)]
        [TestCase(LevelType.SaveTheGirl, 1, 0, 0)]
        [TestCase(LevelType.Normal, 0, 1, 0)]
        [TestCase(LevelType.Normal, 0, 1, 1)]
        [TestCase(LevelType.Boss, 0, 1, 1)]
        [TestCase(LevelType.SaveTheGirl, 0, 1, 0)]
        public void WrongType_Error(LevelType type, int end, int boss, int princess)
        {
            var errors = Goal(type, end, boss, princess);
            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("levelType", errors[0]);
        }

        [Test]
        public void NoGoal_Error() => StringAssert.Contains("Không có đích", Goal(LevelType.Boss, 0, 0, 0)[0]);

        [TestCase(1, 1, 0)]
        [TestCase(1, 0, 1)]
        [TestCase(1, 1, 1)]
        public void EndRoomWithBossOrPrincess_Error(int end, int boss, int princess) =>
            StringAssert.Contains("Vừa có EndRoom", Goal(LevelType.Normal, end, boss, princess)[0]);

        [Test]
        public void PrincessWithoutBoss_Error() =>
            StringAssert.Contains("không có Boss", Goal(LevelType.SaveTheGirl, 0, 0, 1)[0]);

        [Test]
        public void BossLevelWithTwoBosses_Warns()
        {
            var warnings = new List<string>();
            Assert.IsEmpty(LevelRules.CheckGoal(LevelType.Boss, 0, 2, 0, warnings));
            Assert.AreEqual(1, warnings.Count);
        }

        [TestCase(EnemyTheme.Goblin, MapType.Map1)]
        [TestCase(EnemyTheme.Demon, MapType.Map2)]
        [TestCase(EnemyTheme.Skeleton, MapType.Map3)]
        [TestCase(EnemyTheme.Nam, MapType.Map4)]
        public void ExpectedMap(EnemyTheme theme, MapType map) => Assert.AreEqual(map, LevelRules.ExpectedMap(theme));

        [TestCase("Enemy_Goblin_1", EnemyTheme.Goblin)]
        [TestCase("RangeEnemy_Demon", EnemyTheme.Demon)]
        [TestCase("MiniBoss_Nam_Bom", EnemyTheme.Nam)]
        [TestCase("Enemy_Skeleton_Weakened Boss", EnemyTheme.Skeleton)]
        [TestCase("Boss_Skeleton", EnemyTheme.Skeleton)]
        public void ThemeFromAssetName(string name, EnemyTheme expected) =>
            Assert.AreEqual(expected, LevelRules.ThemeFromAssetName(name));

        [TestCase("Enemy_Namless")]
        [TestCase("Princess")]
        [TestCase("")]
        public void ThemeFromAssetName_None(string name) => Assert.IsNull(LevelRules.ThemeFromAssetName(name));
    }

    public class LevelWinCheckTests
    {
        private BalanceConfigSO _config;

        [SetUp]
        public void SetUp() => _config = BalanceConfigSO.CreateDefault();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void ReachableGoal_Winnable()
        {
            var phase = Phase();
            Add(phase, "e", Enemy(50));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "e", "end");

            var result = LevelWinCheck.Run(MakeLevel(100, phase), _config, 50, 1);

            Assert.AreEqual(WinVerdict.Winnable, result.Verdict);
            Assert.Greater(result.SensibleWinRate, 0);
        }

        [Test]
        public void BossLevelWithoutBoss_NoWin()
        {
            var phase = Phase(type: LevelType.Boss);
            Add(phase, "e", Enemy(50));
            Add(phase, "n11", Enemy(1700));
            Chain(phase, "s", "e", "n11");

            var result = LevelWinCheck.Run(MakeLevel(100, phase), _config, 50, 1);

            Assert.AreEqual(WinVerdict.NoWinFound, result.Verdict);
            Assert.IsNotNull(result.MainLoseReason);
        }

        [Test]
        public void BossTooStrong_NoWin()
        {
            var phase = Phase(type: LevelType.Boss);
            Add(phase, "e", Enemy(50));
            Add(phase, "b", Boss(1000));
            Chain(phase, "s", "e", "b");

            var result = LevelWinCheck.Run(MakeLevel(100, phase), _config, 50, 1);

            Assert.AreEqual(WinVerdict.NoWinFound, result.Verdict);
        }

        [Test]
        public void RvBuffIgnored_NoWin()
        {
            var phase = Phase(type: LevelType.Boss);
            var rv = Buff(5000);
            rv.IsRv = true;
            Add(phase, "rv", rv);
            Add(phase, "b", Boss(1000));
            Chain(phase, "s", "rv", "b");

            var result = LevelWinCheck.Run(MakeLevel(100, phase), _config, 50, 1);

            Assert.AreEqual(WinVerdict.NoWinFound, result.Verdict);
        }

        private static BalanceEntity Weapon(int value, bool bow)
        {
            var weapon = Buff(value);
            weapon.IsWeapon = true;
            weapon.IsBow = bow;
            weapon.IsSword = !bow;
            return weapon;
        }

        private static BalanceEntity Trap(int value)
        {
            var trap = Debuff(value);
            trap.IsTrap = true;
            return trap;
        }

        private BalanceLevel TrapLevel(bool bow)
        {
            var phase = Phase();
            Add(phase, "w", Weapon(5, bow));
            Add(phase, "boom", Trap(100));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "w", "boom", "end");
            return MakeLevel(10, phase);
        }

        [Test]
        public void BowShootsTrap_Winnable() =>
            Assert.AreEqual(WinVerdict.Winnable, LevelWinCheck.Run(TrapLevel(bow: true), _config, 50, 1).Verdict);

        [Test]
        public void SwordWalksIntoTrap_NoWin() =>
            Assert.AreEqual(WinVerdict.NoWinFound, LevelWinCheck.Run(TrapLevel(bow: false), _config, 50, 1).Verdict);

        [Test]
        public void SwordBeatsAmbush_Winnable()
        {
            var phase = Phase();
            var ambush = Of(BalanceEntityKind.Ambush);
            ambush.AmbushPower = 1000;
            Add(phase, "w", Weapon(5, bow: false));
            Add(phase, "room", ambush);
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "w", "room", "end");

            Assert.AreEqual(WinVerdict.Winnable, LevelWinCheck.Run(MakeLevel(10, phase), _config, 50, 1).Verdict);
        }

        [Test]
        public void TeleportOnlyRoute_Winnable()
        {
            var phase = Phase(type: LevelType.Boss);
            Add(phase, "g1", Gate(7));
            Add(phase, "g2", Gate(7));
            Add(phase, "buff", Buff(1000));
            Add(phase, "b", Boss(500));
            Link(phase, "s", "g1");
            Chain(phase, "g2", "buff", "b");

            Assert.AreEqual(WinVerdict.Winnable, LevelWinCheck.Run(MakeLevel(10, phase), _config, 50, 1).Verdict);
        }

        [Test]
        public void NeedsBuffBranch_Winnable()
        {
            var phase = Phase(type: LevelType.Boss);
            Add(phase, "buff", Buff(1000));
            Add(phase, "b", Boss(1000));
            Link(phase, "s", "buff");
            Link(phase, "s", "b");

            var result = LevelWinCheck.Run(MakeLevel(100, phase), _config, 50, 1);

            Assert.AreEqual(WinVerdict.Winnable, result.Verdict);
        }
    }
}
