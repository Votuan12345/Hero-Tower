using System.Collections.Generic;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Shared;
using NUnit.Framework;
using static HeroTower.Tests.PowerBalancer.BalanceTestLevels;

namespace HeroTower.Tests.PowerBalancer
{
    // Spec 2026-10-20 §3: node bắt buộc, mốc, enemy mở đầu, enemy liền trước, trần — tính trên graph tĩnh.
    public class BalanceProgressionGraphTests
    {
        [Test]
        public void Mandatory_Line_AllEnemiesInOrder()
        {
            var phase = Phase(type: LevelType.Boss);
            Add(phase, "a", Enemy(10));
            Add(phase, "b", Enemy(20));
            Add(phase, "boss", Boss(50));
            Chain(phase, "s", "a", "b", "boss");

            CollectionAssert.AreEqual(new[] { "a", "b", "boss" }, BalanceProgression.MandatoryEnemyNodes(phase));
            Assert.AreEqual("boss", BalanceProgression.Anchor(phase));
        }

        [Test]
        public void Mandatory_TwoBranchesMerge_OnlyMergePoint()
        {
            var phase = Phase(type: LevelType.Boss);
            Add(phase, "a", Enemy(10));
            Add(phase, "b", Enemy(10));
            Add(phase, "m", Enemy(30));
            Add(phase, "g", Boss(80));
            Chain(phase, "s", "a", "m", "g");
            Chain(phase, "s", "b", "m");

            CollectionAssert.AreEqual(new[] { "m", "g" }, BalanceProgression.MandatoryEnemyNodes(phase));
        }

        [Test]
        public void Mandatory_Teleport_BypassCountsAsAlternative()
        {
            var phase = Phase();
            Add(phase, "a", Enemy(10));
            Add(phase, "g", Of(BalanceEntityKind.EndRoom));
            Add(phase, "t1", Gate(1));
            Add(phase, "t2", Gate(1));
            Chain(phase, "s", "a", "g");
            Link(phase, "s", "t1");
            Link(phase, "t2", "g");

            CollectionAssert.IsEmpty(BalanceProgression.MandatoryEnemyNodes(phase));
        }

        [Test]
        public void Mandatory_GoalUnreachable_IsEmpty()
        {
            var phase = Phase();
            Add(phase, "a", Enemy(10));
            Add(phase, "g", Of(BalanceEntityKind.EndRoom));
            Link(phase, "s", "a");

            CollectionAssert.IsEmpty(BalanceProgression.MandatoryEnemyNodes(phase));
            Assert.IsNull(BalanceProgression.Anchor(phase));
        }

        [Test]
        public void Openings_SkipsItemsAndEmptyNodes()
        {
            var phase = Phase();
            Add(phase, "i", Buff(5));
            Add(phase, "a", Enemy(10));
            Add(phase, "b", Enemy(20));
            Add(phase, "c", Enemy(30));
            Chain(phase, "s", "i", "a", "b");
            Link(phase, "s", "c");

            CollectionAssert.AreEquivalent(new[] { "a", "c" }, BalanceProgression.OpeningEnemies(phase));
        }

        [Test]
        public void Predecessors_TwoEntrances()
        {
            var phase = Phase();
            Add(phase, "a", Enemy(10));
            Add(phase, "b", Enemy(10));
            Add(phase, "x", Enemy(30));
            Chain(phase, "s", "a", "x");
            Chain(phase, "s", "b", "x");

            CollectionAssert.AreEquivalent(new[] { "a", "b" }, BalanceProgression.Predecessors(phase, "x"));
            CollectionAssert.IsEmpty(BalanceProgression.Predecessors(phase, "a"));
        }

        // Đánh đích là hết phase → đích (Boss cạnh Start, Level_20_P1) không phải enemy liền trước của node nào.
        [Test]
        public void Predecessors_SkipsGoalNextToStart()
        {
            var phase = Phase(type: LevelType.Boss);
            Add(phase, "a", Enemy(10));
            Add(phase, "g", Boss(500));
            Add(phase, "x", Enemy(30));
            Chain(phase, "s", "a", "x");
            Chain(phase, "s", "g", "x");

            CollectionAssert.AreEquivalent(new[] { "a" }, BalanceProgression.Predecessors(phase, "x"));
        }

