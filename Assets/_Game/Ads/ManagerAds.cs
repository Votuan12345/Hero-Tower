using AppsFlyerSDK;
using Firebase.Analytics;
using Firebase.Extensions;

using Firebase.RemoteConfig;

//using Gadsme;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using static MaxSdkBase;
using static UnityEngine.Rendering.DebugUI;

public class ManagerAds : MonoBehaviour
{
    public static ManagerAds ins;

    [Header("Advertisement Key")] public string SDK_KEY;

    //ID Banner
    [Header("Banner Options - Max")] public string bannerAdUnitId = "YOUR_ANDROID_BANNER_AD_UNIT_ID";
    public Color colorBanner = new Color(255, 255, 255);

    //ID Interstitial
    [Header("Interstitial Options - Max")] public string interstitialAdUnitId = "YOUR_ANDROID_INTERSTITIAL_AD_UNIT_ID";

    //ID Interstitial
    [Header("RewardedAds Options - Max")] public string rewardedAdsAdUnitId = "YOUR_ANDROID_REWARDEDADS_AD_UNIT_ID";

    [Header("Other")] private bool receivedRewardComplete = false;
    private UnityAction OnInterstitialClosed;
    private UnityAction<bool> OnCompleteRewardMethod;

    public int firstOpenTime = 90;
    public int timeShowAds = 30;
    public bool isMarketing;
    private int isFirstOpen = 0;
    private const string LoadingSceneName = "Loading";

    public enum BannerState
    {
        None,
        Admob,
        Max
    }

    private BannerState currentBanner = BannerState.None;

    private bool admobReady = false;
    private bool maxReady = false;

    private void Awake()
    {
        ins = this;
        DontDestroyOnLoad(this.gameObject);
    }

    private void OnEnable()
    {
        InitAds();
        InitFbase();
    }

    public void Start()
    {
        StarCMP_Admob();
        isFirstOpen = PlayerPrefs.GetInt("isFirstOpen", 0);
    }

    void InitAds()
    {
        MobileAds.SetiOSAppPauseOnBackground(true);
        MobileAds.RaiseAdEventsOnUnityMainThread = true;
    }

    public void InitLoadAds()
    {
        MobileAds.Initialize((initStatus) =>
        {
            AppStateEventNotifier.AppStateChanged += OnAppStateChanged;
            LoadAppOpenAd();
            LoadBannerAd();
            HideBannerAd();
            LoadInterstitialAdAmob();
        });
        Debug.Log("ManagerAds MAX Start");
        InitializeMAX();
    }

    //
    void InitializeMAX()
    {
        MaxSdk.SetSdkKey(SDK_KEY);

        MaxSdkCallbacks.OnSdkInitializedEvent += (MaxSdkBase.SdkConfiguration sdkConfiguration) =>
        {
            // AppLovin SDK is initialized, start loading ads
            InitEvents();
            //InitializeMRecAds();
        };
        //Add Init Event
        MaxSdk.InitializeSdk();
    }

    private bool isAdsShowing = false;

    private void LoadAds()
    {
        LoadBannerMax();
        HideBannerMax();
        LoadInterstitialMax();
        LoadRewardedAd();
        MaxSdk.LoadAppOpenAd(AppOpenAdUnitId);
    }

