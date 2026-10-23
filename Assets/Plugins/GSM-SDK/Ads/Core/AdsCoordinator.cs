using System;
using UnityEngine;
using GSM.Ads;
using GSM.Core;
using GSM.Ads.AdInhouse;
using GSM.Ads.AdOuthouse;
using GSM.Models;

namespace GSM.Ads.Core
{
    /// <summary>
    /// The Central Coordinator for the Ads module.
    /// Resides on a central GameObject (e.g., GSMCore) and manages the fallback 
    /// strategies between AdInhouse and AdOuthouse without them knowing about each other.
    /// </summary>
    public class AdsCoordinator : MonoBehaviour
    {
        private IAdInhousePresenter inhousePresenter;
        private IAdOuthousePresenter outhousePresenter;

        public IAdInhousePresenter GetInhousePresenter() => inhousePresenter;
        public IAdOuthousePresenter GetOuthousePresenter() => outhousePresenter;

        private void OnEnable()
        {
            AdsEvents.OnVideoAdRequested += HandleVideoAdRequested;
            AdsEvents.OnInterstitialRequested += HandleInterstitialRequested;
        }

        private void OnDisable()
        {
            AdsEvents.OnVideoAdRequested -= HandleVideoAdRequested;
            AdsEvents.OnInterstitialRequested -= HandleInterstitialRequested;
        }

        public void Bind(IAdInhousePresenter inhouse, IAdOuthousePresenter outhouse)
        {
            inhousePresenter = inhouse;
            outhousePresenter = outhouse;
        }

        private void HandleVideoAdRequested(Action onUserEarnedReward, Action onAdClosed, Action onShowFail)
        {
            GSMAdsType type = Screen.width >= Screen.height ? GSMAdsType.VideoAdLandscape : GSMAdsType.VideoAdPortrait;

            GSMAds.GetAdSource((int)type, (adSourceType) =>
            {
                try
                {
                    bool showOutHouse = true;
                    bool allowInHouse = true;

                    if (adSourceType == AdSourceType.InHouse)
                    {
                        showOutHouse = false;
                        bool inHouseResult = ShowVideoAdsInHouse(type, onUserEarnedReward, onAdClosed, onShowFail);
                        if (!inHouseResult)
                        {
                            showOutHouse = true;
                            allowInHouse = false;
                            inhousePresenter?.LoadAds(type);
                        }
                    }

                    if (showOutHouse)
                    {
                        bool outHouseResult = ShowVideoAdsOutHouse(onUserEarnedReward, onAdClosed, onShowFail);
                        if (!outHouseResult && allowInHouse)
                        {
                            bool inHouseResult = ShowVideoAdsInHouse(type, onUserEarnedReward, onAdClosed, onShowFail);
                            if (!inHouseResult)
                            {
                                inhousePresenter?.LoadAds(type);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    GSMAdManagerTracking.CoordRewardVideoEx();
                    Debug.LogError("[AdsCoordinator] HandleVideoAdRequested: " + ex);
                }
            });
        }

        private void HandleInterstitialRequested(Action onShowCompleted, Action onAdClosed, Action onShowFail)
        {
            GSMAdsType type = Screen.width >= Screen.height ? GSMAdsType.AdFullLandscape : GSMAdsType.AdFullPortrait;

            GSMAds.GetAdSource((int)type, (adSourceType) =>
            {
                try
                {
                    bool showOutHouse = true;
                    bool allowInHouse = true;

                    if (adSourceType == AdSourceType.InHouse)
                    {
                        showOutHouse = false;
                        bool inHouseResult = ShowInterstitialInHouse(type, onAdClosed, onShowFail);
                        // Trigger completion regardless of InHouse showing implementation detail (preserving old behavior)
                        if (inHouseResult) onShowCompleted?.Invoke();

                        if (!inHouseResult)
                        {
                            showOutHouse = true;
                            allowInHouse = false;
                            inhousePresenter?.LoadAds(type);
                        }
                    }

                    if (showOutHouse)
                    {
                        bool outHouseResult = ShowInterstitialOutHouse(onShowCompleted, onAdClosed, onShowFail);

                        if (!outHouseResult && allowInHouse)
                        {
                            GSMCore.Instance?.LogWarning("No Ads OutHouse");
                            bool inHouseResult = ShowInterstitialInHouse(type, onAdClosed, onShowFail);
                            if (inHouseResult) onShowCompleted?.Invoke();

                            if (!inHouseResult)
                            {
                                GSMCore.Instance?.LogWarning("No Ads Inhouse");
                                inhousePresenter?.LoadAds(type);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    GSMAdManagerTracking.CoordInterstitialEx();
                    Debug.LogError("[AdsCoordinator] HandleInterstitialRequested: " + ex);
                }
            });
        }

        // ==========================================
        // Helper Methods for Module Execution
        // ==========================================

        private bool ShowVideoAdsInHouse(GSMAdsType type, Action onUserEarnedReward, Action onAdClosed, Action onShowFail)
        {
            if (inhousePresenter != null && inhousePresenter.GetAdsData(type) != null)
            {
                return inhousePresenter.ShowVideoAds(type, onUserEarnedReward, onAdClosed, onShowFail);
            }
            return false;
        }

        private bool ShowVideoAdsOutHouse(Action onUserEarnedReward, Action onAdClosed, Action onShowFail)
        {
            if (outhousePresenter != null && outhousePresenter.IsVideoRewardAdsReady())
            {
                return outhousePresenter.ShowVideoAds(onUserEarnedReward, onAdClosed, onShowFail);
            }
            return false;
        }

        private bool ShowInterstitialInHouse(GSMAdsType type, Action onAdClosed, Action onShowFail)
        {
            if (inhousePresenter != null && inhousePresenter.GetAdsData(type) != null)
            {
                return inhousePresenter.ShowInterstitial(type, onAdClosed, onShowFail);
            }
            return false;
        }

        private bool ShowInterstitialOutHouse(Action onShowCompleted, Action onAdClosed, Action onShowFail)
        {
            if (outhousePresenter != null && outhousePresenter.IsInterstitialAdsReady())
            {
                return outhousePresenter.ShowInterstitial(onShowCompleted, onAdClosed, onShowFail);
            }
            return false;
        }
    }
}
