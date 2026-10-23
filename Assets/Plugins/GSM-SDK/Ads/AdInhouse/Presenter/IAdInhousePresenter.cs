using System;
using GSM.Models;

namespace GSM.Ads.AdInhouse
{
    public interface IAdInhousePresenter
    {
        void Initialize();
        bool IsVideoRewardAdsReady();
        bool IsInterstitialAdsReady();
        void LoadRewardedVideo();
        void LoadInterstitial();
        void LoadAds(GSMAdsType type);
        bool ShowVideoAds(Action onUserEarnedReward, Action onAdClosed, Action onShowFail = null);
        bool ShowVideoAds(GSMAdsType type, Action onUserEarnedReward, Action onAdClosed, Action onShowFail = null);
        bool ShowInterstitial(Action onAdClosed, Action onShowFail = null);
        bool ShowInterstitial(GSMAdsType type, Action onAdClosed, Action onShowFail = null);
        bool ShowIconAd(GSMAdsType type);
        GSMAdsData GetAdsData(GSMAdsType type);
        
        // Explicitly exposing methods for fallback strategy if needed
        void RaiseAdFailed(GSMAdsType type, Exception ex);
        
        // Core Handlers
        void HandleConfigLoaded(GSM.Ads.GSMAds.AdsConfig config);
    }
}