    private void OnBannerAdLoadedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        maxReady = true;
    }

    private void OnBannerAdLoadFailedEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo)
    {
        maxReady = false;
    }

    private void OnBannerAdClickedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
    }

    private void OnBannerAdRevenuePaidEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
    }

    private void OnBannerAdExpandedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
    }

    private void OnBannerAdCollapsedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
    }

    /////////////////////////interstitialAd////////////////////////////////////
    //////////////////////////////////////////////////////////////////////////

    int retryAttemptInterstitialAd;

    public void InitializeInterstitialAds()
    {
        // Load the first interstitial
        LoadInterstitialMax();
    }

    private void OnInterstitialLoadedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        // Interstitial ad is ready for you to show. MaxSdk.IsInterstitialReady(adUnitId) now returns 'true'

        // Reset retry attempt
        retryAttemptInterstitialAd = 0;
    }

    private void OnInterstitialLoadFailedEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo)
    {
        // Interstitial ad failed to load 
        // AppLovin recommends that you retry with exponentially higher delays, up to a maximum delay (in this case 64 seconds)

        retryAttemptInterstitialAd++;
        double retryDelay = Math.Pow(2, Math.Min(6, retryAttemptInterstitialAd));

        Invoke("LoadInterstitial", (float)retryDelay);
    }

    private void OnInterstitialDisplayedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
    }

    private void OnInterstitialAdFailedToDisplayEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo,
        MaxSdkBase.AdInfo adInfo)
    {
        // Interstitial ad failed to display. AppLovin recommends that you load the next ad.
        LoadInterstitialMax();
        ShowBanner();
        isAdsShowing = false;
    }

    private void OnInterstitialClickedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
    }

    private void OnInterstitialHiddenEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        // Interstitial ad is hidden. Pre-load the next ad.
        LoadInterstitialMax();
        CompleteInterstitial();
        ShowBanner();
        isAdsShowing = false;
    }


    /////////////////////////RewardedAds////////////////////////////
    ////////////////////////////////////////////////////////////////

    int retryAttemptRewardedAds;

    public void InitializeRewardedAds()
    {
        // Load the first rewarded ad
        LoadRewardedAd();
    }

    private void OnRewardedAdLoadedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        // Rewarded ad is ready for you to show. MaxSdk.IsRewardedAdReady(adUnitId) now returns 'true'.

        // Reset retry attempt
        retryAttemptRewardedAds = 0;
    }

    private void OnRewardedAdLoadFailedEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo)
    {
        // Rewarded ad failed to load 
        // AppLovin recommends that you retry with exponentially higher delays, up to a maximum delay (in this case 64 seconds).

        retryAttemptRewardedAds++;
        double retryDelay = Math.Pow(2, Math.Min(6, retryAttemptRewardedAds));

        Invoke("LoadRewardedAd", (float)retryDelay);
    }

    private void OnRewardedAdDisplayedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
    }

    private void OnRewardedAdFailedToDisplayEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo,
        MaxSdkBase.AdInfo adInfo)
    {
        // Edit
        receivedRewardComplete = false;
        CompleteRewardedVideo(false);
        isAdsShowing = false;

        // Rewarded ad failed to display. AppLovin recommends that you load the next ad.
        LoadRewardedAd();
    }

    private void OnRewardedAdClickedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
    }

    private void OnRewardedAdHiddenEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        // Rewarded ad is hidden. Pre-load the next ad
        ShowBanner();
        isAdsShowing = false;
        LoadRewardedAd();
    }

    private void OnRewardedAdReceivedRewardEvent(string adUnitId, MaxSdk.Reward reward, MaxSdkBase.AdInfo adInfo)
    {
        // The rewarded ad displayed and the user should receive the reward.
        receivedRewardComplete = true;
        CompleteRewardedVideo(true);
    }
    private void InitEvents()
    {
        LoadRewardedAd();
        // Attach callback
        MaxSdkCallbacks.Rewarded.OnAdLoadedEvent += OnRewardedAdLoadedEvent;
        MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent += OnRewardedAdLoadFailedEvent;
        MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent += OnRewardedAdDisplayedEvent;
        MaxSdkCallbacks.Rewarded.OnAdClickedEvent += OnRewardedAdClickedEvent;
        MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent += OnRevenueMAXPaidEvent;
        MaxSdkCallbacks.Rewarded.OnAdHiddenEvent += OnRewardedAdHiddenEvent;
        MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent += OnRewardedAdFailedToDisplayEvent;
        MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent += OnRewardedAdReceivedRewardEvent;

        LoadInterstitialMax();
        // Attach callback
        MaxSdkCallbacks.Interstitial.OnAdLoadedEvent += OnInterstitialLoadedEvent;
        MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent += OnInterstitialLoadFailedEvent;
        MaxSdkCallbacks.Interstitial.OnAdDisplayedEvent += OnInterstitialDisplayedEvent;
        MaxSdkCallbacks.Interstitial.OnAdClickedEvent += OnInterstitialClickedEvent;
        MaxSdkCallbacks.Interstitial.OnAdHiddenEvent += OnInterstitialHiddenEvent;
        MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent += OnInterstitialAdFailedToDisplayEvent;
        MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent += OnRevenueMAXPaidEvent;
        // Banners are automatically sized to 320×50 on phones and 728×90 on tablets
        // You may call the utility method MaxSdkUtils.isTablet() to help with view sizing adjustments
        var adViewConfiguration = new MaxSdk.AdViewConfiguration(MaxSdk.AdViewPosition.BottomCenter);
        MaxSdk.CreateBanner(bannerAdUnitId, adViewConfiguration);
        // Adaptive banner: chiều rộng theo màn hình
        MaxSdk.SetBannerExtraParameter(bannerAdUnitId, "adaptive_banner", "true");

        // Set background or background color for banners to be fully functional
        MaxSdk.SetBannerBackgroundColor(bannerAdUnitId, colorBanner);

        LoadBannerMax();
        HideBannerMax();

        MaxSdkCallbacks.Banner.OnAdLoadedEvent += OnBannerAdLoadedEvent;
        MaxSdkCallbacks.Banner.OnAdLoadFailedEvent += OnBannerAdLoadFailedEvent;
        MaxSdkCallbacks.Banner.OnAdClickedEvent += OnBannerAdClickedEvent;
        MaxSdkCallbacks.Banner.OnAdRevenuePaidEvent += OnRevenueMAXPaidEvent;
        MaxSdkCallbacks.Banner.OnAdExpandedEvent += OnBannerAdExpandedEvent;
        MaxSdkCallbacks.Banner.OnAdCollapsedEvent += OnBannerAdCollapsedEvent;

        MaxSdk.LoadAppOpenAd(AppOpenAdUnitId);
        MaxSdkCallbacks.AppOpen.OnAdHiddenEvent += OnAppOpenDismissedEvent;
        MaxSdkCallbacks.AppOpen.OnAdRevenuePaidEvent += OnRevenueMAXPaidEvent;
    }

    public void LoadBannerMax()
    {
        MaxSdk.LoadBanner(bannerAdUnitId);
    }

    public void ShowBannerMax()
    {
        if (isMarketing) return;
        if (!maxReady)
            return;

        HideBannerAd();

        MaxSdk.ShowBanner(bannerAdUnitId);

        currentBanner = BannerState.Max;

        Debug.Log("SHOW MAX");
    }
    public void HideBannerMax()
    {
        MaxSdk.HideBanner(bannerAdUnitId);

        if (currentBanner == BannerState.Max)
            currentBanner = BannerState.None;
    }

    public void ShowBanner()
    {
        if (isMarketing) return;
        if (admobReady)
        {
            ShowBannerAd();
        }
        else if (maxReady)
        {
            ShowBannerMax();
        }
        else
        {
            ShowBannerMax();
        }
    }

    public void HideBanner()
    {
        HideBannerAd();
        HideBannerMax();

        currentBanner = BannerState.None;
    }

    public bool CanShowInterstitialMax()
    {
        return MaxSdk.IsInterstitialReady(interstitialAdUnitId);
    }

    private void LoadInterstitialMax()
    {
        MaxSdk.LoadInterstitial(interstitialAdUnitId);
    }

    public void ShowInterstitialMax(string placement)
    {
        if (isMarketing) return;

        if (MaxSdk.IsInterstitialReady(interstitialAdUnitId))
        {
            MaxSdk.ShowInterstitial(interstitialAdUnitId, placement);
            isAdsShowing = true;
            HideBanner();
            FirebaseAnalytics.LogEvent("SHOW_INTER");
        }
        else
        {
            LoadInterstitialMax();
        }
    }

    private void CompleteInterstitial()
    {
        if (OnInterstitialClosed != null)
        {
            OnInterstitialClosed();
            OnInterstitialClosed = null;
        }
    }

    private void LoadRewardedAd()
    {
        MaxSdk.LoadRewardedAd(rewardedAdsAdUnitId);
    }

    public void ShowRewarded(UnityAction<bool> callback = null, string placeId = "")
    {
        if (isMarketing)
        {
            callback?.Invoke(true);
            return;
        }
        if (MaxSdk.IsRewardedAdReady(rewardedAdsAdUnitId))
        {
            receivedRewardComplete = false;
            OnCompleteRewardMethod = callback;
            MaxSdk.ShowRewardedAd(rewardedAdsAdUnitId, placeId);
            isAdsShowing = true;
            HideBanner();
            FirebaseAnalytics.LogEvent("SHOW_REWARDED");
        }
        else
        {
            callback?.Invoke(false);
            LoadRewardedAd();
        }
    }

    private void CompleteRewardedVideo(bool success)
    {
        var callback = OnCompleteRewardMethod;
        OnCompleteRewardMethod = null;
        callback?.Invoke(success);
    }

    public void SetTopLeftPosBannerMax()
    {
        MaxSdk.UpdateBannerPosition(bannerAdUnitId, MaxSdkBase.AdViewPosition.TopLeft);
        Debug.Log("Set top left position");
    }

    public void ResetPosBannerMax()
    {
        MaxSdk.UpdateBannerPosition(bannerAdUnitId, MaxSdkBase.AdViewPosition.BottomCenter);
        Debug.Log("Set bottom center position");
    }

    #region Rev MAX to Firebase && AFF

    private void OnRevenueMAXPaidEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        // Ad revenue paid. Use this callback to track user revenue.
        SendRevenueMAXToFirebase(adInfo);
    }

    private void SendRevenueMAXToFirebase(MaxSdkBase.AdInfo adInfo)
    {
        if (adInfo == null) return;
        if (adInfo.Revenue < 0) return;
        if (adInfo.Revenue >= 1) return;


        Firebase.Analytics.Parameter[] adParameters =
        {
            new Firebase.Analytics.Parameter("ad_platform", "Applovin"),
            new Firebase.Analytics.Parameter("ad_source", adInfo.NetworkName),
            new Firebase.Analytics.Parameter("ad_unit_name", adInfo.AdUnitIdentifier),
            new Firebase.Analytics.Parameter("ad_format", adInfo.AdFormat),
            new Firebase.Analytics.Parameter("currency", "USD"),
            new Firebase.Analytics.Parameter("value", adInfo.Revenue)
        };
        FirebaseAnalytics.LogEvent("ad_impression", adParameters);
        FirebaseAnalytics.LogEvent("ad_impression_rocket", adParameters);

        //If using AppsFlyer
        var dic = new Dictionary<string, string>
        {
            { "ad_unit_name", adInfo.AdUnitIdentifier },
            { "ad_format", adInfo.AdFormat }
        };

        //For SDK 6.15.0 and above. Uses the ad revenue SDK API.
        var logRevenue = new AFAdRevenueData(
            adInfo.NetworkName, MediationNetwork.ApplovinMax, "USD", adInfo.Revenue);
        AppsFlyer.logAdRevenue(logRevenue, dic);
    }

    #endregion

    #region =============== EVENT ADREVENUE ADMOD=================

    public void SendRevenueAdmob(AdValue args)
    {
        SendRevenueAdmodToFirebase(args);
        SendRevenueAdmodToAppFlyer(args);
    }

    public void SendRevenueAdmodToFirebase(AdValue args)
    {
        if (args == null) return;
        double value = args.Value * 0.000001f;

        if (value < 0) return;
        if (value >= 1) return;

        Firebase.Analytics.Parameter[] adParameters =
        {
            new Firebase.Analytics.Parameter("ad_source", "admob"),
            new Firebase.Analytics.Parameter("ad_format", "app_open"),
            new Firebase.Analytics.Parameter("currency", "USD"),
            new Firebase.Analytics.Parameter("value", value)
        };
        FirebaseAnalytics.LogEvent("ad_impression", adParameters);
    }
    public void SendRevenueAdmodToAppFlyer(AdValue args)
    {
        if (args == null)
            return;

        // AdMob trả về micro-units
        double value = args.Value * 0.000001f;
        if (value < 0) return;
        if (value >= 1) return;

        Dictionary<string, string> additionalParams = new Dictionary<string, string>();
        additionalParams.Add(AdRevenueScheme.AD_TYPE, "Interstitial");
        var adRevenueData = new AFAdRevenueData("admob", MediationNetwork.GoogleAdMob, args.CurrencyCode, value);
        AppsFlyer.logAdRevenue(adRevenueData, additionalParams);
    }

    #endregion


    #region OPEN ADS - ADMOD

    //-------------------------------OPEN ADS----------------------------------------
    [Header("App Open Ads - ADMOD")]
    // These ad units are configured to always serve test ads.
    public string _adUnitId = "ca-app-pub-3940256099942544/9257395921";
    private AppOpenAd appOpenAd;

    private void OnDestroy()
    {
        // Always unlisten to events when complete.
        AppStateEventNotifier.AppStateChanged -= OnAppStateChanged;
        CancelInvoke(nameof(LoadInterstitialAdAmob));
        DestroyInterstitialAd();
    }
    public bool IsAdAvailable()
    {
        if (appOpenAd != null && appOpenAd.CanShowAd())
        {
            return true;
        }
        return false;
    }

    /// <summary>
    /// Loads the app open ad.
    /// </summary>
    public void LoadAppOpenAd()
    {
        // Clean up the old ad before loading a new one.
        if (appOpenAd != null)
        {
            appOpenAd.Destroy();
            appOpenAd = null;
        }

        Debug.Log("Loading the app open ad.");

        // Create our request used to load the ad.
        var adRequest = new AdRequest();

        // send the request to load the ad.
        AppOpenAd.Load(_adUnitId, adRequest,
            (AppOpenAd ad, LoadAdError error) =>
            {
                // if error is not null, the load request failed.
                if (error != null || ad == null)
                {
                    Debug.LogError("app open ad failed to load an ad " +
                                   "with error : " + error);
                    return;
                }

                Debug.Log("App open ad loaded with response : "
                          + ad.GetResponseInfo());

                appOpenAd = ad;
                RegisterEventHandlers(ad);
            });
    }
    private int countLoadOpenAds = 0;
    private void ReLoadOpenAds()
    {
        if (countLoadOpenAds < 11)
        {
            countLoadOpenAds++;
            LoadAppOpenAd();
        }
    }
    private void RegisterEventHandlers(AppOpenAd ad)
    {
        // Raised when the ad is estimated to have earned money.
        ad.OnAdPaid += (AdValue adValue) =>
        {
            SendRevenueAdmob(adValue);
        };
        // Raised when an impression is recorded for an ad.
        ad.OnAdImpressionRecorded += () =>
        {
            Debug.Log("App open ad recorded an impression.");
        };
        // Raised when a click is recorded for an ad.
        ad.OnAdClicked += () =>
        {
            Debug.Log("App open ad was clicked.");
        };
        // Raised when an ad opened full screen content.
        ad.OnAdFullScreenContentOpened += () =>
        {
            Debug.Log("App open ad full screen content opened.");
        };

        // Raised when the ad closed full screen content.
        ad.OnAdFullScreenContentClosed += () =>
        {
            Debug.Log("App open ad full screen content closed.");
            if (SceneManager.GetActiveScene().name != LoadingSceneName)
            {
                ShowBanner();
            }
            LoadAppOpenAd();
        };
        // Raised when the ad failed to open full screen content.
        ad.OnAdFullScreenContentFailed += (AdError error) =>
        {
            Debug.LogError("App open ad failed to open full screen content " +
                           "with error : " + error);
            ReLoadOpenAds();
            if (SceneManager.GetActiveScene().name != LoadingSceneName)
            {
                ShowBanner();
            }
        };
    }

    private void OnAppStateChanged(AppState state)
    {
        Debug.Log("App State changed to : " + state);

        // if the app is Foregrounded and the ad is available, show it.
        if (state == AppState.Foreground && SceneManager.GetActiveScene().name != LoadingSceneName && !isAdsShowing)
        {
            ShowAppOpenAdAdMob();
        }
    }
 
    public void ShowAppOpenAdAdMob()
    {
        if (isMarketing) return;
        if (isFirstOpen == 0)
        {
            isFirstOpen = 1;
            PlayerPrefs.SetInt("isFirstOpen", 1);
        }
        else
        {
            if (IsAdAvailable())
            {
                Debug.Log("Showing app open ad.");
                appOpenAd.Show();
                if (SceneManager.GetActiveScene().name != LoadingSceneName)
                {
                    HideBanner();
                }
            }
            else
            {
                Debug.LogError("App open ad is not ready yet.");
                LoadAppOpenAd();
                ShowAppOpenAdMax("OnAppStateChange");
            }
        }
    }

    #endregion

    #region OPEN ADS - MAX

    //-------------------------------OPEN ADS----------------------------------------
    [Header("App Open - MAX")]
    public string AppOpenAdUnitId = "«Android-ad-unit-ID»";
    public void OnAppOpenDismissedEvent(string adUnitId, MaxSdk.AdInfo adInfo)
    {
        MaxSdk.LoadAppOpenAd(AppOpenAdUnitId);
        if (SceneManager.GetActiveScene().name != LoadingSceneName)
        {
            ShowBanner();
        }
    }

    //private void OnApplicationPause(bool pauseStatus)
    //{
    //    if (!pauseStatus && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != LoadingSceneName &&
    //        !isAdsShowing)
    //    {
    //        ShowAppOpenAdMax("OnAppStateChange");
    //    }
    //}


    public void ShowAppOpenAdMax(string placement)
    {
        if (isMarketing) return;
        if (isFirstOpen == 0)
        {
            isFirstOpen = 1;
            PlayerPrefs.SetInt("isFirstOpen", 1);
        }
        else
        {
            if (IsAppOpenAdReadyMax())
            {
                MaxSdk.ShowAppOpenAd(AppOpenAdUnitId);
                if (SceneManager.GetActiveScene().name != LoadingSceneName)
                {
                    HideBanner();
                }
            }
            else
            {
                MaxSdk.LoadAppOpenAd(AppOpenAdUnitId);
            }
        }
    }

    public bool IsAppOpenAdReadyMax()
    {
        return MaxSdk.IsAppOpenAdReady(AppOpenAdUnitId);
    }

    #endregion

    #region Init Firebase

    private void InitFbase()
    {
        Firebase.FirebaseApp.CheckAndFixDependenciesAsync()
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsCanceled)
                {
                    Debug.LogError("Firebase initialization was canceled.");
                    return;
                }

                if (task.IsFaulted)
                {
                    Debug.LogException(task.Exception);
                    return;
                }

                Firebase.DependencyStatus status = task.Result;

                if (status == Firebase.DependencyStatus.Available)
                {
                    Firebase.FirebaseApp app = Firebase.FirebaseApp.DefaultInstance;

                    FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                    InitRemoteConfig();
                    Debug.Log("Firebase initialized successfully.");
                }
                else
                {
                    Debug.LogError($"Firebase dependencies are not available: {status}");
                }
            });
    }

    private void InitRemoteConfig()
    {
        FirebaseRemoteConfig.DefaultInstance
            .FetchAndActivateAsync()
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    Debug.LogError("Remote Config failed.");
                    return;
                }
                timeShowAds = GetTimeShowAds();

                Debug.Log("Remote Config loaded.");
            });
    }

    private int GetTimeShowAds()
    {
        int value = (int)FirebaseRemoteConfig.DefaultInstance.GetValue("Time_Show_Ads").LongValue;
        if (value == 0)
        {
            value = 45;
        }
        return value;
    }

    #endregion

    #region MrecBanner
    [Header("Mrec - MAX")]
    public string mrecAdUnitId = "«Android-ad-unit-ID»"; // Retrieve the ID from your account
    private int countLoadMrecAd = 0;

    public void InitializeMRecAds()
    {
        // MRECs are sized to 300x250 on phones and tablets
        LoadMRecAds();
        HideMRecAds();
        MaxSdkCallbacks.MRec.OnAdLoadedEvent += OnMRecAdLoadedEvent;
        MaxSdkCallbacks.MRec.OnAdLoadFailedEvent += OnMRecAdLoadFailedEvent;
        MaxSdkCallbacks.MRec.OnAdClickedEvent += OnMRecAdClickedEvent;
        MaxSdkCallbacks.MRec.OnAdRevenuePaidEvent += OnRevenueMAXPaidEvent;
        MaxSdkCallbacks.MRec.OnAdExpandedEvent += OnMRecAdExpandedEvent;
        MaxSdkCallbacks.MRec.OnAdCollapsedEvent += OnMRecAdCollapsedEvent;
        //Debug.LogError("Create MREC ADS");
    }

    public void OnMRecAdLoadedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
    }

    public void OnMRecAdLoadFailedEvent(string adUnitId, MaxSdkBase.ErrorInfo error)
    {
        countLoadMrecAd++;
        if (countLoadMrecAd < 4)
        {
            LoadMRecAds();
        }
    }

    public void OnMRecAdClickedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
    }


    public void OnMRecAdExpandedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
    }

    public void OnMRecAdCollapsedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
    }

    public void LoadMRecAds()
    {
        var density = MaxSdkUtils.GetScreenDensity();
        var safeAreaWidth = Screen.width / density;
        var safeAreaHeight = Screen.height / density;
        var mrecWidth = 300;
        var mrecHeight = 250;
        var upwardOffset = 35;
        var xPosition = (safeAreaWidth - mrecWidth) / 2 - 10;
        var yPosition = (safeAreaHeight - mrecHeight) / 2 - upwardOffset;
        MaxSdk.CreateMRec(mrecAdUnitId, xPosition, yPosition);
    }

    public void ChangeMRrecPosition()
    {
        var density = MaxSdkUtils.GetScreenDensity();
        var safeAreaWidth = Screen.width / density;
        var safeAreaHeight = Screen.height / density;
        var mrecWidth = 300;
        var mrecHeight = 250;
        var leftMargin = 40;
        var bottomMargin = 20;
        var xPosition = leftMargin;
        var yPosition = (safeAreaHeight - mrecHeight) / 2 - bottomMargin; // Căn giữa theo chiều dọc
        MaxSdk.UpdateMRecPosition(mrecAdUnitId, xPosition, yPosition);
    }

    public void ShowMRecAds()
    {
        if (isMarketing) return;

        MaxSdk.ShowMRec(mrecAdUnitId);
        //Debug.LogError("SHOW MREC ADS");
    }

    public void HideMRecAds()
    {
        MaxSdk.HideMRec(mrecAdUnitId);
    }

    public void DestroyMRecAds()
    {
        MaxSdk.DestroyMRec(mrecAdUnitId);
    }

    #endregion

    #region CMP Admob

    void StarCMP_Admob() // Chay CMP khi bat dau game
    {
        Debug.LogError("CMP: START :isCMPConsent: " + isCMPConsent());
        InitLoadAds();
        if (isCMPConsent())
        {
            MaxSdk.SetHasUserConsent(true);
        }
        else
        {
            ResetCMP_Admob();
        }
    }

    public void ResetCMP_Admob() // Show CMP 
    {
        ConsentInformation.Reset();
        ConsentRequestParameters request = new ConsentRequestParameters
        {
            TagForUnderAgeOfConsent = false,
        };
        ConsentInformation.Update(request, OnConsentInfoUpdated);
    }

    private void OnConsentInfoUpdated(FormError consentError)
    {
        if (consentError != null)
        {
            // Handle the error.
            MaxSdk.SetHasUserConsent(true);
            LoadAds();
            Debug.LogError(consentError);
            return;
        }

        Time.timeScale = 0;
        // If the error is null, the consent information state was updated.
        // You are now ready to check if a form is available.
        ConsentForm.LoadAndShowConsentFormIfRequired((FormError formError) =>
        {
            if (formError != null)
            {
                Time.timeScale = 1;
                // Consent gathering failed.
                MaxSdk.SetHasUserConsent(true);
                LoadAds();
                Debug.LogError(consentError);
                return;
            }

            // Consent has been gathered.
            if (ConsentInformation.CanRequestAds()) // Ham nay chi dam bao la da hoan thanh dc CMP
            {
                Debug.LogError("CMP: START 03 : " + isCMPConsent());
                if (isCMPConsent())
                {
                    MaxSdk.SetHasUserConsent(true);
                }
                else
                {
                    MaxSdk.SetHasUserConsent(false);
                }
            }
            else
            {
                MaxSdk.SetHasUserConsent(false);
            }

            Time.timeScale = 1;
            LoadAds();
        });
    }

    private bool isCMPConsent()
    {
        var CMPString = "";
        switch (Application.platform)
        {
            case RuntimePlatform.Android:
                CMPString = GT.Utils.PlayerPrefsNative.GetString("IABTCF_AddtlConsent", "");
                break;
            case RuntimePlatform.IPhonePlayer:
                CMPString = PlayerPrefs.GetString("IABTCF_AddtlConsent", "");
                break;
            default:
                return true;
        }

        Debug.LogError("CMPString: " + CMPString);
        return CMPString.Contains("2878") || CMPString.Length >= 4;
    }

    #endregion
    #region Banner Admob

    [Header("Banner - Admob")]
    public string _bannerAdUnitId = "ca-app-pub-3940256099942544/9257395921";
    BannerView bannerViewAdmob;
    public void CreateBannerView()
    {
        Debug.Log("Creating banner view");

        // If we already have a banner, destroy the old one.
        if (bannerViewAdmob != null)
        {
            Debug.Log("Destroy banner view");
            DestroyBannerView();
        }
        int deviceWidth = MobileAds.Utils.GetDeviceSafeWidth();
        AdSize adaptiveSize = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(deviceWidth);

        bannerViewAdmob = new BannerView(_bannerAdUnitId, adaptiveSize, AdPosition.Bottom);
        ListenToAdEvents();
    }
    public void LoadBannerAd()
    {
        if (bannerViewAdmob == null)
        {
            CreateBannerView();
        }
        // create our request used to load the ad.
        var adRequest = new AdRequest();

        // send the request to load the ad.
        Debug.Log("Loading banner ad.");
        bannerViewAdmob.LoadAd(adRequest);
    }
    public void ShowBannerAd()
    {
        if (isMarketing) return;
        if (!admobReady) return;
        if (bannerViewAdmob != null)
        {
            HideBannerMax();
            bannerViewAdmob.Show();
            currentBanner = BannerState.Admob;
            Debug.Log("SHOW ADMOB");
        }
    }
    public void HideBannerAd()
    {
        if (bannerViewAdmob == null) return;
        bannerViewAdmob.Hide();
        if (currentBanner == BannerState.Admob)
            currentBanner = BannerState.None;

    }
    /// <summary>
    /// listen to events the banner view may raise.
    /// </summary>
    private int countLoadBannerAds = 0;
    private void ListenToAdEvents()
    {
        // Raised when an ad is loaded into the banner view.
        bannerViewAdmob.OnBannerAdLoaded += () =>
        {
            countLoadBannerAds = 0;
            admobReady = true;

            // Nếu đang hiện MAX thì chuyển sang AdMob
            if (currentBanner != BannerState.Admob && SceneManager.GetActiveScene().name != LoadingSceneName)
            {
                ShowBannerAd();
            }
            Debug.Log("Banner view loaded an ad with response : "
                + bannerViewAdmob.GetResponseInfo());
            Debug.LogFormat("Ad Height: {0}, width: {1}",
                    bannerViewAdmob.GetHeightInPixels(),
                    bannerViewAdmob.GetWidthInPixels());
        };
        // Raised when an ad fails to load into the banner view.
        bannerViewAdmob.OnBannerAdLoadFailed += (LoadAdError error) =>
        {
            admobReady = false;

            countLoadBannerAds++;

            CancelInvoke(nameof(LoadBannerAd));

            double retry = Math.Pow(2, Math.Min(6, countLoadBannerAds));

            Invoke(nameof(LoadBannerAd), (float)retry);

            // Chỉ hiện MAX nếu hiện tại chưa có banner
            if (currentBanner == BannerState.None && SceneManager.GetActiveScene().name != LoadingSceneName)
            {
                ShowBannerMax();
            }
        };
        // Raised when the ad is estimated to have earned money.
        bannerViewAdmob.OnAdPaid += (AdValue adValue) =>
        {
            SendRevenueAdmob(adValue);
        };
        // Raised when an impression is recorded for an ad.
        bannerViewAdmob.OnAdImpressionRecorded += () =>
        {
            Debug.Log("Banner view recorded an impression.");
        };
        // Raised when a click is recorded for an ad.
        bannerViewAdmob.OnAdClicked += () =>
        {
            Debug.Log("Banner view was clicked.");
        };
        // Raised when an ad opened full screen content.
        bannerViewAdmob.OnAdFullScreenContentOpened += () =>
        {
            Debug.Log("Banner view full screen content opened.");
        };
        // Raised when the ad closed full screen content.
        bannerViewAdmob.OnAdFullScreenContentClosed += () =>
        {
            Debug.Log("Banner view full screen content closed.");
        };
    }
    public void DestroyBannerView()
    {
        if (bannerViewAdmob != null)
        {
            Debug.Log("Destroying banner view.");
            bannerViewAdmob.Destroy();
            bannerViewAdmob = null;
        }
    }
    #endregion
    #region InterstitialAd Admob
    [Header("Interstitial - Admob")]
    public string _adUnitIdInterstitialAd = "ca-app-pub-3940256099942544/1033173712";

    private InterstitialAd _interstitialAd;

    // Retry
    private int _interstitialLoadRetryCount = 0;
    private const int MaxRetryExponent = 6;

    // Prevent duplicate load request
    private bool _isLoadingInterstitial = false;

    public void LoadInterstitialAdAmob()
    {
        if (_isLoadingInterstitial)
        {
            Debug.Log("[AdMob] Interstitial is already loading.");
            return;
        }
        if (_interstitialAd != null && _interstitialAd.CanShowAd())
        {
            Debug.Log("[AdMob] Interstitial is already ready.");
            return;
        }
        if (_interstitialAd != null)
        {
            DestroyInterstitialAd();
        }
        _isLoadingInterstitial = true;

        Debug.Log("[AdMob] Loading Interstitial...");

        AdRequest adRequest = new AdRequest();

        InterstitialAd.Load(_adUnitIdInterstitialAd, adRequest, OnInterstitialAdLoaded);
    }

    private void OnInterstitialAdLoaded(InterstitialAd ad, LoadAdError error)
    {
        _isLoadingInterstitial = false;
        if (error != null)
        {
            Debug.LogError("[AdMob] Interstitial failed to load: " + error
            );
            RetryLoadInterstitial();
            return;
        }
        if (ad == null)
        {
            Debug.LogError("[AdMob] Interstitial load returned null ad.");
            RetryLoadInterstitial();
            return;
        }
        _interstitialAd = ad;
        _interstitialLoadRetryCount = 0;
        Debug.Log("[AdMob] Interstitial loaded successfully.");
        Debug.Log("[AdMob] Response Info: " + ad.GetResponseInfo());
        RegisterInterstitialAdEvents(ad);
    }


    private void RetryLoadInterstitial()
    {
        _interstitialLoadRetryCount++;
        double retryDelay = Math.Pow(2, Math.Min(MaxRetryExponent, _interstitialLoadRetryCount));
        CancelInvoke(nameof(LoadInterstitialAdAmob));
        Debug.Log($"[AdMob] Retry Interstitial " + $"#{_interstitialLoadRetryCount} " + $"in {retryDelay} seconds.");
        Invoke(nameof(LoadInterstitialAdAmob), (float)retryDelay);
    }
    private void RegisterInterstitialAdEvents(InterstitialAd ad)
    {
        if (ad == null)
        {
            Debug.LogWarning("[AdMob] Cannot register events. Ad is null.");
            return;
        }

        // Revenue
        ad.OnAdPaid += OnInterstitialAdPaid;

        // Impression
        ad.OnAdImpressionRecorded +=
            OnInterstitialAdImpressionRecorded;

        // Click
        ad.OnAdClicked +=
            OnInterstitialAdClicked;

        // Fullscreen opened
        ad.OnAdFullScreenContentOpened +=
            OnInterstitialAdFullScreenContentOpened;

        // Fullscreen closed
        ad.OnAdFullScreenContentClosed +=
            OnInterstitialAdFullScreenContentClosed;

        // Fullscreen failed
        ad.OnAdFullScreenContentFailed +=
            OnInterstitialAdFullScreenContentFailed;

        Debug.Log(
            "[AdMob] Interstitial events registered."
        );
    }

    private void OnInterstitialAdPaid(AdValue adValue)
    {
        if (adValue == null)
            return;

        SendRevenueAdmob(adValue);
        Debug.Log($"[AdMob] Interstitial paid: " + $"{adValue.Value} {adValue.CurrencyCode}");
    }
    private void OnInterstitialAdImpressionRecorded()
    {
        Debug.Log("[AdMob] Interstitial impression recorded.");
    }
    private void OnInterstitialAdClicked()
    {
        Debug.Log("[AdMob] Interstitial clicked.");
    }
    private void OnInterstitialAdFullScreenContentOpened()
    {
        Debug.Log("[AdMob] Interstitial fullscreen opened.");
    }
    private void OnInterstitialAdFullScreenContentClosed()
    {
        Debug.Log("[AdMob] Interstitial fullscreen closed.");
        // Current ad has been consumed.
        DestroyInterstitialAd();
        // Load next ad.
        LoadInterstitialAdAmob();
        ShowBanner();
    }
    private void OnInterstitialAdFullScreenContentFailed(AdError error)
    {
        Debug.LogError("[AdMob] Interstitial failed to open fullscreen: " + error);
        DestroyInterstitialAd();
        // Load another ad.
        LoadInterstitialAdAmob();
        ShowBanner();
    }

    public void ShowInterstitialAdmob()
    {
        if (_interstitialAd != null && _interstitialAd.CanShowAd())
        {
            Debug.Log("[AdMob] Showing Interstitial.");
            _interstitialAd.Show();
            isAdsShowing = true;
            HideBanner();
            FirebaseAnalytics.LogEvent("SHOW_INTER");
        }
        else
        {
            Debug.LogWarning("[AdMob] Interstitial is not ready.");
            LoadInterstitialAdAmob();
        }
    }

    public void DestroyInterstitialAd()
    {
        if (_interstitialAd == null)
            return;
        Debug.Log("[AdMob] Destroying Interstitial.");
        _interstitialAd.Destroy();
        _interstitialAd = null;
    }

    public bool IsInterstitialAdmobReady()
    {
        return _interstitialAd != null && _interstitialAd.CanShowAd();
    }

    public void LogInterstitialResponseInfo()
    {
        if (_interstitialAd == null)
        {
            Debug.Log("[AdMob] Interstitial is null.");
            return;
        }
        ResponseInfo responseInfo = _interstitialAd.GetResponseInfo();
        Debug.Log("[AdMob] Interstitial ResponseInfo: " + responseInfo);
    }
    #endregion
}

