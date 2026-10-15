using System.Collections.Generic;
using System.Linq;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Entities;
using HeroTower.Relic;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static HeroTower.Tests.PowerBalancer.BalanceTestLevels;

namespace HeroTower.Tests.PowerBalancer
{
    public class BalanceRelicSessionTests
    {
        private readonly List<Object> _assets = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in _assets)
            {
                if (asset != null)
                    Object.DestroyImmediate(asset);
            }

            _assets.Clear();
        }

        private T So<T>(string relicId = null) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            if (asset is RelicDataSO relic)
                relic.relicId = relicId ?? typeof(T).Name;
            _assets.Add(asset);
            return asset;
        }

        private BalanceRelicSession Session(params RelicDataSO[] relics)
        {
            var session = new BalanceRelicSession(100, 10, 5);
            foreach (var relic in relics)
                session.Acquire(relic);
            return session;
        }

        private static readonly System.Func<EnemyEnergyTier, int> NoEnergy = _ => 0;

        private static bool Kill(BalanceRelicSession session, int power, KillSource source = KillSource.Combat) =>
            session.Combat(new[] { Enemy(power) }, NoEnergy, () => 0, source);

        private static bool Items(BalanceRelicSession session, params BalanceEntity[] items) =>
            session.Items(items, "n", out _);

        private BalanceEntity WeaponBuff(int value)
        {
            var data = So<ItemDataSO>();
            data.itemType = ItemType.Buff;
            data.weaponData = So<WeaponDataSO>();
            var item = Buff(value);
            item.Data = data;
            item.IsWeapon = true;
            return item;
        }

        [Test]
        public void PowerBoost_UsesRuntimeConfig() => Assert.AreEqual(250, Session(So<PowerBoostRelicSO>()).Power);

        [Test]
        public void AcquisitionOrder_ChangesReward()
        {
            var a = Session(So<PowerGrowthRelicSO>(), So<FirstBloodRelicSO>());
            Kill(a, 10);
            var b = Session(So<FirstBloodRelicSO>(), So<PowerGrowthRelicSO>());
            Kill(b, 10);

            Assert.AreEqual(140, a.Power);
            Assert.AreEqual(130, b.Power);
        }

        [Test]
        public void EqualPower_Loses() => Assert.IsFalse(Kill(new BalanceRelicSession(10, 10, 5), 10));

        [Test]
        public void FirstBlood_ResetsAtPhase()
        {
            var session = Session(So<FirstBloodRelicSO>());
            Kill(session, 10);
            Kill(session, 10);
            session.EnterPhase(1);
            Kill(session, 10);

            Assert.AreEqual(150, session.Power);
        }

        [Test]
        public void ForbiddenDebt_DistinctNodes_CarriesAcrossPhases_ClampsToOne()
        {
            var debt = Session(So<ForbiddenPowerRelicSO>());
            debt.NodeInteracted("a");
            debt.NodeInteracted("a");
            debt.NodeInteracted("b");
            debt.Settle();
            Assert.AreEqual(200, debt.Power);

            debt.EnterPhase(1);
            debt.NodeInteracted("a");
            debt.NodeInteracted("b");
            debt.NodeInteracted("c");
            debt.Settle();
            Assert.AreEqual(1, debt.Power);

            debt.Settle();
            Assert.AreEqual(1, debt.Power);
        }

        [Test]
        public void LuckyStep_DoublesNegativeFifthNode()
        {
            var lucky = Session(So<LuckyStepRelicSO>());
            for (int i = 0; i < 4; i++)
                Items(lucky, Buff(1));
            Items(lucky, Debuff(10));

            Assert.AreEqual(84, lucky.Power);
        }

        [Test]
        public void ItemAmplifier_BeforeBoomMaster()
        {
            var bomb = Session(So<ItemAmplifierRelicSO>(), So<BoomMasterRelicSO>());
            var trap = Debuff(10);
            trap.IsBombTrap = true;
            Items(bomb, trap);

            Assert.AreEqual(115, bomb.Power);
        }

        [Test]
        public void RiskRebound_ArmsAfterLoss()
        {
            var rebound = Session(So<RiskReboundRelicSO>());
            Items(rebound, Debuff(5));
            Kill(rebound, 10);

            Assert.AreEqual(115, rebound.Power);
        }

        [Test]
        public void WeaponChain_UsesReceipt()
        {
            var chain = Session(So<WeaponChainRelicSO>());
            Items(chain, WeaponBuff(20));
            Kill(chain, 10);

            Assert.AreEqual(135, chain.Power);
        }

        [Test]
        public void LastResort_CostThenReward_ChargeConsumed()
        {
            var session = Session(So<LastResortRelicSO>());

            Assert.IsTrue(Kill(session, 200, KillSource.LastResort));
            Assert.AreEqual(250, session.Power);
            Assert.IsNull(session.Run.FindPendingCharged());
        }

        // Runtime nhân bằng float: Power sát int.MaxValue × 1 làm tròn lên 2^31 → phải báo tràn, không thành Power âm.
        [Test]
        public void Items_MultiplierFloatRoundingNearMax_Overflow()
        {
            var session = new BalanceRelicSession(2147483600, 10, 0);

            Assert.Throws<System.OverflowException>(() => session.Items(new[] { Multiplier(1) }, "n", out _));
        }

        // PlayerInteractionHandler.CollectItems: node Power tính theo giá trị SO (itemData.value ≠ 0 hoặc weapon),
        // không theo giá trị override → item SO value 0 nhưng override 5 không đếm Lucky Step.
        [Test]
        public void Items_CommitGating_UsesSoValue()
        {
            var data = So<ItemDataSO>();
            data.itemType = ItemType.Buff;
            data.value = 0;
            var session = Session(So<LuckyStepRelicSO>());

            for (int i = 0; i < 4; i++)
            {
                var item = Buff(5);
                item.Data = data;
                Assert.IsTrue(Items(session, item));
            }

            Kill(session, 10);

            Assert.AreEqual(100 + 4 * 5 + 10, session.Power);
        }

        // BoosterManager.ExecuteDivineSwordAsync: Last Resort preview reward từng enemy (khác combat thường: 1 lần trên tổng).
        [Test]
        public void LastResort_MultiEnemy_PreviewPerEnemy()
        {
            var session = Session(So<LastResortRelicSO>(), So<PowerGrowthRelicSO>());

            Assert.IsTrue(session.Combat(new[] { Enemy(200), Enemy(300) }, NoEnergy, () => 0, KillSource.LastResort));

            // 100 − 50% = 50; mỗi enemy preview riêng với kill thứ 1 → +10 mỗi con.
            Assert.AreEqual(50 + 210 + 310, session.Power);
        }

        // Last Resort: player đi vào node mục tiêu (không tương tác) → node phía sau tới được kể cả khi không đi xuyên node đã xử lý.
        [Test]
        public void Simulator_LastResort_MovesPlayerIntoTarget()
        {
            var level = LastResortLevel(out var second);
            Add(second, "b", Enemy(1000));
            Add(second, "end", Of(BalanceEntityKind.EndRoom));
            Chain(second, "s", "buff", "b", "end");

            var result = RunForced(level, traverseCleared: false);

            Assert.IsTrue(result.Won, result.Reason);
            Assert.IsTrue(result.Trace.Exists(t => t.Effects.Contains("Last Resort")));
        }

        // Node mục tiêu có Princess → SaveTheGirlState ngay sau khi hạ, không cần bước tới node.
        [Test]
        public void Simulator_LastResort_PrincessNode_WinsImmediately()
        {
            var level = LastResortLevel(out var second);
            Add(second, "b", Enemy(1000), Of(BalanceEntityKind.Princess));
            Chain(second, "s", "buff", "b");

            var result = RunForced(level, traverseCleared: true);

            Assert.IsTrue(result.Won, result.Reason);
            Assert.IsFalse(result.Trace.Exists(t => t.NodeKey == "1:b"), string.Join(" | ", result.Trace.Select(t => t.NodeKey + t.Effects)));
        }

        private BalanceLevel LastResortLevel(out BalancePhase second)
        {
            var database = So<RelicDatabaseSO>();
            var serialized = new SerializedObject(database);
            serialized.FindProperty("maxEnergy").intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var first = Phase(0);
            Add(first, "e", Enemy(5));
            Add(first, "g", Of(BalanceEntityKind.Princess));
            Add(first, "exit", Of(BalanceEntityKind.PhaseDoor));
            Chain(first, "s", "e", "g", "exit");
            second = Phase(1);
            Add(second, "buff", Buff(1));

            var level = MakeLevel(100, first, second);
            level.Database = database;
            level.Pool.AddRange(new RelicDataSO[] { So<LastResortRelicSO>("lr1"), So<LastResortRelicSO>("lr2"), So<LastResortRelicSO>("lr3") });
            return level;
        }

        private static BalanceRunResult RunForced(BalanceLevel level, bool traverseCleared)
        {
            var config = BalanceConfigSO.CreateDefault();
            try
            {
                var options = new BalanceRunOptions
                {
                    Policy = BalancePolicy.Sensible, TraverseCleared = traverseCleared, RelicCap = 5, ForcedPicks = new[] { "lr1" }
                };
                return BalanceRunSimulator.Run(level, options, config, new System.Random(4));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Energy_FewerThanThreeEligible_NoPopup_FullRingRetries_OverflowDiscarded()
        {
            var energy = new RelicRunState(10, 5);
            energy.GainEnergy(12, () => 2);
            Assert.AreEqual(10, energy.Energy);
            Assert.IsFalse(energy.HasPendingPopup);

            energy.GainEnergy(1, () => 3);
            Assert.IsTrue(energy.HasPendingPopup);

            energy.OnRelicChosen();
            Assert.AreEqual(0, energy.Energy);
        }

        [Test]
        public void Sacrifice_UsesRuntimeModifier()
        {
            var weaken = (IRelicEnemyPowerEffect)So<PowerSacrificeRelicSO>().CreateRuntime();

            Assert.AreEqual(16, weaken.ModifyEnemyPower(31));
        }

        [Test]
        public void RewardRoom_OrderAndNoItemAmplifier()
        {
            var room = new BalanceEntity { Kind = BalanceEntityKind.RewardRoom };
            room.Rewards.Add(new RewardRoomRewardEntry { rewardType = RewardRoomRewardType.Power, powerMode = RewardRoomPowerMode.Add, value = 10 });
            room.Rewards.Add(new RewardRoomRewardEntry { rewardType = RewardRoomRewardType.Power, powerMode = RewardRoomPowerMode.Multiply, value = 2 });
            var session = Session(So<ItemAmplifierRelicSO>());

            session.RewardRoom(room, "room", out _);

            Assert.AreEqual(220, session.Power);
        }

        [Test]
        public void Bomber_RespectsBoomMaster()
        {
            var session = Session(So<BoomMasterRelicSO>());
            session.ApplyDamage(30, true);

            Assert.AreEqual(130, session.Power);
        }

        [Test]
        public void MultiEnemyKill_CommitsPerEnemy_EnergyPerEnemy()
        {
            var session = new BalanceRelicSession(100, 10, 5);

            session.Combat(new[] { Enemy(10), Enemy(20) }, _ => 1, () => 0, KillSource.Combat);

            Assert.AreEqual(130, session.Power);
            Assert.AreEqual(2, session.Run.Energy);
        }

        [Test]
        public void AmbushKill_ZeroReward_EnergyOnly()
        {
            var session = Session(So<PowerGrowthRelicSO>());
            var ambush = new BalanceEntity { Kind = BalanceEntityKind.Ambush, AmbushPower = 40, Tier = EnemyEnergyTier.II };

            session.AmbushKill(ambush, tier => tier == EnemyEnergyTier.II ? 2 : 0, () => 0);

            Assert.AreEqual(100, session.Power);
            Assert.AreEqual(2, session.Run.Energy);
        }

        private BalanceLevel RelicLevel(out RelicDataSO[] pool)
        {
            pool = new RelicDataSO[] { So<PowerBoostRelicSO>("boost"), So<FirstBloodRelicSO>("first"), So<KillComboRelicSO>("combo") };
            var database = So<RelicDatabaseSO>();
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
            level.Pool.AddRange(pool);
            return level;
        }

        private static BalanceRunResult RunRelic(BalanceLevel level, int cap, string decline = null)
        {
            var config = BalanceConfigSO.CreateDefault();
            try
            {
                var options = new BalanceRunOptions { Policy = BalancePolicy.Sensible, TraverseCleared = true, RelicCap = cap, DeclineRelicId = decline };
                return BalanceRunSimulator.Run(level, options, config, new System.Random(4));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Simulator_PopupAcquiresRelic()
        {
            var result = RunRelic(RelicLevel(out _), 5);

            Assert.IsTrue(result.Won, result.Reason);
            Assert.AreEqual(1, result.Relics.Count);
            CollectionAssert.AreEqual(result.Relics, result.Signature.Relics);
        }

        [Test]
        public void Simulator_DeclineRelic_SkipsThatPopup()
        {
            var result = RunRelic(RelicLevel(out _), 5, "first");

            Assert.IsTrue(result.Won, result.Reason);
            CollectionAssert.IsEmpty(result.Relics);
        }

        [Test]
        public void Simulator_RelicCapZero_NoEnergy()
        {
            var result = RunRelic(RelicLevel(out _), 0);

            CollectionAssert.IsEmpty(result.Relics);
            Assert.IsTrue(result.Trace.All(t => t.Energy == 0));
        }

        [Test]
        public void Eligibility_UsesOnlyNextPhaseMechanics()
        {
            var database = So<RelicDatabaseSO>();
            var serialized = new SerializedObject(database);
            serialized.FindProperty("maxEnergy").intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var pool = new RelicDataSO[] { So<PowerBoostRelicSO>("a"), So<PowerBoostRelicSO>("b"), So<PowerBoostRelicSO>("c") };
            foreach (var relic in pool)
                relic.requiredMechanic = RelicMechanic.Bomb;

            var phases = new BalancePhase[3];
            for (int p = 0; p < 3; p++)
            {
                phases[p] = Phase(p);
                var enemy = Enemy(1);
                enemy.Data = p == 2 ? So<BomberDataSO>() : So<EnemyDataSO>();
                Add(phases[p], "e", enemy);
                Add(phases[p], "g", Of(BalanceEntityKind.Princess));
                if (p < 2)
                {
                    Add(phases[p], "exit", Of(BalanceEntityKind.PhaseDoor));
                    Chain(phases[p], "s", "e", "g", "exit");
                }
                else
                {
                    Chain(phases[p], "s", "e", "g");
                }
            }

            var level = MakeLevel(100, phases);
            level.Database = database;
            level.Pool.AddRange(pool);

            var result = RunRelic(level, 5);

            Assert.AreEqual(1, result.Relics.Count);
            var popupStep = result.Trace.Single(t => t.Effects.Contains("Popup"));
            Assert.AreEqual(1, popupStep.Phase);
        }

        [Test]
        public void Simulator_ForcedPicks_ReplayPicksAndDeclineOne()
        {
            var level = TwoPopupLevel();
            var config = BalanceConfigSO.CreateDefault();
            try
            {
                var options = new BalanceRunOptions { Policy = BalancePolicy.Sensible, TraverseCleared = true, RelicCap = 5 };
                var original = BalanceRunSimulator.Run(level, options, config, new System.Random(3));
                Assert.AreEqual(2, original.Relics.Count);

                options.Replay = original.Trace.Select(t => t.NodeKey).ToList();
                options.ForcedPicks = original.Relics;
                options.DeclinePopupIndex = 0;
                var counterfactual = BalanceRunSimulator.Run(level, options, config, new System.Random(999));

                CollectionAssert.AreEqual(new[] { original.Relics[1] }, counterfactual.Relics);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Analyze_NoOpRelics_ZeroMeanGain()
        {
            var level = TwoPopupLevel();
            var config = BalanceConfigSO.CreateDefault();
            try
            {
                var scenario = new BalanceScenario
                {
                    Label = "relic",
                    Runs = 60,
                    Seed = 5,
                    Options = new BalanceRunOptions { Policy = BalancePolicy.Sensible, TraverseCleared = true, RelicCap = 5 }
                };
                var report = BalanceScenarioRunner.Run(level, scenario, config, null);
                var baseline = BalanceScenarioRunner.Run(level, BalanceScenarioRunner.Baseline(new BalanceSettings { runs = 10 }), config, null);

                var impacts = BalanceRelicAnalyzer.Analyze(level, report, baseline, config, null);

                foreach (var impact in impacts.Where(i => i.RelicId != "boost"))
                    Assert.AreEqual(0d, impact.MeanGain, 1e-9, impact.RelicId);
                Assert.Greater(impacts.Single(i => i.RelicId == "boost").MeanGain, 1.0);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        private BalanceLevel GatedLevel(int bigPower, bool killInPhase2, params RelicDataSO[] pool)
        {
            var database = So<RelicDatabaseSO>();
            var serialized = new SerializedObject(database);
            serialized.FindProperty("maxEnergy").intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var first = Phase(0);
            Add(first, "e", Enemy(5));
            Add(first, "g", Of(BalanceEntityKind.Princess));
            Add(first, "exit", Of(BalanceEntityKind.PhaseDoor));
            Chain(first, "s", "e", "g", "exit");
            var second = Phase(1);
            Add(second, "big", Enemy(bigPower));
            Add(second, "g", Of(BalanceEntityKind.Princess));
            if (killInPhase2)
            {
                Add(second, "e2", Enemy(5));
                Chain(second, "s", "e2", "big", "g");
            }
            else
            {
                Chain(second, "s", "big", "g");
            }

            var level = MakeLevel(100, first, second);
            level.Database = database;
            level.Pool.AddRange(pool);
            return level;
        }

        private static BalanceScenarioReport RelicRun(BalanceLevel level, BalanceConfigSO config, int runs) =>
            BalanceScenarioRunner.Run(level, new BalanceScenario
            {
                Label = "relic",
                Runs = runs,
                Seed = 7,
                Options = new BalanceRunOptions { Policy = BalancePolicy.Sensible, TraverseCleared = true, RelicCap = 3 }
            }, config, null);

        [Test]
        public void RelicRoutes_SamePathDifferentDecisiveRelic_CountsSeparately()
        {
            var level = GatedLevel(200, false, So<PowerBoostRelicSO>("a"), So<PowerBoostRelicSO>("b"), So<PowerBoostRelicSO>("c"));
            var config = BalanceConfigSO.CreateDefault();
            try
            {
                var baseline = BalanceScenarioRunner.Run(level, BalanceScenarioRunner.Baseline(new BalanceSettings { runs = 20 }), config, null);
                var relic = RelicRun(level, config, 90);

                Assert.AreEqual(0, baseline.Wins);
                Assert.AreEqual(3, relic.MainRoutes.Count);
                Assert.AreEqual(3, BalanceDifficultyEvaluator.RelicContributedRoutes(baseline, new[] { relic }).Count);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void ForcedPicks_ExtraPopupBeyondOriginal_TakesNothing_NotBroken()
        {
            var level = GatedLevel(250, true,
                So<PowerBoostRelicSO>("boost"), So<KillComboRelicSO>("combo"), So<LuckyStepRelicSO>("lucky"), So<WeaponChainRelicSO>("chain"));
            var config = BalanceConfigSO.CreateDefault();
            try
            {
                var options = new BalanceRunOptions { Policy = BalancePolicy.Sensible, TraverseCleared = true, RelicCap = 3 };
                var rng = new System.Random(7);
                BalanceRunResult win = null;
                for (int i = 0; i < 200 && win == null; i++)
                {
                    var run = BalanceRunSimulator.Run(level, options, config, rng);
                    if (run.Won && run.Relics.Count == 2 && run.Relics[1] == "boost")
                        win = run;
                }

                Assert.IsNotNull(win);
                options.Replay = win.Trace.Select(t => t.NodeKey).ToList();
                options.ForcedPicks = win.Relics;
                options.DeclinePopupIndex = 0;

                var counterfactual = BalanceRunSimulator.Run(level, options, config, new System.Random(1));

                Assert.IsTrue(counterfactual.Won, counterfactual.Reason);
                CollectionAssert.AreEqual(new[] { "boost" }, counterfactual.Relics);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void RelicRoutes_NonDecisiveRelicsCollapsed()
        {
            var level = GatedLevel(250, true,
                So<PowerBoostRelicSO>("boost"), So<KillComboRelicSO>("combo"), So<LuckyStepRelicSO>("lucky"), So<WeaponChainRelicSO>("chain"));
            var config = BalanceConfigSO.CreateDefault();
            try
            {
                var baseline = BalanceScenarioRunner.Run(level, BalanceScenarioRunner.Baseline(new BalanceSettings { runs = 20 }), config, null);
                var relic = RelicRun(level, config, 120);

                Assert.Greater(relic.Wins, 0);
                Assert.AreEqual(1, relic.MainRoutes.Count + relic.MinorRoutes.Count);
                StringAssert.Contains("boost", relic.MainRoutes[0].Key);
                StringAssert.DoesNotContain("combo", relic.MainRoutes[0].Key);
                Assert.AreEqual(1, BalanceDifficultyEvaluator.RelicContributedRoutes(baseline, new[] { relic }).Count);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        // 2 phase, 2 lần giết (2 popup), pool 1 relic có hiệu ứng + 3 relic không tác dụng trên map ngắn này.
        private BalanceLevel TwoPopupLevel()
        {
            var database = So<RelicDatabaseSO>();
            var serialized = new SerializedObject(database);
            serialized.FindProperty("maxEnergy").intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var first = Phase(0);
            Add(first, "e", Enemy(5));
            Add(first, "g", Of(BalanceEntityKind.Princess));
            Add(first, "exit", Of(BalanceEntityKind.PhaseDoor));
            Chain(first, "s", "e", "g", "exit");
            var second = Phase(1);
            Add(second, "e", Enemy(5));
            Add(second, "g", Of(BalanceEntityKind.Princess));
            Chain(second, "s", "e", "g");

            var level = MakeLevel(100, first, second);
            level.Database = database;
            level.Pool.AddRange(new RelicDataSO[]
            {
                So<PowerBoostRelicSO>("boost"), So<KillComboRelicSO>("combo"), So<LuckyStepRelicSO>("lucky"), So<WeaponChainRelicSO>("chain")
            });
            return level;
        }

        [Test]
        public void Simulator_PowerSacrifice_WeakensReachableEnemies()
        {
            var database = So<RelicDatabaseSO>();
            var serialized = new SerializedObject(database);
            serialized.FindProperty("maxEnergy").intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var pool = new RelicDataSO[] { So<PowerSacrificeRelicSO>("a"), So<PowerSacrificeRelicSO>("b"), So<PowerSacrificeRelicSO>("c") };

            var first = Phase(0);
            Add(first, "e", Enemy(5));
            Add(first, "big", Enemy(130));
            Add(first, "g", Of(BalanceEntityKind.Princess));
            Add(first, "exit", Of(BalanceEntityKind.PhaseDoor));
            Chain(first, "s", "e", "big", "g", "exit");
            var second = Phase(1);
            Add(second, "g", Of(BalanceEntityKind.Princess));
            Chain(second, "s", "g");
            var level = MakeLevel(100, first, second);
            level.Database = database;
            level.Pool.AddRange(pool);

            var result = RunRelic(level, 1);

            // 100 + 5 = 105 → -20% = 84; big 130 → 65 → thắng được.
            Assert.IsTrue(result.Won, result.Reason);
            Assert.AreEqual(84 + 65, result.FinalPower);
            Assert.AreEqual(130, level.Phases[0].Nodes["big"].Entities[0].Value, "level gốc không đổi");
        }
    }
}
