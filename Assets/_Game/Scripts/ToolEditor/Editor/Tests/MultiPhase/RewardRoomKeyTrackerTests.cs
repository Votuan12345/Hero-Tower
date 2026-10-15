using HeroTower.Level;
using NUnit.Framework;

namespace HeroTower.Tests.MultiPhase
{
    public class RewardRoomKeyTrackerTests
    {
        [Test]
        public void SameNodeDifferentPhase_NotClaimed()
        {
            var t = new RewardRoomKeyTracker(); t.PrepareForLevel(5);
            Assert.IsTrue(t.TryClaim(5, 0, "n1", 0));
            Assert.IsFalse(t.HasClaimed(5, 1, "n1", 0));
            Assert.IsTrue(t.TryClaim(5, 1, "n1", 0));
        }

        [Test]
        public void ClaimTwiceSamePhase_SecondFalse()
        {
            var t = new RewardRoomKeyTracker(); t.PrepareForLevel(5);
            Assert.IsTrue(t.TryClaim(5, 0, "n1", 0));
            Assert.IsFalse(t.TryClaim(5, 0, "n1", 0));
        }

        [Test]
        public void PrepareSameLevel_KeepsClaims_NewLevel_Clears()
        {
            var t = new RewardRoomKeyTracker(); t.PrepareForLevel(5); t.TryClaim(5, 1, "n1", 0);
            t.PrepareForLevel(5); Assert.IsTrue(t.HasClaimed(5, 1, "n1", 0));
            t.PrepareForLevel(6); Assert.IsFalse(t.HasClaimed(5, 1, "n1", 0));
        }
    }
}
