// @implements task:api-update-0001
// @implements feature:ads-api-update-0001

namespace GSM.Ads
{
    public interface IAdsInterface : IVideoRewardAd, IInterstitialAd
    {

    }
    public interface IVideoRewardAd
    {
        void LoadRewardedVideo();
        bool IsVideoRewardAdsReady();
        void ShowVideoAds(System.Action onUserEarnedReward, System.Action onAdClosed, System.Action onShowFail = null);
    }
    public interface IInterstitialAd
    {

        bool IsInterstitialAdsReady();

        void LoadInterstitial();
        void ShowInterstitial(System.Action onAdClosed, System.Action onShowFail = null);
    }
    public interface IBannerAd
    {
        void ShowBanner();
        void HideBanner();

    }
    public interface IMrecAd
    {
        void ShowMREC();
        void HideMREC();
    }

}