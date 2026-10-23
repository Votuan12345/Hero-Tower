using System;
using GSM.Ads;

namespace GSM.Ads.Tests
{
    public class MockAdsInterface : IAdsInterface
    {
        public bool IsVideoReady { get; set; } = true;
        public bool IsInterstitialReady { get; set; } = true;

        public bool videoShown;
        public bool interstitialShown;
        public bool throwExceptionOnShowVideo;
        public bool throwExceptionOnShowInterstitial;
        public bool throwExceptionOnCompleted;

        public void LoadRewardedVideo() { }
        public bool IsVideoRewardAdsReady() => IsVideoReady;
        public void ShowVideoAds(Action onUserEarnedReward, Action onAdClosed, Action onShowFail = null)
        {
            if (throwExceptionOnShowVideo) throw new Exception("Simulated video show exception");
            videoShown = true;
            onUserEarnedReward?.Invoke();
            onAdClosed?.Invoke();
        }

        public void LoadInterstitial() { }
        public bool IsInterstitialAdsReady() => IsInterstitialReady;
        public void ShowInterstitial(Action onAdClosed, Action onShowFail = null)
        {
            if (throwExceptionOnShowInterstitial) throw new Exception("Simulated interstitial show exception");
            interstitialShown = true;
            onAdClosed?.Invoke();
        }
    }
}
