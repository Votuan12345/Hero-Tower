/// <summary>
/// Điều kiện tự động hiện offer ở cuối màn (đè lên Win popup).
/// Level ở đây là level hiển thị (bắt đầu từ 1) = level đang chơi.
/// - Remove Ads: từ level 5, 1 lần/ngày, từ inter thứ 2 trong ngày trở đi.
/// - Video Meter: từ level 3, 1 lần/session, từ inter thứ 3 trong session trở đi.
/// </summary>
public static class AdsOfferRule
{
    public const int RemoveAdsMinLevel = 5;
    public const int RemoveAdsInterThreshold = 2;
    public const int VideoMeterMinLevel = 3;
    public const int VideoMeterInterThreshold = 3;

    public static bool ShouldOfferRemoveAds(int level, int interShownToday, bool shownToday, bool hasRemoveAds)
    {
        if (hasRemoveAds || shownToday) return false;
        return level >= RemoveAdsMinLevel && interShownToday >= RemoveAdsInterThreshold;
    }

    public static bool ShouldOfferVideoMeter(int level, int interShownThisSession, bool shownThisSession, bool hasRemoveAds)
    {
        if (hasRemoveAds || shownThisSession) return false;
        return level >= VideoMeterMinLevel && interShownThisSession >= VideoMeterInterThreshold;
    }
}