        [Test]
        public void Ceiling_GoalEnemy()
        {
            var phase = Phase(type: LevelType.Boss);
            Add(phase, "a", Enemy(100));
            Add(phase, "g", Boss(500));
            Chain(phase, "s", "a", "g");

            var ceiling = BalanceProgression.Ceiling(phase);

            Assert.AreEqual(BalanceCeilingSource.GoalEnemy, ceiling.Source);
            Assert.AreEqual("g", ceiling.NodeId);
            Assert.AreEqual(500, ceiling.Value);
        }

        [Test]
        public void Ceiling_PrincessGoal_UsesStrongestMandatory()
        {
            var phase = Phase();
            Add(phase, "a", Enemy(100));
            Add(phase, "b", Enemy(300));
            Add(phase, "p", Of(BalanceEntityKind.Princess));
            Chain(phase, "s", "a", "b", "p");

            var ceiling = BalanceProgression.Ceiling(phase);

            Assert.AreEqual(BalanceCeilingSource.StrongestMandatory, ceiling.Source);
            Assert.AreEqual("b", ceiling.NodeId);
            Assert.AreEqual(300, ceiling.Value);
        }

        [Test]
        public void Ceiling_NoMandatory_IsNone()
        {
            var phase = Phase();
            Add(phase, "a", Enemy(100));
            Add(phase, "b", Enemy(100));
            Add(phase, "g", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "a", "g");
            Chain(phase, "s", "b", "g");

            Assert.AreEqual(BalanceCeilingSource.None, BalanceProgression.Ceiling(phase).Source);
        }

        // Door trên đường chính mở bằng Lever ở nhánh có enemy → node Lever cũng bắt buộc.
        [Test]
        public void Mandatory_DoorOpenedByLever_LeverNodeIsMandatory()
        {
            var phase = Phase(type: LevelType.Boss);
            Add(phase, "a", Enemy(10));
            Add(phase, "l", Enemy(10), Lever(1));
            Add(phase, "d", Door(1));
            Add(phase, "g", Boss(50));
            Chain(phase, "s", "a", "d", "g");
            Link(phase, "s", "l");

            CollectionAssert.AreEqual(new[] { "a", "l", "g" }, BalanceProgression.MandatoryEnemyNodes(phase));
        }

        // Door có enemy ngay trên node cửa → node cửa bắt buộc, đứng sau Lever.
        [Test]
        public void Mandatory_EnemyOnDoorNode_IsMandatory()
        {
            var phase = Phase(type: LevelType.Boss);
            Add(phase, "l", Lever(2));
            Add(phase, "d", Door(2), Enemy(20));
            Add(phase, "g", Boss(50));
            Link(phase, "s", "l");
            Chain(phase, "s", "d", "g");

            CollectionAssert.AreEqual(new[] { "d", "g" }, BalanceProgression.MandatoryEnemyNodes(phase));
        }

        // Nhiều đích: đích không tới được bị bỏ qua, chỉ xét đích tới được.
        [Test]
        public void Mandatory_SeveralGoals_UnreachableGoalIgnored()
        {
            var phase = Phase();
            Add(phase, "a", Enemy(10));
            Add(phase, "g1", Of(BalanceEntityKind.EndRoom));
            Add(phase, "g2", Of(BalanceEntityKind.Princess));
            Chain(phase, "s", "a", "g1");

            CollectionAssert.AreEqual(new[] { "a" }, BalanceProgression.MandatoryEnemyNodes(phase));
        }

        // Hai đích tới được ở hai nhánh: enemy chỉ chắn một đích → không bắt buộc.
        [Test]
        public void Mandatory_TwoReachableGoals_BranchEnemyNotMandatory()
        {
            var phase = Phase();
            Add(phase, "a", Enemy(10));
            Add(phase, "b", Enemy(10));
            Add(phase, "g1", Of(BalanceEntityKind.EndRoom));
            Add(phase, "g2", Of(BalanceEntityKind.Princess));
            Chain(phase, "s", "a", "g1");
            Chain(phase, "s", "b", "g2");

            CollectionAssert.IsEmpty(BalanceProgression.MandatoryEnemyNodes(phase));
        }

        [Test]
        public void StaticReachable_BlockedNode_NotEntered()
        {
            var phase = Phase();
            Add(phase, "l", Lever(7));
            Add(phase, "d", Door(7));
            Add(phase, "x");
            Link(phase, "s", "l");
            Chain(phase, "s", "d", "x");

            Assert.IsTrue(BalancePhaseState.StaticReachable(phase).Contains("x"));
            var reached = BalancePhaseState.StaticReachable(phase, new HashSet<string> { "l" });
            Assert.IsFalse(reached.Contains("l"));
            Assert.IsFalse(reached.Contains("x"));
        }
    }
}
