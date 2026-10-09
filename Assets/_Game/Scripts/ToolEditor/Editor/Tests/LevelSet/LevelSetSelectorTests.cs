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
        public void TryResolve_NoAttribution_Unresolved()
        {
            Assert.IsFalse(LevelSetSelector.TryResolve(false, false, true, "tapjoy", out _));
            Assert.IsFalse(LevelSetSelector.TryResolve(false, true, true, "tapjoy", out _));
        }

        [Test]
        public void TryResolve_Organic_LocksNormalWithoutRemote()
        {
            Assert.IsTrue(LevelSetSelector.TryResolve(true, false, false, null, out var s));
            Assert.AreEqual(LevelSet.Normal, s);
        }

        [Test]
        public void TryResolve_Campaign_NeedsFreshRemote()
        {
            Assert.IsFalse(LevelSetSelector.TryResolve(true, true, false, null, out _));
            Assert.IsTrue(LevelSetSelector.TryResolve(true, true, true, "tapjoy", out var tj));
            Assert.AreEqual(LevelSet.TapJoy, tj);
            Assert.IsTrue(LevelSetSelector.TryResolve(true, true, true, "normal", out var n));
            Assert.AreEqual(LevelSet.Normal, n);
            Assert.IsTrue(LevelSetSelector.TryResolve(true, true, true, "garbage", out var g));
            Assert.AreEqual(LevelSet.Normal, g);
        }

        [Test]
        public void IsRemoteFresh_EitherSource()
        {
            Assert.IsTrue(LevelSetSelector.IsRemoteFresh(true, false), "property set from saved campaign");
            Assert.IsTrue(LevelSetSelector.IsRemoteFresh(false, true));
            Assert.IsFalse(LevelSetSelector.IsRemoteFresh(false, false), "fetch started before campaign");
        }

        [Test]
        public void IsFetchUsableForLock_RequiresSuccessfulFetch()
        {
            Assert.IsTrue(LevelSetSelector.IsFetchUsableForLock(true, true));
            Assert.IsFalse(LevelSetSelector.IsFetchUsableForLock(true, false), "fetch failed without throwing: old active values");
            Assert.IsFalse(LevelSetSelector.IsFetchUsableForLock(false, true), "stale fetch");
        }

        [Test]
        public void ShouldApplyAtCheckpoint_NewLevelOrFirstOfSession()
        {
            Assert.IsTrue(LevelSetSelector.ShouldApplyAtCheckpoint(-1, 4), "first load of session");
            Assert.IsTrue(LevelSetSelector.ShouldApplyAtCheckpoint(4, 5), "next level after win");
            Assert.IsFalse(LevelSetSelector.ShouldApplyAtCheckpoint(4, 4), "restart / revive");
        }
    }
}
