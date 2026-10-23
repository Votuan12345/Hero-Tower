using HeroTower.Level;
using NUnit.Framework;

namespace HeroTower.Tests.LevelSetSelection
{
    public class LevelSetSelectorTests
    {
        [Test]
        public void Parse_TapJoyVariants()
        {
            Assert.AreEqual(LevelSet.TapJoy, LevelSetSelector.Parse("tapjoy"));
            Assert.AreEqual(LevelSet.TapJoy, LevelSetSelector.Parse(" TapJoy "));
        }

        [Test]
        public void Parse_InvalidFallsBackToNormal()
        {
            Assert.AreEqual(LevelSet.Normal, LevelSetSelector.Parse(null));
            Assert.AreEqual(LevelSet.Normal, LevelSetSelector.Parse(""));
            Assert.AreEqual(LevelSet.Normal, LevelSetSelector.Parse("TJ"));
            Assert.AreEqual(LevelSet.Normal, LevelSetSelector.Parse("garbage"));
        }

        [Test]
        public void ToStoredValue_RoundTrips()
        {
            Assert.AreEqual(LevelSet.TapJoy, LevelSetSelector.Parse(LevelSetSelector.ToStoredValue(LevelSet.TapJoy)));
            Assert.AreEqual(LevelSet.Normal, LevelSetSelector.Parse(LevelSetSelector.ToStoredValue(LevelSet.Normal)));
        }

        [Test]
        public void IsValid_OnlyKnownValues()
        {
            Assert.IsTrue(LevelSetSelector.IsValid(" TapJoy "));
            Assert.IsTrue(LevelSetSelector.IsValid("normal"));
            Assert.IsFalse(LevelSetSelector.IsValid(null));
            Assert.IsFalse(LevelSetSelector.IsValid(""));
            Assert.IsFalse(LevelSetSelector.IsValid("tapjoi"));
        }

        [Test]
        public void ShouldApplyAtCheckpoint_NewLevelOrFirstOfSession()
        {
            Assert.IsTrue(LevelSetSelector.ShouldApplyAtCheckpoint(-1, 4), "first load of session");
            Assert.IsTrue(LevelSetSelector.ShouldApplyAtCheckpoint(4, 5), "next level after win");
            Assert.IsFalse(LevelSetSelector.ShouldApplyAtCheckpoint(4, 4), "restart / revive");
        }

        [Test]
        public void ResolveCheckpoint_QaOverrideWinsEvenOnRestart()
        {
            Assert.AreEqual(LevelSet.TapJoy,
                LevelSetSelector.ResolveCheckpoint(LevelSet.Normal, LevelSet.Normal, LevelSet.TapJoy, false, 4, 4));
            Assert.AreEqual(LevelSet.Normal,
                LevelSetSelector.ResolveCheckpoint(LevelSet.TapJoy, LevelSet.TapJoy, LevelSet.Normal, false, 4, 5));
        }

        [Test]
        public void ResolveCheckpoint_NoOverride_FollowsRemoteAtCheckpointOnly()
        {
            Assert.AreEqual(LevelSet.TapJoy,
                LevelSetSelector.ResolveCheckpoint(LevelSet.Normal, LevelSet.TapJoy, null, false, 4, 5), "new level");
            Assert.AreEqual(LevelSet.Normal,
                LevelSetSelector.ResolveCheckpoint(LevelSet.Normal, LevelSet.TapJoy, null, false, 4, 4), "restart keeps active");
            Assert.AreEqual(LevelSet.Normal,
                LevelSetSelector.ResolveCheckpoint(LevelSet.TapJoy, LevelSet.Normal, null, false, -1, 0), "first load follows Remote");
        }

        [Test]
        public void ResolveCheckpoint_OverrideCleared_RevertsOnNextLoadEvenOnRestart()
        {
            Assert.AreEqual(LevelSet.Normal,
                LevelSetSelector.ResolveCheckpoint(LevelSet.TapJoy, LevelSet.Normal, null, true, 4, 4));
        }
    }
}
