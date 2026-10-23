using GSM.Ads;
using System;
using UnityEngine;

public class SampleIronSourceAdsController : MonoBehaviour, IAdsInterface
{
    public bool IsInterstitialAdsReady()
    {
        //Implement IsInterstitialAdsReady Code
        return false;
    }

    public bool IsVideoRewardAdsReady()
    {
        //Implement IsVideoRewardAdsReady Code
        return false;
    }

    public void LoadInterstitial()
    {
        //Implement LoadInterstitial Code
    }

    public void LoadRewardedVideo()
    {
        //Implement LoadRewardedVideo Code
    }

    public void ShowInterstitial(Action onAdClosed, Action onShowFail = null)
    {
        //Implement ShowInterstitial Code
    }

    public void ShowVideoAds(Action onUserEarnedReward, Action onAdClosed, Action onShowFail = null)
    {
        //Implement ShowVideoAds Code
    }
}
