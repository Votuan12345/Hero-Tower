using System.Linq;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Entities;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEngine;
using static HeroTower.Tests.PowerBalancer.BalanceTestLevels;

namespace HeroTower.Tests.PowerBalancer
{
    public class BalanceRunSimulatorTests
    {
        private BalanceConfigSO _config;

        [SetUp]
        public void SetUp() => _config = BalanceConfigSO.CreateDefault();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        private BalanceRunResult Run(BalanceLevel level, BalancePolicy policy = BalancePolicy.Sensible, int seed = 1,
            bool claimRv = false, string onlyRv = null, BalanceBombScenario bomb = BalanceBombScenario.TakeHitAfterCombat)
        {
            var options = new BalanceRunOptions
            {
                Policy = policy,
                TraverseCleared = true,
                ClaimAllRv = claimRv,
                OnlyRvKey = onlyRv,
                Bomb = bomb
            };
            return BalanceRunSimulator.Run(level, options, _config, new System.Random(seed));
        }

        [Test]
        public void Combat_EqualPower_Loses()
        {
            var phase = Phase();
            Add(phase, "e", Enemy(100));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "e", "end");

            var result = Run(MakeLevel(100, phase), BalancePolicy.Random);

            Assert.IsFalse(result.Won);
            Assert.AreEqual(BalanceRunSimulator.ReasonCombatLost, result.Reason);
        }

        [Test]
        public void Combat_MultiEnemyNode_UsesTotalPower()
        {
            var phase = Phase();
            Add(phase, "e", Enemy(30), Enemy(20));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "e", "end");

            var result = Run(MakeLevel(60, phase));

