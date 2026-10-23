using System;
using UnityEngine;
using GSM.Ads;
using GSM.Models;
using GSM.Ads.Core;

namespace GSM.Ads.AdInhouse
{
    /// <summary>
    /// Pure C# Presenter for InHouse Ads.
    /// Manages business logic: getting config, downloading ads, caching, and showing ads.
    /// Communicates with Coordinator via explicit fallbacks/events and controls the View.
    /// </summary>
    public class AdInhousePresenter : IAdInhousePresenter
    {
        private readonly IAdInhouseView _view;
        private readonly AdInhouseModel _model;
        
        // Define action variables exactly as events in the old controller
        public event Action<GSMAdsData> OnAdClickEvent;
        public event Action<GSMAdsData> OnAdOpenedEvent;
        public event Action<GSMAdsData> OnAdCloseEvent;
        public event Action<GSMAdsData, Exception> OnAdOpenFailEvent;
        public event Action<Exception> OnAdLoadFailEvent;

        public AdInhousePresenter(IAdInhouseView view, AdInhouseModel model)
        {
            _view = view;
            _model = model;
        }

        public void Initialize()
        {
            string savedData = _view.LoadGSMAdsData();
            _model.LoadData(savedData);
        }

        public void HandleConfigLoaded(GSM.Ads.GSMAds.AdsConfig config)
        {
            _model.UpdateConfig(config);
            _view.RemoveOldFiles(_model.AdsFolderPath, _model.FileLimitCount);
            
            if (_model.EnableFirstRequestAds)
            {
                if (_model.GetIconAd() == null) LoadAds(GSMAdsType.Icon);
                if (_model.GetInterstitialAd() == null) LoadAds(GSMAdsType.AdFullPortrait); // Approximation for initial load
                if (_model.GetVideoAd() == null) LoadAds(GSMAdsType.VideoAdPortrait);
            }
        }

        public void LoadAds(GSMAdsType type)
        {
            _model.ResetAds(type);
            
            GSMAds.LoadAds((int)type, (campaign) =>
            {
                if (campaign != null)
                {
                    campaign.ads.ForEach(element =>
                    {
                        if (!element.IsAdsAvaiable())
                        {
                            _view.StartCoroutineDownload(element, _model.AdsFolderPath, (ads) =>
                            {
                                _model.UpdateAdsData(campaign, ads);
                                SaveData();
                            });
                        }
                        else
                        {
                            _model.UpdateAdsData(campaign, element);
                            SaveData();
                        }
                    });
                }
            }, (statusCode, error) => { /* Handle error if needed */ });
        }

        public void LoadRewardedVideo()
        {
            // Note: Screen.width resolution logic is best handled by View or Coordinator.
            // For pure logic, we provide separate methods or require the View to tell us.
            // Assuming default Portrait here for logic, or we let View decide and pass to us.
            // But we can keep it simple as old code did. We'll pass `GSMAdsType` directly.
            // The actual View calls `LoadAds` with correct enum.
            // So we just expose LoadAds to public interface.
        }

        public void LoadInterstitial()
        {
            // Ditto
        }

        private void SaveData()
        {
            _view.SaveGSMAdsData(_model.SerializeData());
        }

        public bool IsVideoRewardAdsReady()
        {
            if (!_view.IsNetworkEnabled()) return false;
            return _model.GetAdsData(GSMAdsType.VideoAdPortrait) != null || 
                   _model.GetAdsData(GSMAdsType.VideoAdLandscape) != null;
        }

        public bool IsInterstitialAdsReady()
        {
            if (!_view.IsNetworkEnabled()) return false;
            return _model.GetAdsData(GSMAdsType.AdFullPortrait) != null || 
                   _model.GetAdsData(GSMAdsType.AdFullLandscape) != null;
        }

        public bool IsBannerAdsReady()
        {
            if (!_view.IsNetworkEnabled()) return false;
            return _model.GetAdsData(GSMAdsType.Banner) != null;
        }

        // ==========================================
        // Show Strategies
        // ==========================================

        public bool ShowVideoAds(Action onUserEarnedReward, Action onAdClosed, Action onShowFail = null)
        {
            GSMAdsType type = Screen.width >= Screen.height ? GSMAdsType.VideoAdLandscape : GSMAdsType.VideoAdPortrait;
            return ShowVideoAds(type, onUserEarnedReward, onAdClosed, onShowFail);
        }

