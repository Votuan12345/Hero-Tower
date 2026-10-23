using System;
using GSM.Ads;
using UnityEngine;

namespace GSM.Ads.AdOuthouse
{
    public class AdOuthousePresenter : IAdOuthousePresenter
    {
        private readonly AdOuthouseModel _model;
        private readonly IAdOuthouseView _view;

        public AdOuthousePresenter(IAdOuthouseView view, AdOuthouseModel model)
        {
            _view = view;
            _model = model;
        }

        public void AddAdOutHouseController(IAdsInterface adController)
        {
            _model.AddOutHouseController(adController);
        }

        public void Initialize()
        {
            // Initialization logic if any
        }

        public bool IsVideoRewardAdsReady()
        {
            foreach (var ads in _model.GetOutHouseControllers())
            {
                if (ads == null) continue;
                try
                {
                    if (ads.IsVideoRewardAdsReady())
                    {
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    GSMAdManagerTracking.OutIsRewardVideoReadyEx();
                    Debug.LogError("[AdOuthousePresenter] IsVideoRewardAdsReady: " + ex);
                }
            }
            return false;
        }

        public bool IsInterstitialAdsReady()
        {
            foreach (var ads in _model.GetOutHouseControllers())
            {
                if (ads == null) continue;
                try
                {
                    if (ads.IsInterstitialAdsReady())
                    {
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    GSMAdManagerTracking.OutIsInterstitialReadyEx();
                    Debug.LogError("[AdOuthousePresenter] IsInterstitialAdsReady: " + ex);
                }
            }
            return false;
        }

        public bool ShowVideoAds(Action onUserEarnedReward, Action onAdClosed, Action onShowFail = null)
        {
            foreach (var ads in _model.GetOutHouseControllers())
            {
                if (ads.IsVideoRewardAdsReady())
                {
                    try
                    {
                        ads.ShowVideoAds(onUserEarnedReward, onAdClosed, onShowFail);
                        return true;
                    }
                    catch (Exception ex)
                    {
                        GSMAdManagerTracking.OutRewardVideoShowEx();
                        Debug.LogError("ShowVideoAds Exception: " + ex.Message);
                        onShowFail?.Invoke();
                    }
                }
            }
            onShowFail?.Invoke();
            return false;
        }

        public bool ShowInterstitial(Action onShowCompleted, Action onAdClosed, Action onShowFail = null)
        {
            foreach (var ads in _model.GetOutHouseControllers())
            {
                if (ads.IsInterstitialAdsReady())
                {
                    try
                    {
                        ads.ShowInterstitial(onAdClosed, onShowFail);
                    }
                    catch (Exception ex)
                    {
                        GSMAdManagerTracking.OutInterstitialSdkShowEx();
                        Debug.LogError("Hàm Show SDK bị crash: " + ex.Message);
                        onShowFail?.Invoke();
                        return false;
                    }

                    try
                    {
                        onShowCompleted?.Invoke();
                    }
                    catch (Exception ex)
                    {
                        GSMAdManagerTracking.OutInterstitialOnCompletedEx();
                        Debug.LogError("Lỗi logic sau khi Show (OnShowCompleted): " + ex.Message);
                    }

                    return true;
                }
            }
            onShowFail?.Invoke();
            return false;
        }
    }
}
