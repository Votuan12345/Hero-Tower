using System;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Entities;
using HeroTower.Level;
using HeroTower.Relic;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static HeroTower.Tests.PowerBalancer.BalanceTestLevels;

namespace HeroTower.Tests.PowerBalancer
{
    public class BalanceApplyTests
    {
        private const string Folder = "Assets/_Game/Scripts/ToolEditor/Editor/Tests/PowerBalancer/Temp";
        private LevelConfigSO _config;
        private EnemyDataSO _enemy;

        [SetUp]
        public void SetUp()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/_Game/Scripts/ToolEditor/Editor/Tests/PowerBalancer", "Temp");

            _enemy = ScriptableObject.CreateInstance<EnemyDataSO>();
            _enemy.power = 10;
            AssetDatabase.CreateAsset(_enemy, Folder + "/Enemy.asset");

            _config = ScriptableObject.CreateInstance<LevelConfigSO>();
            _config.playerStartPower = 10;
            _config.playerStartNodeId = "s";
            var a = new NodeSpawnConfig { nodeId = "a" };
            a.entities.Add(new EntityEntry { data = _enemy });
            a.entities.Add(new EntityEntry { data = _enemy });
            var b = new NodeSpawnConfig { nodeId = "b" };
            b.entities.Add(new EntityEntry { data = _enemy });
            _config.spawnConfigs.Add(a);
            _config.spawnConfigs.Add(b);
            AssetDatabase.CreateAsset(_config, Folder + "/Level.asset");
        }

        [TearDown]
        public void TearDown() => AssetDatabase.DeleteAsset(Folder);

        // Draft khớp asset: node a (2 enemy, spawn 0), node b (1 enemy, spawn 1).
        private BalanceLevel Draft()
        {
            var phase = Phase();
            phase.Config = _config;
            var a = Add(phase, "a", Enemy(10), Enemy(10));
            a.SpawnConfigIndex = 0;
            a.Entities[1].SpawnIndex = 1;
            var b = Add(phase, "b", Enemy(10));
            b.SpawnConfigIndex = 1;
            var level = MakeLevel(10, phase);
            level.Root = _config;
            return level;
        }

        private static string Fingerprint(BalanceLevel level) => BalanceApply.Fingerprint(level.Root, level.Database);

        [Test]
        public void Apply_WritesOnlyChangedUnlocked()
        {
            var draft = Draft();
            var print = Fingerprint(draft);
            draft.Phases[0].Nodes["a"].Entities[0].Value = 30;
            draft.Phases[0].Nodes["b"].Entities[0].Value = 40;
            draft.Phases[0].Nodes["b"].Entities[0].Locked = true;

            int written = BalanceApply.Apply(draft, print, null);

            Assert.AreEqual(1, written);
            Assert.AreEqual(30, _config.spawnConfigs[0].entities[0].powerOverride);
            Assert.AreEqual(-1, _config.spawnConfigs[0].entities[1].powerOverride);
            Assert.AreEqual(-1, _config.spawnConfigs[1].entities[0].powerOverride);
            Assert.AreEqual(30, draft.Phases[0].Nodes["a"].Entities[0].Current);
        }

        [Test]
        public void Apply_MultiEntityNode_WritesEachEntry()
        {
            var draft = Draft();
            var print = Fingerprint(draft);
            draft.Phases[0].Nodes["a"].Entities[0].Value = 15;
            draft.Phases[0].Nodes["a"].Entities[1].Value = 25;

            BalanceApply.Apply(draft, print, "0:a");

            Assert.AreEqual(15, _config.spawnConfigs[0].entities[0].powerOverride);
            Assert.AreEqual(25, _config.spawnConfigs[0].entities[1].powerOverride);
        }

        [Test]
        public void Apply_OnlyNode_LeavesOthers()
        {
            var draft = Draft();
            var print = Fingerprint(draft);
            draft.Phases[0].Nodes["a"].Entities[0].Value = 15;
            draft.Phases[0].Nodes["b"].Entities[0].Value = 25;

            BalanceApply.Apply(draft, print, "0:b");

            Assert.AreEqual(-1, _config.spawnConfigs[0].entities[0].powerOverride);
            Assert.AreEqual(25, _config.spawnConfigs[1].entities[0].powerOverride);
        }

        [Test]
        public void Apply_Undo_RestoresOverride()
        {
            var draft = Draft();
            var print = Fingerprint(draft);
            draft.Phases[0].Nodes["b"].Entities[0].Value = 77;

            BalanceApply.Apply(draft, print, null);
            Undo.PerformUndo();

            Assert.AreEqual(-1, _config.spawnConfigs[1].entities[0].powerOverride);
        }

        [Test]
        public void Apply_SourceChanged_Throws()
        {
            var draft = Draft();
            var print = Fingerprint(draft);
            _config.playerStartPower = 99;
            draft.Phases[0].Nodes["b"].Entities[0].Value = 77;

            Assert.Throws<InvalidOperationException>(() => BalanceApply.Apply(draft, print, null));
            Assert.AreEqual(-1, _config.spawnConfigs[1].entities[0].powerOverride);
        }

