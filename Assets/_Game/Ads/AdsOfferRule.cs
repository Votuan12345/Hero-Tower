public static class AdsOfferRule
{
    public const int RemoveAdsMinLevel = 5;
    public const int RemoveAdsInterThreshold = 2;
    public const int VideoMeterMinLevel = 5;
    public const int VideoMeterInterThreshold = 3;

    public static bool ShouldOfferRemoveAds(int level, int interShownToday, bool shownToday, bool hasRemoveAds)
    {
        if (hasRemoveAds || shownToday) return false;
        return level >= RemoveAdsMinLevel && interShownToday >= RemoveAdsInterThreshold;
    }

    public static bool ShouldOfferVideoMeter(int level, int interCount, bool alreadyShown, bool hasRemoveAds)
    {
        if (hasRemoveAds || alreadyShown) return false;
        return level >= VideoMeterMinLevel && interCount >= VideoMeterInterThreshold;
    }
}
