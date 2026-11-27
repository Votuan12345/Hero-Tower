public enum RemoveAdsOfferTrigger
{
    SessionStartHome,
    ReturnHome,
    InterstitialFinished
}

// Chưa mở khoá: điều kiện nào tới trước thì hiện (và mở khoá). Đã mở khoá: hiện mỗi lần vào Home, không hiện sau inter nữa.
public static class RemoveAdsOfferV2Rule
{
    public const int MinCompletedLevels = 5;
    public const int InterPerSessionThreshold = 2;
    public const int UnlockSession = 2;

    public static bool ShouldShow(RemoveAdsOfferTrigger trigger, bool unlocked, bool hasRemoveAds,
        int completedLevels, int sessionCount, int interShownThisSession, bool inCooldown)
    {
        if (hasRemoveAds || inCooldown) return false;
        if (unlocked) return trigger != RemoveAdsOfferTrigger.InterstitialFinished;

        return trigger switch
        {
            RemoveAdsOfferTrigger.ReturnHome => completedLevels >= MinCompletedLevels,
            RemoveAdsOfferTrigger.InterstitialFinished => interShownThisSession >= InterPerSessionThreshold,
            RemoveAdsOfferTrigger.SessionStartHome => sessionCount >= UnlockSession,
            _ => false
        };
    }

    // Chưa hiện lần nào (0) hoặc đồng hồ máy bị chỉnh lùi → coi như hết cooldown.
    public static bool IsInCooldown(long lastShownUtcTicks, long nowUtcTicks, int cooldownSec)
    {
        if (cooldownSec <= 0 || lastShownUtcTicks <= 0 || nowUtcTicks < lastShownUtcTicks) return false;
        return nowUtcTicks - lastShownUtcTicks < cooldownSec * System.TimeSpan.TicksPerSecond;
    }
}