        public bool ShowVideoAds(GSMAdsType type, Action onUserEarnedReward, Action onAdClosed, Action onShowFail = null)
        {
            GSMAdsData adsData = _model.GetAdsData(type);
            
            if (adsData == null)
            {
                HandleLoadFail(type);
                onShowFail?.Invoke();
                return false;
            }

            try
            {
                OnAdOpenedEvent?.Invoke(adsData);
                _view.SpawnVideoAds(adsData, onUserEarnedReward, () => {
                    OnAdCloseEvent?.Invoke(adsData);
                    onAdClosed?.Invoke();
                });
                GSMAds.ActionAds(ActionAdsData.AdsActionType.Show, (int)adsData.type, adsData.id);
                LoadAds(type); // Preload next
                return true;
            }
            catch (Exception ex)
            {
                GSMAdManagerTracking.InhouseRewardVideoEx();
                HandleShowFail(adsData, ex);
                onShowFail?.Invoke();
                return false;
            }
        }

        public bool ShowInterstitial(Action onAdClosed, Action onShowFail = null)
        {
            GSMAdsType type = Screen.width >= Screen.height ? GSMAdsType.AdFullLandscape : GSMAdsType.AdFullPortrait;
            return ShowInterstitial(type, onAdClosed, onShowFail);
        }

        public bool ShowInterstitial(GSMAdsType type, Action onAdClosed, Action onShowFail = null)
        {
            GSMAdsData adsData = _model.GetAdsData(type);
            
            if (adsData == null)
            {
                HandleLoadFail(type);
                onShowFail?.Invoke();
                return false;
            }

            try
            {
                OnAdOpenedEvent?.Invoke(adsData);
                _view.SpawnInterstitial(adsData, () => {
                    OnAdCloseEvent?.Invoke(adsData);
                    onAdClosed?.Invoke();
                });
                GSMAds.ActionAds(ActionAdsData.AdsActionType.Show, (int)adsData.type, adsData.id);
                LoadAds(type); // Preload next
                return true;
            }
            catch (Exception ex)
            {
                GSMAdManagerTracking.InhouseInterstitialEx();
                HandleShowFail(adsData, ex);
                onShowFail?.Invoke();
                return false;
            }
        }
        
        public bool ShowIconAd(GSMAdsType type)
        {
             GSMAdsData adsData = _model.GetAdsData(type);
            
            if (adsData == null)
            {
                HandleLoadFail(type);
                return false;
            }
            
            try
            {
                OnAdOpenedEvent?.Invoke(adsData);
                // View spawns it directly from other places in old logic for Icon/Banner
                GSMAds.ActionAds(ActionAdsData.AdsActionType.Show, (int)adsData.type, adsData.id);
                LoadAds(type);
                return true;
            }
            catch (Exception ex)
            {
                GSMAdManagerTracking.InhouseIconEx();
                HandleShowFail(adsData, ex);
                return false;
            }
        }

        private void HandleLoadFail(GSMAdsType type)
        {
            var ex = new Exception($"Load Ad {type.ToString()} failed");
            OnAdLoadFailEvent?.Invoke(ex);
            RaiseAdFailed(type, ex);
        }

        private void HandleShowFail(GSMAdsData adsData, Exception ex)
        {
            OnAdOpenFailEvent?.Invoke(adsData, ex);
            RaiseAdFailed(adsData != null ? adsData.type : GSM.Models.GSMAdsType.VideoAdPortrait, ex);
        }

        public void HandleAdClicked(GSMAdsData adsData)
        {
            OnAdClickEvent?.Invoke(adsData);
        }

        public void HandleAdClosed(GSMAdsData adsData)
        {
            OnAdCloseEvent?.Invoke(adsData);
        }

        public void RaiseAdFailed(GSM.Models.GSMAdsType type, Exception ex)
        {
            AdsEvents.RaiseAdFailed("AdInhouse", type, ex);
        }
        
        public GSMAdsData GetAdsData(GSMAdsType type)
        {
            return _model.GetAdsData(type);
        }
    }
}