            Assert.IsTrue(result.Won, result.Reason);
            Assert.AreEqual(110, result.FinalPower);
        }

        [Test]
        public void BossPrincessNode_WinsLevel_SaveTheGirl()
        {
            var phase = Phase(type: LevelType.SaveTheGirl);
            Add(phase, "g", Boss(50), Of(BalanceEntityKind.Princess));
            Chain(phase, "s", "g");

            var result = Run(MakeLevel(60, phase));

            Assert.IsTrue(result.Won, result.Reason);
            Assert.AreEqual(110, result.FinalPower);
        }

        [Test]
        public void Ambush_WithSword_NoLoss()
        {
            var phase = Phase();
            var sword = Buff(5);
            sword.IsWeapon = true;
            sword.IsSword = true;
            Add(phase, "w", sword);
            Add(phase, "a", new BalanceEntity { Kind = BalanceEntityKind.Ambush, AmbushPower = 40 });
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "w", "a", "end");

            var result = Run(MakeLevel(100, phase));

            Assert.IsTrue(result.Won, result.Reason);
            Assert.AreEqual(105, result.FinalPower);
        }

        [Test]
        public void Ambush_WithoutSword_LosesAmbushPower()
        {
            var phase = Phase();
            Add(phase, "a", new BalanceEntity { Kind = BalanceEntityKind.Ambush, AmbushPower = 40 });
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "a", "end");

            var result = Run(MakeLevel(100, phase));

            Assert.IsTrue(result.Won, result.Reason);
            Assert.AreEqual(60, result.FinalPower);
        }

        [Test]
        public void Ambush_Lethal_LosesRun()
        {
            var phase = Phase();
            Add(phase, "a", new BalanceEntity { Kind = BalanceEntityKind.Ambush, AmbushPower = 100 });
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "a", "end");

            var result = Run(MakeLevel(100, phase), BalancePolicy.Random);

            Assert.IsFalse(result.Won);
            Assert.AreEqual(BalanceRunSimulator.ReasonAmbush, result.Reason);
        }

        // Runtime SetWeapon thay vũ khí: Reward Room cho Bow thì bỏ kiếm → phục kích sau đó trừ Power.
        [Test]
        public void RewardRoomBow_ReplacesSword_AmbushHurts()
        {
            var weapon = ScriptableObject.CreateInstance<WeaponDataSO>();
            weapon.weaponType = WeaponType.Bow;
            var bow = ScriptableObject.CreateInstance<ItemDataSO>();
            bow.weaponData = weapon;
            try
            {
                var phase = Phase();
                var sword = Buff(5);
                sword.IsWeapon = true;
                sword.IsSword = true;
                var room = new BalanceEntity { Kind = BalanceEntityKind.RewardRoom };
                room.Rewards.Add(new RewardRoomRewardEntry { rewardType = RewardRoomRewardType.Item, itemData = bow });
                Add(phase, "w", sword);
                Add(phase, "room", room);
                Add(phase, "a", new BalanceEntity { Kind = BalanceEntityKind.Ambush, AmbushPower = 40 });
                Add(phase, "end", Of(BalanceEntityKind.EndRoom));
                Chain(phase, "s", "w", "room", "a", "end");

                var result = Run(MakeLevel(100, phase));

                Assert.IsTrue(result.Won, result.Reason);
                Assert.AreEqual(65, result.FinalPower);
            }
            finally
            {
                Object.DestroyImmediate(bow);
                Object.DestroyImmediate(weapon);
            }
        }

        [Test]
        public void Lever_OpensDoor_ThenGoalReachable()
        {
            var phase = Phase();
            Add(phase, "lever", Lever(1));
            Add(phase, "door", Door(1));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "lever");
            Chain(phase, "s", "door", "end");

            var result = Run(MakeLevel(10, phase));

            Assert.IsTrue(result.Won, result.Reason);
            CollectionAssert.AreEqual(new[] { "0:lever", "0:end" }, result.Trace.Select(t => t.NodeKey).ToArray());
        }

        [Test]
        public void RangedEnemy_FiresAfterArrival_WithinRadius()
        {
            var phase = Phase();
            Add(phase, "room", new BalanceEntity { Kind = BalanceEntityKind.RewardRoom });
            Add(phase, "ranged", new BalanceEntity { Kind = BalanceEntityKind.Enemy, Current = 1000, Value = 1000, RangedDamage = 7, RangedRadius = 1 });
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "room", "end");
            Link(phase, "ranged", "room");

            var result = Run(MakeLevel(100, phase));

            Assert.AreEqual(93, result.Trace[0].After);
            Assert.IsTrue(result.Won, result.Reason);
        }

        [Test]
        public void Bomber_HitScenario_AppliesExplosion()
        {
            var phase = Phase();
            Add(phase, "b", new BalanceEntity { Kind = BalanceEntityKind.Enemy, Current = 10, Value = 10, BombRadius = 3 });
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "b", "end");

            Assert.AreEqual(100, Run(MakeLevel(100, phase)).FinalPower);
        }

        [Test]
        public void Bomber_EvadeScenario_KeepsReward()
        {
            var phase = Phase();
            Add(phase, "b", new BalanceEntity { Kind = BalanceEntityKind.Enemy, Current = 10, Value = 10, BombRadius = 3 });
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "b", "end");

            Assert.AreEqual(110, Run(MakeLevel(100, phase), bomb: BalanceBombScenario.Evade).FinalPower);
        }

        private static BalanceLevel RvLevel()
        {
            var phase = Phase();
            var rv = Buff(30);
            rv.IsRv = true;
            Add(phase, "rv", rv);
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "rv", "end");
            return MakeLevel(100, phase);
        }

        [Test]
        public void Rv_Skip_NoPower()
        {
            var result = Run(RvLevel());

            Assert.AreEqual(100, result.FinalPower);
            Assert.IsTrue(result.RvVisits.ContainsKey("0:rv"));
        }

        [Test]
        public void Rv_OnlyKey_ClaimsOnlyThatOne()
        {
            Assert.AreEqual(130, Run(RvLevel(), onlyRv: "0:rv").FinalPower);
            Assert.AreEqual(100, Run(RvLevel(), onlyRv: "0:other").FinalPower);
            Assert.AreEqual(130, Run(RvLevel(), claimRv: true).FinalPower);
        }

        [Test]
        public void PhaseDoor_CarriesPowerToNextPhase()
        {
            var first = Phase(0);
            Add(first, "b", Buff(10));
            Add(first, "g", Of(BalanceEntityKind.Princess));
            Add(first, "exit", Of(BalanceEntityKind.PhaseDoor));
            Chain(first, "s", "b", "g", "exit");
            var second = Phase(1);
            Add(second, "b", Buff(10));
            Add(second, "g", Of(BalanceEntityKind.Princess));
            Chain(second, "s", "b", "g");

            var result = Run(MakeLevel(20, first, second));

            Assert.IsTrue(result.Won, result.Reason);
            CollectionAssert.AreEqual(new[] { 30, 40 }, result.PhaseEndPower);
            Assert.AreEqual(40, result.FinalPower);
        }

        [Test]
        public void Sensible_NeverAttacksStrongerEnemy()
        {
            var phase = Phase();
            Add(phase, "e1", Enemy(50));
            Add(phase, "e2", Enemy(150));
            Add(phase, "b", Buff(60));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "e1");
            Chain(phase, "s", "e2", "end");
            Chain(phase, "s", "b");
            var level = MakeLevel(100, phase);
            var rng = new System.Random(3);
            var options = new BalanceRunOptions { Policy = BalancePolicy.Sensible, TraverseCleared = true };

            for (int i = 0; i < 1000; i++)
            {
                var result = BalanceRunSimulator.Run(level, options, _config, rng);
                Assert.AreNotEqual(BalanceRunSimulator.ReasonCombatLost, result.Reason);
            }
        }

        [Test]
        public void FirstSeenPower_RecordedWhenNodeBecomesChoice()
        {
            var phase = Phase();
            Add(phase, "b", Buff(10));
            Add(phase, "e", Enemy(5));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "b", "e", "end");

            var result = Run(MakeLevel(100, phase));

            Assert.AreEqual(100, result.FirstSeenPower["0:b"]);
            Assert.AreEqual(110, result.FirstSeenPower["0:e"]);
        }

        [Test]
        public void ArrivalPower_IsPowerWhenInteracted()
        {
            var phase = Phase();
            Add(phase, "e", Enemy(50));
            Add(phase, "b", Buff(100));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Link(phase, "s", "e");
            Link(phase, "s", "b");
            Link(phase, "e", "end");

            var result = Run(MakeLevel(10, phase));

            Assert.AreEqual(10, result.FirstSeenPower["0:e"]);
            Assert.AreEqual(110, result.ArrivalPower["0:e"]);
            Assert.AreEqual(10, result.ArrivalPower["0:b"]);
        }

        [Test]
        public void ArrivalPower_NeverTaken_UsesLastSeenPower()
        {
            var phase = Phase();
            Add(phase, "e", Enemy(1000));
            Add(phase, "b", Buff(5));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Link(phase, "s", "e");
            Link(phase, "s", "b");
            Link(phase, "b", "end");
            _config.exitChance = 0f;

            var result = Run(MakeLevel(10, phase));

            Assert.AreEqual(15, result.ArrivalPower["0:e"]);
        }

        [Test]
        public void EnemyPlusItemNode_OnlyCombatResolved()
        {
            var phase = Phase();
            Add(phase, "e", Enemy(10), Buff(50));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "e", "end");

            var result = Run(MakeLevel(100, phase));

            Assert.IsTrue(result.Won, result.Reason);
            Assert.AreEqual(110, result.FinalPower);
        }

        [Test]
        public void LeverPlusItemNode_OnlyLeverResolved()
        {
            var phase = Phase();
            Add(phase, "l", Lever(1), Buff(50));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "l", "end");

            var result = Run(MakeLevel(100, phase));

            Assert.IsTrue(result.Won, result.Reason);
            Assert.AreEqual(100, result.FinalPower);
        }

        [Test]
        public void Signature_DecisiveRelics_OnlyDecisiveInKey()
        {
            var sig = new BalanceRouteSignature();
            sig.SetPath(0, new[] { "s", "e" });
            sig.AddRelic("noop");
            sig.AddRelic("boost");

            StringAssert.Contains("noop", sig.Key(true));

            sig.SetDecisive(new[] { "boost" });

            StringAssert.Contains("boost", sig.Key(true));
            StringAssert.DoesNotContain("noop", sig.Key(true));
            StringAssert.DoesNotContain("boost", sig.Key(false));
            Assert.AreEqual("s>e R[boost]", sig.PhaseKey(0, true));
            CollectionAssert.AreEqual(new[] { "boost" }, sig.DecisiveRelics);
        }

        // Đường tới đích: lần ngược từ node cuối về Start qua node kề đã đi sớm nhất; enemy ăn thêm ngoài đường bị bỏ.
        [Test]
        public void BuildPath_IgnoresSideKills()
        {
            var phase = Phase();
            Add(phase, "a", Enemy(1));
            Add(phase, "b", Enemy(1));
            Add(phase, "side", Enemy(1));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "a", "end");
            Chain(phase, "s", "b", "end");
            Link(phase, "a", "side");

            var viaA = BalanceRouteSignature.BuildPath(phase, new[] { "a", "side", "end" });
            var viaB = BalanceRouteSignature.BuildPath(phase, new[] { "b", "a", "end" });

            CollectionAssert.AreEqual(new[] { "s", "a", "end" }, viaA);
            CollectionAssert.AreEqual(new[] { "s", "b", "end" }, viaB);
        }

        [Test]
        public void BuildPath_PassThroughAndTeleport()
        {
            var phase = Phase();
            Add(phase, "empty");
            Add(phase, "g1", Gate(1));
            Add(phase, "g2", Gate(1));
            Add(phase, "e", Enemy(1));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "empty", "g1");
            Chain(phase, "g2", "e", "end");

            var path = BalanceRouteSignature.BuildPath(phase, new[] { "e", "end" });

            CollectionAssert.AreEqual(new[] { "s", "empty", "g1", "g2", "e", "end" }, path);
        }

        // Lượt thắng ghi đường tới đích từng phase vào chữ ký.
        [Test]
        public void Simulator_Win_SetsPhasePath()
        {
            var phase = Phase();
            Add(phase, "e", Enemy(5));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "e", "end");

            var result = Run(MakeLevel(10, phase));

            Assert.IsTrue(result.Won, result.Reason);
            Assert.AreEqual("s>e>end", result.Signature.PhaseKey(0));
        }

        [Test]
        public void Simulator_StepLimit_EndsRunAsStuck()
        {
            _config.maxStepsPerPhase = 1;
            var phase = Phase();
            Add(phase, "b", Buff(1));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "b", "end");

            var result = Run(MakeLevel(10, phase));

            Assert.IsFalse(result.Won);
            Assert.AreEqual(BalanceRunSimulator.ReasonStepLimit, result.Reason);
        }

        [Test]
        public void Simulator_MultiplierOverflow_StopsRunWithReason()
        {
            var phase = Phase();
            Add(phase, "m", Multiplier(3));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "m", "end");

            var result = Run(MakeLevel(int.MaxValue / 2, phase));

            Assert.IsFalse(result.Won);
            Assert.AreEqual(BalanceRunSimulator.ReasonOverflow, result.Reason);
        }

        // Tổng Power enemy tràn int → lượt dừng với lý do tràn, không bị coi là enemy yếu (tổng âm).
        [Test]
        public void Simulator_EnemySumOverflow_StopsRunWithReason()
        {
            var phase = Phase();
            Add(phase, "e", Enemy(int.MaxValue), Enemy(2));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "e", "end");

            var result = Run(MakeLevel(100, phase), BalancePolicy.Random);

            Assert.IsFalse(result.Won);
            Assert.AreEqual(BalanceRunSimulator.ReasonOverflow, result.Reason);
        }

        // Như Level_42: EndRoom chỉ tới được qua cổng Teleport.
        [Test]
        public void Teleport_GoalOnlyBehindGate_Wins()
        {
            var phase = Phase();
            Add(phase, "b", Buff(5));
            Add(phase, "in", Gate(3));
            Add(phase, "out", Gate(3));
            Add(phase, "e", Enemy(10));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "b", "in");
            Chain(phase, "out", "e", "end");

            var result = Run(MakeLevel(10, phase));

            Assert.IsTrue(result.Won, result.Reason);
            Assert.AreEqual(25, result.FinalPower);
            CollectionAssert.AreEqual(new[] { "0:b", "0:e", "0:end" }, result.Trace.Select(t => t.NodeKey).ToArray());
        }

        [Test]
        public void SameSeed_SameResult()
        {
            var phase = Phase();
            Add(phase, "e1", Enemy(5));
            Add(phase, "e2", Enemy(8));
            Add(phase, "b", Buff(4));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "e1", "end");
            Chain(phase, "s", "e2");
            Chain(phase, "s", "b");
            var level = MakeLevel(50, phase);

            var a = Run(level, seed: 9);
            var b = Run(level, seed: 9);

            CollectionAssert.AreEqual(a.Trace.Select(t => t.NodeKey + t.After).ToArray(), b.Trace.Select(t => t.NodeKey + t.After).ToArray());
        }

        // Seed riêng từng phase: phase 1 thêm nhánh (rút random nhiều hơn) không làm đổi lựa chọn random ở phase 2.
        [Test]
        public void PhaseSeed_ChangingPhase1_KeepsPhase2Choices()
        {
            BalanceLevel Build(bool extraFork)
            {
                var first = Phase(0);
                Add(first, "b1", Buff(1));
                Add(first, "g", Of(BalanceEntityKind.Princess));
                Add(first, "exit", Of(BalanceEntityKind.PhaseDoor));
                Chain(first, "s", "b1", "g", "exit");
                if (extraFork)
                {
                    Add(first, "b2", Buff(1));
                    Add(first, "b3", Buff(1));
                    Chain(first, "s", "b2", "g");
                    Chain(first, "s", "b3", "g");
                }

                var second = Phase(1);
                Add(second, "g", Of(BalanceEntityKind.Princess));
                foreach (var id in new[] { "x", "y", "z", "w" })
                {
                    Add(second, id, Buff(1));
                    Chain(second, "s", id, "g");
                }

                return MakeLevel(20, first, second);
            }

            string[] Phase2(BalanceRunResult r) => r.Trace.Where(t => t.Phase == 1).Select(t => t.NodeKey).ToArray();

            for (int seed = 1; seed <= 20; seed++)
            {
                var plain = Run(Build(false), BalancePolicy.Random, seed);
                var forked = Run(Build(true), BalancePolicy.Random, seed);

                Assert.IsTrue(plain.Won && forked.Won, $"seed {seed}: {plain.Reason} / {forked.Reason}");
                CollectionAssert.AreEqual(Phase2(plain), Phase2(forked), $"seed {seed}");
            }
        }
    }
}
