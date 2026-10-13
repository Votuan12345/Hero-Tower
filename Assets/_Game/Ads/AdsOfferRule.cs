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

    public static bool ShouldOfferVideoMeter(AdsScenarioType type, int level, int interCount, bool alreadyShown, bool hasRemoveAds)
    {
        if (hasRemoveAds || alreadyShown) return false;

        int minLevel = type == AdsScenarioType.TapJoy ? VideoMeterMinLevelTapJoy : VideoMeterMinLevelNormal;
        return level >= minLevel && interCount >= VideoMeterInterThreshold;
    }
}
