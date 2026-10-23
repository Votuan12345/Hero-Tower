using GSM.Ads;
using System;

public class CustomAdsController : GSMAdManager
{
    private static CustomAdsController instance;
    public static CustomAdsController Instance { get { return instance; } }
    protected override void Start()
    {
        base.Start();
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
            Destroy(gameObject);
    }
    public override bool CanShowAds(string adsName)
    {
        // Tùy biến cho phép show Ads theo setting
        return base.CanShowAds(adsName);
    }
    public override bool IsInterstitialReady()
    {
        return base.IsInterstitialReady();
    }
    public override bool IsRewardVideoAdsReady()
    {
        return base.IsRewardVideoAdsReady();
    }
    public override void ShowInterstitial(Action OnShowCompleted = null, Action onAdClosed = null, Action onShowFail = null, Action onThrottleError = null)
    {
        base.ShowInterstitial(OnShowCompleted, onAdClosed, onShowFail, onThrottleError);
    }
    public override void ShowVideoAds(Action onUserEarnedReward = null, Action onAdClosed = null, Action onShowFail = null, Action onThrottleError = null)
    {
        base.ShowVideoAds(onUserEarnedReward, onAdClosed, onShowFail, onThrottleError);
    }

}
