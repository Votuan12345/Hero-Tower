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
        public void IsTapJoyCampaign_ContainsUpperTJ()
        {
            Assert.IsTrue(LevelSetSelector.IsTapJoyCampaign("TJ_CPE_DR_com.count.conquer.hero.power_AND"));
            Assert.IsTrue(LevelSetSelector.IsTapJoyCampaign("CPE_TJ_US"));
            Assert.IsTrue(LevelSetSelector.IsTapJoyCampaign("  TJ  "));
        }

        [Test]
        public void IsTapJoyCampaign_OtherCampaignsAreNormal()
        {
            Assert.IsFalse(LevelSetSelector.IsTapJoyCampaign(null));
            Assert.IsFalse(LevelSetSelector.IsTapJoyCampaign(""));
            Assert.IsFalse(LevelSetSelector.IsTapJoyCampaign("FB_Install_US"));
            Assert.IsFalse(LevelSetSelector.IsTapJoyCampaign("tj_lowercase"), "case-sensitive like the RC condition");
        }

        [Test]
        public void IsTapJoyCampaign_ChecksSameValueAsCampaignName()
        {
            // "TJ" only after the 36-char cut is not in Campaign_Name, so it is Normal on both sides.
            string late = new string('A', 36) + "TJ";
            Assert.IsFalse(LevelSetSelector.IsTapJoyCampaign(late));
        }

        [Test]
        public void TryResolve_NoAttribution_Unresolved()
        {
            Assert.IsFalse(LevelSetSelector.TryResolve(false, null, out _));
            Assert.IsFalse(LevelSetSelector.TryResolve(false, "TJ_X", out _));
        }

        [Test]
        public void TryResolve_Organic_LocksNormal()
        {
            Assert.IsTrue(LevelSetSelector.TryResolve(true, null, out var s));
            Assert.AreEqual(LevelSet.Normal, s);
            Assert.IsTrue(LevelSetSelector.TryResolve(true, "", out var e));
            Assert.AreEqual(LevelSet.Normal, e);
        }

        [Test]
        public void TryResolve_Campaign_LocksByRuleWithoutRemote()
        {
            Assert.IsTrue(LevelSetSelector.TryResolve(true, "TJ_X", out var tj));
            Assert.AreEqual(LevelSet.TapJoy, tj);
            Assert.IsTrue(LevelSetSelector.TryResolve(true, "FB_X", out var n));
            Assert.AreEqual(LevelSet.Normal, n);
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
        public void ResolveCheckpoint_NoOverride_FollowsLockAtCheckpointOnly()
        {
            Assert.AreEqual(LevelSet.TapJoy,
                LevelSetSelector.ResolveCheckpoint(LevelSet.Normal, LevelSet.TapJoy, null, false, 4, 5), "new level");
            Assert.AreEqual(LevelSet.Normal,
                LevelSetSelector.ResolveCheckpoint(LevelSet.Normal, LevelSet.TapJoy, null, false, 4, 4), "restart keeps active");
            Assert.AreEqual(LevelSet.Normal,
                LevelSetSelector.ResolveCheckpoint(LevelSet.TapJoy, null, null, false, -1, 0), "unresolved = Normal");
        }

        [Test]
        public void ResolveCheckpoint_OverrideCleared_RevertsOnNextLoadEvenOnRestart()
        {
            Assert.AreEqual(LevelSet.Normal,
                LevelSetSelector.ResolveCheckpoint(LevelSet.TapJoy, LevelSet.Normal, null, true, 4, 4));
            Assert.AreEqual(LevelSet.Normal,
                LevelSetSelector.ResolveCheckpoint(LevelSet.TapJoy, null, null, true, 4, 4));
        }
    }
}