        [Test]
        public void Apply_ValueBelowOne_Throws_NothingWritten()
        {
            var draft = Draft();
            var print = Fingerprint(draft);
            draft.Phases[0].Nodes["a"].Entities[0].Value = 50;
            draft.Phases[0].Nodes["b"].Entities[0].Value = 0;

            Assert.Throws<InvalidOperationException>(() => BalanceApply.Apply(draft, print, null));
            Assert.AreEqual(-1, _config.spawnConfigs[0].entities[0].powerOverride);
        }

        // SO gián tiếp (item → weaponData) cũng nằm trong fingerprint: đổi weapon → Apply bị chặn.
        [Test]
        public void Fingerprint_IncludesTransitiveSo()
        {
            var weapon = ScriptableObject.CreateInstance<WeaponDataSO>();
            weapon.weaponType = WeaponType.Bow;
            AssetDatabase.CreateAsset(weapon, Folder + "/Weapon.asset");
            var item = ScriptableObject.CreateInstance<ItemDataSO>();
            item.weaponData = weapon;
            AssetDatabase.CreateAsset(item, Folder + "/Item.asset");
            _config.spawnConfigs[1].entities.Add(new EntityEntry { data = item });

            var draft = Draft();
            var print = Fingerprint(draft);
            weapon.weaponType = WeaponType.Sword;

            Assert.AreNotEqual(print, Fingerprint(draft));
        }

        // Undo Save Pool: chỉ bỏ gán relicPoolOverride, file pool vẫn hợp lệ (không để lại asset hỏng).
        [Test]
        public void SavePool_Undo_UnassignsAndKeepsValidAsset()
        {
            var relic = ScriptableObject.CreateInstance<PowerBoostRelicSO>();
            relic.relicId = "boost";
            AssetDatabase.CreateAsset(relic, Folder + "/Relic.asset");
            var draft = Draft();
            draft.Pool.Add(relic);
            var print = Fingerprint(draft);

            var pool = BalanceApply.SavePool(draft, print, Folder + "/Pool.asset");
            string path = AssetDatabase.GetAssetPath(pool);
            Assert.AreEqual(pool, _config.relicPoolOverride);

            Undo.PerformUndo();

            Assert.IsNull(_config.relicPoolOverride);
            var loaded = AssetDatabase.LoadAssetAtPath<RelicPoolSO>(path);
            Assert.IsTrue(loaded != null, "File pool phải còn đọc được sau Undo");
            Assert.AreEqual(1, loaded.Relics.Count);
        }

        [Test]
        public void Export_ContainsLimitsAndRoutes()
        {
            var draft = Draft();
            var config = BalanceConfigSO.CreateDefault();
            try
            {
                var report = BalanceScenarioRunner.Summarize(new BalanceScenario { Label = "Baseline" }, new System.Collections.Generic.List<BalanceRunResult>
                {
                    WinThrough("a")
                }, config);
                var analysis = new BalanceAnalysis { Baseline = report };
                var issues = new BalanceIssues();
                issues.Limit("Teleport bị bỏ qua");

                string json = BalanceExport.ToJson(new BalanceSettings(), draft, analysis, new System.Collections.Generic.List<BalanceWarning>(), issues);

                StringAssert.Contains("Teleport bị bỏ qua", json);
                StringAssert.Contains("s>a", json);
                StringAssert.Contains("0:b", json);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Export_IncludesTargetBlock()
        {
            var draft = Draft();
            var target = new BalanceTargetResult { Mode = BalanceTargetMode.Level, LevelTarget = 550000, LevelAchieved = 548000, Passed = true };
            target.Phases.Add(new BalancePhaseTargetResult { Phase = 1, Target = 50000, Achieved = 49800, Passed = true });

            string json = BalanceExport.ToJson(new BalanceSettings(), draft, null, new System.Collections.Generic.List<BalanceWarning>(), new BalanceIssues(), target);
            string none = BalanceExport.ToJson(new BalanceSettings(), draft, null, new System.Collections.Generic.List<BalanceWarning>(), new BalanceIssues());

            StringAssert.Contains("\"levelTarget\": 550000", json);
            StringAssert.Contains("\"achieved\": 49800", json);
            StringAssert.Contains("\"targetMode\": \"Level\"", json);
            StringAssert.DoesNotContain("\"achieved\"", none);
        }

        // Compare Bomber có danh sách riêng — không ghi đè kết quả Compare caps.
        [Test]
        public void Export_BomberAndCapReportsKeptSeparately()
        {
            var draft = Draft();
            var config = BalanceConfigSO.CreateDefault();
            try
            {
                BalanceScenarioReport Report(string label) => BalanceScenarioRunner.Summarize(new BalanceScenario { Label = label },
                    new System.Collections.Generic.List<BalanceRunResult> { WinThrough("a") }, config);

                var analysis = new BalanceAnalysis { Baseline = Report("Baseline") };
                analysis.CapReports.Add(Report("Relic tối đa 3"));
                analysis.BombReports.Add(Report("Bomber: né"));

                string json = BalanceExport.ToJson(new BalanceSettings(), draft, analysis, new System.Collections.Generic.List<BalanceWarning>(), new BalanceIssues());

                StringAssert.Contains("Relic tối đa 3", json);
                StringAssert.Contains("Bomber: né", json);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        private static BalanceRunResult WinThrough(string node)
        {
            var result = new BalanceRunResult { Won = true, FinalPower = 50 };
            result.Signature.SetPath(0, new[] { "s", node });
            return result;
        }
    }
}
