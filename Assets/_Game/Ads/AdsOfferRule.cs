/// <summary>
/// Điều kiện tự động hiện offer ở cuối màn (đè lên Win popup).
/// Level ở đây là level hiển thị (bắt đầu từ 1) = level đang chơi.
/// - Remove Ads (cả 2 kịch bản): từ level 5, 1 lần/ngày, từ inter thứ 2 trong ngày trở đi.
/// - Video Meter Normal: từ level 5, 1 lần/ngày, từ inter thứ 3 trong ngày trở đi.
/// - Video Meter TapJoy: từ level 3, 1 lần/session, từ inter thứ 3 trong session trở đi.
/// </summary>
public static class AdsOfferRule
{
    public const int RemoveAdsMinLevel = 5;
    public const int RemoveAdsInterThreshold = 2;
    public const int VideoMeterMinLevelNormal = 5;
    public const int VideoMeterMinLevelTapJoy = 3;
    public const int VideoMeterInterThreshold = 3;

    public static bool ShouldOfferRemoveAds(int level, int interShownToday, bool shownToday, bool hasRemoveAds)
    {
        if (hasRemoveAds || shownToday) return false;
        return level >= RemoveAdsMinLevel && interShownToday >= RemoveAdsInterThreshold;
    }

    // interCount / alreadyShown: theo ngày (Normal) hoặc theo session (TapJoy).
    public static bool ShouldOfferVideoMeter(AdsScenarioType type, int level, int interCount, bool alreadyShown, bool hasRemoveAds)
    {
        if (hasRemoveAds || alreadyShown) return false;

        int minLevel = type == AdsScenarioType.TapJoy ? VideoMeterMinLevelTapJoy : VideoMeterMinLevelNormal;
        return level >= minLevel && interCount >= VideoMeterInterThreshold;
    }
}
