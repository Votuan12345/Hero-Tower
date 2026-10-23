using GSM.Ads.AdInhouse;
using GSM.Models;
using GSM.Ads;
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace GSM
{
    // Keeping exactly the same class name and namespace "GSM"
    public class AdInhouseController : MonoBehaviour, IAdsInterface, IAdInhouseView
    {
        private static AdInhouseController instance;
        [SerializeField] private GSM.Ads.GSMVideoAds landscapeVideoAdsPrefab, verticalVideoAdsPrefab;
        [SerializeField] private GSM.Ads.GSMInterstitialAds landscapeInterstitialAdsPrefab, verticalInterstitialAdsPrefab;

        public static AdInhouseController Instance => instance;

        private AdInhousePresenter _presenter;
        public IAdInhousePresenter Presenter => GetPresenter();
        private AdInhouseModel _model;

        // Keeping public events exactly the same
        public static event Action<GSMAdsData> OnAdClickEvent;
        public static event Action<GSMAdsData> OnAdOpenedEvent;
        public static event Action<GSMAdsData> OnAdCloseEvent;
        public static event Action<GSMAdsData, Exception> OnAdOpenFailEvent;
        public static event Action<Exception> OnAdLoadFailEvent;

        private string keyData = "gsm_ads_inhouse";

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                GetPresenter();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            if (instance == this)
            {
                _presenter.Initialize();
                var gsmInstance = GSM.Core.GSMCore.Instance;
                if (gsmInstance != null)
                {
                    GSM.Core.GSMCore.OnLoginSuccess += () => GetConfig();
                    if (gsmInstance.IsLoggedIn) GetConfig();
                }
            }
        }
        private AdInhousePresenter GetPresenter()
        {
            if (_presenter != null) return _presenter;
            _model = new AdInhouseModel(Application.persistentDataPath, null);
            _presenter = new AdInhousePresenter(this, _model);

            // Route Presenter events to static events for backward compatibility
            _presenter.OnAdClickEvent += data => OnAdClickEvent?.Invoke(data);
            _presenter.OnAdOpenedEvent += data => OnAdOpenedEvent?.Invoke(data);
            _presenter.OnAdCloseEvent += data => OnAdCloseEvent?.Invoke(data);
            _presenter.OnAdOpenFailEvent += (data, ex) => OnAdOpenFailEvent?.Invoke(data, ex);
            _presenter.OnAdLoadFailEvent += ex => OnAdLoadFailEvent?.Invoke(ex);
            return _presenter;
        }
        private void GetConfig()
        {
            GSM.Ads.GSMAds.GetConfig(config =>
            {
                _presenter.HandleConfigLoaded(config);
            });
        }

        // ===============================================
        // IAdInhouseView Implementation
        // ===============================================

        public void SaveGSMAdsData(string serializedData)
        {
            try
            {
                PlayerPrefs.SetString(keyData, serializedData);
                PlayerPrefs.Save();
            }
            catch (Exception) { }
        }

        public string LoadGSMAdsData()
        {
            return PlayerPrefs.GetString(keyData, "");
        }

        public void StartCoroutineDownload(AdsItem element, string folderPath, Action<AdsItem> onComplete)
        {
            StartCoroutine(DownloadFile(element, folderPath, onComplete));
        }

        IEnumerator DownloadFile(AdsItem ads, string folderPath, Action<AdsItem> onComplete)
        {
            using (UnityWebRequest www = UnityWebRequest.Get(ads.url))
            {
                yield return www.SendWebRequest();
                if (www.result == UnityWebRequest.Result.ConnectionError || www.result == UnityWebRequest.Result.ProtocolError)
                {
                    Debug.LogError(www.error);
                }
                else
                {
                    try
                    {
                        if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);
                        string path = Path.Combine(folderPath, ads.name);
                        File.WriteAllBytes(path, www.downloadHandler.data);
                        onComplete?.Invoke(ads);
                    }
                    catch (Exception) { }
                }
            }
        }

        public void RemoveOldFiles(string folderPath, int limit)
        {
            try
            {
                if (Directory.Exists(folderPath))
                {
                    string[] files = Directory.GetFiles(folderPath);
                    if (files.Length >= limit)
                    {
                        foreach (string filePath in files) File.Delete(filePath);
                    }
                }
            }
            catch (Exception) { }
        }

        public bool IsNetworkEnabled()
        {
            return Application.internetReachability != NetworkReachability.NotReachable;
        }

        public void SpawnVideoAds(GSMAdsData adsData, Action onUserEarnedReward, Action onAdClosed)
        {
            if (adsData.type == GSMAdsType.VideoAdLandscape)
                landscapeVideoAdsPrefab.Spawn(adsData, onUserEarnedReward, onAdClosed, OnClickAd, OnCLoseAd);
            else
                verticalVideoAdsPrefab.Spawn(adsData, onUserEarnedReward, onAdClosed, OnClickAd, OnCLoseAd);
        }

        public void SpawnInterstitial(GSMAdsData adsData, Action onAdClosed)
        {
            if (adsData.type == GSMAdsType.AdFullLandscape)
                landscapeInterstitialAdsPrefab.Spawn(adsData, onAdClosed, OnClickAd, OnCLoseAd);
            else
                verticalInterstitialAdsPrefab.Spawn(adsData, onAdClosed, OnClickAd, OnCLoseAd);
        }

        // ===============================================
        // Public API / IAdsInterface implementation
        // ===============================================

        public bool IsLandScape() => Screen.width >= Screen.height;

        public void LoadIconAd() => _presenter.LoadAds(GSMAdsType.Icon);
        public void LoadBannerAd() => _presenter.LoadAds(GSMAdsType.Banner);
        public void LoadRewardedVideo() => _presenter.LoadAds(IsLandScape() ? GSMAdsType.VideoAdLandscape : GSMAdsType.VideoAdPortrait);
        public void LoadInterstitial() => _presenter.LoadAds(IsLandScape() ? GSMAdsType.AdFullLandscape : GSMAdsType.AdFullPortrait);

        public bool IsBannerAdsReady() => _presenter.IsBannerAdsReady();
        public bool IsVideoRewardAdsReady() => _presenter.IsVideoRewardAdsReady();
        public bool IsInterstitialAdsReady() => _presenter.IsInterstitialAdsReady();

        public void ShowVideoAds(Action onUserEarnedReward, Action onAdClosed = null, Action onShowFail = null)
        {
            _presenter.ShowVideoAds(IsLandScape() ? GSMAdsType.VideoAdLandscape : GSMAdsType.VideoAdPortrait, onUserEarnedReward, onAdClosed, onShowFail);
        }

        public void ShowInterstitial(Action onAdClosed, Action onShowFail = null)
        {
            _presenter.ShowInterstitial(IsLandScape() ? GSMAdsType.AdFullLandscape : GSMAdsType.AdFullPortrait, onAdClosed, onShowFail);
        }

        public void OnShowIconAd(Action<GSMAdsData> onOpenAd)
        {
            var adsData = _presenter.GetAdsData(GSMAdsType.Icon);
            _presenter.ShowIconAd(GSMAdsType.Icon);
            onOpenAd?.Invoke(adsData);
        }

        public void OnShowBannderAd(Action<GSMAdsData> onOpenAd)
        {
            var adsData = _presenter.GetAdsData(GSMAdsType.Banner);
            _presenter.ShowIconAd(GSMAdsType.Banner);
            onOpenAd?.Invoke(adsData);
        }

        public void OnShowSquareAd(Action<GSMAdsData> onOpenAd)
        {
            var adsData = _presenter.GetAdsData(GSMAdsType.Square);
            _presenter.ShowIconAd(GSMAdsType.Square);
            onOpenAd?.Invoke(adsData);
        }

        public GSMAdsData GetAdsData(GSMAdsType type) => _presenter.GetAdsData(type);

        internal void OnClickAd(GSMAdsData adsData)
        {
            _presenter.HandleAdClicked(adsData);
            Application.OpenURL(adsData.urlRedirect);
        }

        internal void OnCLoseAd(GSMAdsData adsData)
        {
            _presenter.HandleAdClosed(adsData);
        }
    }
}