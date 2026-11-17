using System;
using UnityEngine;

namespace HeroTower.Shop
{
    // Gói coin xem ads: cooldown tính theo UTC, giới hạn lượt theo ngày local. Tham số 0 = không giới hạn.
    [Serializable]
    public class RewardedCoinPackRecord
    {
        private const string DateFormat = "yyyy-MM-dd";

        [SerializeField] private long lastClaimUtcTicks;
        [SerializeField] private string claimDate;
        [SerializeField] private int claimCountToday;

        public double SecondsUntilAvailable(DateTime utcNow, int cooldownSec)
        {
            if (cooldownSec <= 0 || lastClaimUtcTicks <= 0) return 0;

            var lastClaim = new DateTime(lastClaimUtcTicks, DateTimeKind.Utc);
            if (utcNow < lastClaim) return 0;

            return (lastClaim.AddSeconds(cooldownSec) - utcNow).TotalSeconds;
        }

        public int ClaimsLeftToday(DateTime localNow, int dailyLimit)
        {
            if (dailyLimit <= 0) return int.MaxValue;

            var usedToday = claimDate == localNow.ToString(DateFormat) ? claimCountToday : 0;
            return Mathf.Max(0, dailyLimit - usedToday);
        }

        public bool CanClaim(DateTime utcNow, DateTime localNow, int cooldownSec, int dailyLimit) =>
            SecondsUntilAvailable(utcNow, cooldownSec) <= 0 && ClaimsLeftToday(localNow, dailyLimit) > 0;

        public void Claim(DateTime utcNow, DateTime localNow)
        {
            var today = localNow.ToString(DateFormat);
            if (claimDate != today)
            {
                claimDate = today;
                claimCountToday = 0;
            }

            claimCountToday++;
            lastClaimUtcTicks = utcNow.Ticks;
        }
    }
}
