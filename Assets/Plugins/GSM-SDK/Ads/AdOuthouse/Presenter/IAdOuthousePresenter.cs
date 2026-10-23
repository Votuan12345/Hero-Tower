using System;
using GSM.Models;

namespace GSM.Ads.AdOuthouse
{
    public interface IAdOuthousePresenter
    {
        void Initialize();
        bool IsVideoRewardAdsReady();
        bool IsInterstitialAdsReady();
        bool ShowVideoAds(Action onUserEarnedReward, Action onAdClosed, Action onShowFail = null);
        bool ShowInterstitial(Action onShowCompleted, Action onAdClosed, Action onShowFail = null);
        
        void AddAdOutHouseController(IAdsInterface adController);
    }
}
