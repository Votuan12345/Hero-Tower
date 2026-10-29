using HeroTower.Editor.LevelGenerator;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.LevelGenerator
{
    public class GenConfigTests
    {
        private LevelGeneratorConfigSO _cfg;

        [SetUp]
        public void SetUp() => _cfg = ScriptableObject.CreateInstance<LevelGeneratorConfigSO>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_cfg);

        [Test]
        public void Knobs_DefaultsMatchSpec()
        {
            Assert.AreEqual(0.80f, _cfg.Knobs(GenDifficulty.Normal).gate, 1e-5f);
            Assert.AreEqual(1.03f, _cfg.Knobs(GenDifficulty.Hard).margin, 1e-5f);
            Assert.AreEqual(new Vector2(20, 40), _cfg.Knobs(GenDifficulty.Easy).scoreBand);
            Assert.AreEqual(new Vector2(54, 65), _cfg.Knobs(GenDifficulty.VeryHard).scoreBand);
        }

        [Test]
        public void FillDefaults_FindsGoblinSet()
        {
            _cfg.FillDefaults();

            var goblin = _cfg.Theme(EnemyTheme.Goblin);
            Assert.AreEqual("Enemy_Goblin_1", goblin.tier1.name);
            Assert.AreEqual("Boss_Goblin", goblin.boss.name);
            Assert.AreEqual("RangeEnemy_Goblin", goblin.range.name);
            Assert.AreEqual("Enemy_Goblin_Bomber", goblin.bomber.name);
            Assert.AreEqual("Door_Theme1", goblin.door.name);
            Assert.AreEqual("Boom", _cfg.bombTrap.name);
            Assert.AreEqual(6, _cfg.teleportPairs.Count);
            Assert.AreEqual("TeleportGate_1.2", _cfg.teleportPairs[1].name);
            Assert.AreEqual(9, _cfg.buffItems.Count);
            Assert.IsNotNull(_cfg.unlockDb);
            Assert.IsNotNull(_cfg.balanceConfig);
            Assert.IsNotNull(_cfg.referenceMap);
        }
    }
}
