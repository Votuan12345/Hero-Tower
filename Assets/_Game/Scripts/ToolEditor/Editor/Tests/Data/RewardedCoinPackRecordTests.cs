using System;
using HeroTower.Shop;
using NUnit.Framework;

namespace HeroTower.Tests.Data
{
    public class RewardedCoinPackRecordTests
    {
        private static readonly DateTime Day1Utc = new DateTime(2026, 11, 17, 3, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime Day1Local = new DateTime(2026, 11, 17, 10, 0, 0, DateTimeKind.Local);
        private static readonly DateTime Day2Local = new DateTime(2026, 11, 18, 10, 0, 0, DateTimeKind.Local);

        [Test]
        public void New_CanClaim()
        {
            var r = new RewardedCoinPackRecord();

            Assert.IsTrue(r.CanClaim(Day1Utc, Day1Local, 1800, 5));
            Assert.AreEqual(5, r.ClaimsLeftToday(Day1Local, 5));
        }

        [Test]
        public void AfterClaim_CooldownBlocks()
        {
            var r = new RewardedCoinPackRecord();
            r.Claim(Day1Utc, Day1Local);

            var almost = Day1Utc.AddSeconds(1799);
            Assert.IsFalse(r.CanClaim(almost, Day1Local, 1800, 5));
            Assert.AreEqual(1, r.SecondsUntilAvailable(almost, 1800), 0.01);
            Assert.IsTrue(r.CanClaim(Day1Utc.AddSeconds(1800), Day1Local, 1800, 5));
        }

        [Test]
        public void DailyLimit_Reached_Blocks()
        {
            var r = new RewardedCoinPackRecord();
            r.Claim(Day1Utc, Day1Local);
            r.Claim(Day1Utc, Day1Local);

            Assert.IsFalse(r.CanClaim(Day1Utc, Day1Local, 0, 2));
            Assert.AreEqual(0, r.ClaimsLeftToday(Day1Local, 2));
        }

        [Test]
        public void ClaimsLeft_NewDay_Resets()
        {
            var r = new RewardedCoinPackRecord();
            r.Claim(Day1Utc, Day1Local);
            r.Claim(Day1Utc, Day1Local);

            var day2Utc = Day1Utc.AddDays(1);
            Assert.AreEqual(2, r.ClaimsLeftToday(Day2Local, 2));
            Assert.IsTrue(r.CanClaim(day2Utc, Day2Local, 0, 2));

            r.Claim(day2Utc, Day2Local);
            Assert.AreEqual(1, r.ClaimsLeftToday(Day2Local, 2));
        }

        [Test]
        public void ZeroLimits_Unlimited()
        {
            var r = new RewardedCoinPackRecord();
            for (int i = 0; i < 10; i++)
                r.Claim(Day1Utc, Day1Local);

            Assert.IsTrue(r.CanClaim(Day1Utc, Day1Local, 0, 0));
            Assert.AreEqual(int.MaxValue, r.ClaimsLeftToday(Day1Local, 0));
        }

        [Test]
        public void SecondsUntilAvailable_ClockMovedBack_ZeroOrLess()
        {
            var r = new RewardedCoinPackRecord();
            r.Claim(Day1Utc, Day1Local);

            var earlier = Day1Utc.AddSeconds(-3600);
            Assert.LessOrEqual(r.SecondsUntilAvailable(earlier, 1800), 0);
            Assert.IsTrue(r.CanClaim(earlier, Day1Local, 1800, 5));
        }
    }
}
