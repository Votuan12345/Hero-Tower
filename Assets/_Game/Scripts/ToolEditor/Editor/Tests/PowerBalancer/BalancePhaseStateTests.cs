using System.Linq;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Shared;
using NUnit.Framework;
using static HeroTower.Tests.PowerBalancer.BalanceTestLevels;

namespace HeroTower.Tests.PowerBalancer
{
    public class BalancePhaseStateTests
    {
        private static string[] Ids(BalancePhaseState state, bool traverse = true) =>
            state.Choices(traverse).Select(n => n.Id).OrderBy(id => id).ToArray();

        [Test]
        public void Choices_TraverseCleared_ReachesBeyondConsumed()
        {
            var phase = Phase();
            Add(phase, "a", Buff(1));
            Add(phase, "enemy", Enemy(5));
            Chain(phase, "s", "a", "enemy");
            var state = new BalancePhaseState(phase);
            state.Consumed.Add("a");

            CollectionAssert.AreEqual(new[] { "enemy" }, Ids(state, true));
        }

        [Test]
        public void Choices_Strict_StopsAtConsumed()
        {
            var phase = Phase();
            Add(phase, "a", Buff(1));
            Add(phase, "enemy", Enemy(5));
            Chain(phase, "s", "a", "enemy");
            var state = new BalancePhaseState(phase);
            state.Consumed.Add("a");

            CollectionAssert.IsEmpty(Ids(state, false));
        }

        [Test]
        public void Choices_EmptyNode_PassThroughOnly()
        {
            var phase = Phase();
            Add(phase, "empty");
            Add(phase, "enemy", Enemy(5));
            Chain(phase, "s", "empty", "enemy");

            CollectionAssert.AreEqual(new[] { "enemy" }, Ids(new BalancePhaseState(phase), false));
        }

        [Test]
        public void Choices_ClosedDoor_BlocksUntilLeverTrigger()
        {
            var phase = Phase();
            Add(phase, "door", Door(1));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "door", "end");
            var state = new BalancePhaseState(phase);

            Assert.IsTrue(state.IsDoorClosed(phase.Nodes["door"]));
            CollectionAssert.IsEmpty(Ids(state));

            state.ActiveTriggers.Add(1);

            Assert.IsFalse(state.IsDoorClosed(phase.Nodes["door"]));
            CollectionAssert.AreEqual(new[] { "end" }, Ids(state));
        }

        [Test]
        public void Choices_FoggedNode_HiddenUntilTriggers()
        {
            var phase = Phase();
            var fogged = Add(phase, "x", Enemy(5));
            fogged.FogTriggerIds.AddRange(new[] { 1, 2 });
            Chain(phase, "s", "x");
            var state = new BalancePhaseState(phase);

            state.ActiveTriggers.Add(1);
            CollectionAssert.IsEmpty(Ids(state));

            state.ActiveTriggers.Add(2);
            CollectionAssert.AreEqual(new[] { "x" }, Ids(state));
        }

        [Test]
        public void Choices_PhaseDoor_OnlyAfterGoal()
        {
            var phase = Phase();
            Add(phase, "exit", Of(BalanceEntityKind.PhaseDoor));
            Chain(phase, "s", "exit");
            var state = new BalancePhaseState(phase);

            CollectionAssert.IsEmpty(Ids(state));

            state.GoalDone = true;
            CollectionAssert.AreEqual(new[] { "exit" }, Ids(state));
        }

        // Cổng chặn đường nhưng tới cổng → sang đối tác, bấm lại → về đứng ở cổng: node kề cổng vẫn tới được.
        [Test]
        public void Choices_Teleport_NodesBesideGateReachable()
        {
            var phase = Phase();
            Add(phase, "tp", Gate(1));
            Add(phase, "enemy", Enemy(3));
            Chain(phase, "s", "tp", "enemy");

            CollectionAssert.AreEqual(new[] { "enemy" }, Ids(new BalancePhaseState(phase), false));
        }

        // Tới cổng → sang cổng cùng Pair Id, đi tiếp từ node kề của cổng đích.
        [Test]
        public void Choices_Teleport_ReachesPartnerSide()
        {
            var phase = Phase();
            Add(phase, "a", Gate(1));
            Add(phase, "b", Gate(1));
            Add(phase, "c", Gate(2));
            Add(phase, "far", Enemy(3));
            Add(phase, "end", Of(BalanceEntityKind.EndRoom));
            Chain(phase, "s", "a");
            Chain(phase, "b", "far");
            Chain(phase, "c", "end");

            CollectionAssert.AreEqual(new[] { "far" }, Ids(new BalancePhaseState(phase), false));
        }

        // Cổng dùng lại 2 chiều: đứng bên cổng đích vẫn quay về được phía cổng nguồn.
        [Test]
        public void Choices_Teleport_WorksBothWays()
        {
            var phase = Phase();
            Add(phase, "a", Gate(1));
            Add(phase, "b", Gate(1));
            Add(phase, "far", Enemy(3));
            Add(phase, "near", Buff(1));
            Chain(phase, "s", "a");
            Chain(phase, "s", "near");
            Chain(phase, "b", "far");
            var state = new BalancePhaseState(phase) { Current = "far" };
            state.Consumed.Add("far");

            CollectionAssert.AreEqual(new[] { "near" }, Ids(state, true));
        }

        [Test]
        public void StaticReachable_FollowsTeleport()
        {
            var phase = Phase();
            Add(phase, "a", Gate(1));
            Add(phase, "b", Gate(1));
            Add(phase, "boss", Boss(10));
            Chain(phase, "s", "a");
            Chain(phase, "b", "boss");

            CollectionAssert.Contains(BalancePhaseState.StaticReachable(phase), "boss");
        }

        [Test]
        public void HopDistance_CountsGraphEdges()
        {
            var phase = Phase();
            Add(phase, "a");
            Add(phase, "b");
            Add(phase, "z");
            Chain(phase, "s", "a", "b");
            var state = new BalancePhaseState(phase);

            Assert.AreEqual(2, state.HopDistance("s", "b"));
            Assert.AreEqual(0, state.HopDistance("a", "a"));
            Assert.AreEqual(int.MaxValue, state.HopDistance("s", "z"));
        }

        [Test]
        public void StaticReachable_LeverBehindFog_Unreachable()
        {
            var phase = Phase();
            var lever = Add(phase, "lever", Lever(1));
            lever.FogTriggerIds.Add(1);
            Add(phase, "door", Door(1));
            Add(phase, "behind", Enemy(3));
            Chain(phase, "s", "lever");
            Chain(phase, "s", "door", "behind");

            var reachable = BalancePhaseState.StaticReachable(phase);

            CollectionAssert.DoesNotContain(reachable, "behind");
            CollectionAssert.DoesNotContain(reachable, "lever");
        }

        [Test]
        public void StaticReachable_LeverOpensDoor()
        {
            var phase = Phase();
            Add(phase, "lever", Lever(1));
            Add(phase, "door", Door(1));
            Add(phase, "behind", Enemy(3));
            Chain(phase, "s", "lever");
            Chain(phase, "s", "door", "behind");

            CollectionAssert.Contains(BalancePhaseState.StaticReachable(phase), "behind");
        }
    }
}
