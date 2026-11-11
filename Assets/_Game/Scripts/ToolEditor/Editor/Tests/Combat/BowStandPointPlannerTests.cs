using HeroTower.Player;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Combat
{
    public class BowStandPointPlannerTests
    {
        private static Vector3 V(float x, float y) => new(x, y, 0f);

        [Test]
        public void WithinRangeAtStart_StandsStill()
        {
            var path = new[] { V(0, 0), V(2, 0), V(5, 0) };
            var result = BowStandPointPlanner.Plan(path, 6f, 0.4f);
            Assert.AreEqual(1, result.Length);
            Assert.AreEqual(V(0, 0), result[0]);
        }

        [Test]
        public void OutOfRange_StopsWhereStraightDistanceEqualsRange()
        {
            var path = new[] { V(0, 0), V(10, 0) };
            var result = BowStandPointPlanner.Plan(path, 4f, 0.4f);
            Assert.AreEqual(6f, result[^1].x, 0.05f);
        }

        [Test]
        public void ShootsAcrossFloor_ButStandPointStaysOnPath()
        {
            var path = new[] { V(0, 0), V(6, 0), V(6, 3), V(10, 3) };
            var result = BowStandPointPlanner.Plan(path, 5f, 0.4f);
            Assert.AreEqual(2, result.Length);
            Assert.AreEqual(0f, result[^1].y, 0.001f);
            Assert.AreEqual(5f, Vector2.Distance(result[^1], V(10, 3)), 0.1f);
        }

        [Test]
        public void SteepAngle_WalksUpStairsUntilAngleAllowed()
        {
            var path = new[] { V(0, 0), V(2, 0), V(4, 4), V(5, 4) };
            var result = BowStandPointPlanner.Plan(path, 20f, 0.4f, 30f, 30f);
            var stand = result[^1];
            Assert.Greater(stand.y, 3f);
            Assert.IsTrue(BowStandPointPlanner.IsAimAngleAllowed(stand, V(5, 4), 30f, 30f));
        }

        [Test]
        public void PreferredMinDistance_UsesSlightlySteepFarPointWithinTolerance()
        {
            var path = new[] { V(0, 0), V(0, 4), V(1, 4) };
            var result = BowStandPointPlanner.Plan(path, 20f, 0.4f, 20f, 20f, 1.5f, 10f);
            Assert.AreEqual(3.5f, result[^1].y, 0.1f);
        }

        [Test]
        public void PreferredMinDistance_TooSteep_FallsBackToCloseValidAngle()
        {
            var path = new[] { V(0, 0), V(0, 4), V(1, 4) };
            var result = BowStandPointPlanner.Plan(path, 20f, 0.4f, 20f, 20f, 1.5f, 0f);
            Assert.Greater(result[^1].y, 3.6f);
            Assert.IsTrue(BowStandPointPlanner.IsAimAngleAllowed(result[^1], V(1, 4), 20f, 20f));
        }

        [Test]
        public void AimAngle_UsesHorizontalDistanceBothSides()
        {
            Assert.IsTrue(BowStandPointPlanner.IsAimAngleAllowed(V(0, 0), V(-4, 2), 30f, 30f));
            Assert.IsFalse(BowStandPointPlanner.IsAimAngleAllowed(V(0, 0), V(-1, 3), 55f, 50f));
            Assert.IsFalse(BowStandPointPlanner.IsAimAngleAllowed(V(0, 3), V(1, 0), 55f, 50f));
        }

        [Test]
        public void NeverCloserThanMinDistance()
        {
            var path = new[] { V(0, 0), V(0, 20), V(0.3f, 20) };
            var result = BowStandPointPlanner.Plan(path, 0.2f, 0.4f);
            Assert.AreEqual(0.4f, WorldPathUtility.Length(new[] { result[^1], V(0, 20), V(0.3f, 20) }), 0.05f);
        }

        [Test]
        public void MapNodePointIndices_FindsNodesInOrder()
        {
            var path = new[] { V(0, 0), V(1, 0), V(3, 0), V(3, 2), V(5, 2) };
            var indices = BowStandPointPlanner.MapNodePointIndices(path, new[] { V(0, 0), V(3, 0), V(5, 2) });
            Assert.AreEqual(new[] { 0, 2, 4 }, indices);
        }

        [Test]
        public void Split_CutAfterNode_BehindIsLastPassedNode()
        {
            var full = new[] { V(0, 0), V(3, 0), V(6, 0), V(9, 0) };
            var planned = new[] { V(0, 0), V(3, 0), V(4, 0) };
            var split = BowStandPointPlanner.Split(full, planned, new[] { 0, 1, 3 }, null);
            Assert.AreEqual(1, split.BehindNodeIndex);
            Assert.AreEqual(new[] { V(4, 0), V(3, 0) }, split.ToBehind);
            Assert.AreEqual(new[] { V(4, 0), V(6, 0), V(9, 0) }, split.ToAhead);
        }

        [Test]
        public void Split_StandStill_KeepsPreviousBehindPath()
        {
            var full = new[] { V(4, 0), V(6, 0) };
            var previous = new[] { V(4, 0), V(3, 0) };
            var split = BowStandPointPlanner.Split(full, new[] { V(4, 0) }, new[] { 0, 1 }, previous);
            Assert.AreEqual(-1, split.BehindNodeIndex);
            Assert.AreEqual(previous, split.ToBehind);
            Assert.AreEqual(full, split.ToAhead);
        }

        [Test]
        public void TrimBacktrack_SkipsGoingToNodeAndBack()
        {
            var path = new[] { V(2, 0), V(5, 0), V(4, 0), V(0, 0) };
            var result = WorldPathUtility.TrimBacktrack(path, 0.1f);
            Assert.AreEqual(new[] { V(2, 0), V(0, 0) }, result);
        }

        [Test]
        public void TrimBacktrack_KeepsPathWhenStandingOffPath()
        {
            var path = new[] { V(2, 1), V(5, 0), V(8, 0) };
            Assert.AreSame(path, WorldPathUtility.TrimBacktrack(path, 0.1f));
        }
    }
}
