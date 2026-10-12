using AppsFlyerSDK;
using Firebase.Analytics;
using Firebase.Extensions;

using Firebase.RemoteConfig;

//using Gadsme;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class ManagerAds : MonoBehaviour
{
    public static ManagerAds ins;

    //ID Banner
    [Header("Banner Options - Max")] public string bannerAdUnitId = "YOUR_ANDROID_BANNER_AD_UNIT_ID";
    public Color colorBanner = new Color(255, 255, 255);

    //ID Interstitial
    [Header("Interstitial Options - Max")] public string interstitialAdUnitId = "YOUR_ANDROID_INTERSTITIAL_AD_UNIT_ID";

    //ID Rewarded
    [Header("RewardedAds Options - Max")] public string rewardedAdsAdUnitId = "YOUR_ANDROID_REWARDEDADS_AD_UNIT_ID";

    [Header("Other")] private bool receivedRewardComplete = false;
    private UnityAction OnInterstitialClosed;
    private UnityAction<bool> OnCompleteRewardMethod;
    private string _rewardedPlaceId = ""; // [TapJoyEvent]
    private int _rewardedShowId; // [AdsSegment] guards the closed-without-reward completion
    private bool _rewardedFinished = true; // [AdsSegment]

    // [AdsSegment] Replaced by AdsSegmentConfig (ads_start_delay_sec / ads_interstitial_interval_sec)
    //public int firstOpenTime = 90;
    //public int timeShowAds = 30;
    public bool isMarketing;
    private int isFirstOpen = 0;
    private const string LoadingSceneName = "Loading";

    [Header("Native Banner")]
    [SerializeField]private NativeBannerObject nativeBanner;
    [SerializeField] private string nativeBannerAdUnitId;
    [SerializeField] private int _refreshInterval = 30;
    [Header("Native Inter")]
    [SerializeField] private NativeInterstitialObject nativeInter;
    [SerializeField] private string nativeInterAdUnitId;
    [Header("Native App Open")]
    [SerializeField] private NativeAppOpenObject nativeAppOpen;
    [SerializeField] private string nativeAppOpenAdUnitId;

    // [EndCard] ===== Native EndCard (chỉ user TapJoy) — logic ở Ads/AdsEndCardFlow.cs =====
    // Mỗi endcard là 1 NativeInterstitialObject trên GameObject RIÊNG (bridge gửi callback theo tên GameObject → tên không được trùng).
    [Header("Native EndCard Inter (TapJoy) - show ngay sau khi đóng Inter Max / Native")]
    [SerializeField] private NativeInterstitialObject nativeEndCardInter; // [EndCard]
    [SerializeField] private string nativeEndCardInterAdUnitId; // [EndCard]
    [Header("Native EndCard Reward (TapJoy) - show ngay sau khi đóng Reward Max")]
    [SerializeField] private NativeInterstitialObject nativeEndCardReward; // [EndCard]
    [SerializeField] private string nativeEndCardRewardAdUnitId; // [EndCard]
    [Header("EndCard Black Screen - che game giữa quảng cáo chính và EndCard (để TẮT sẵn, nằm dưới ManagerAds)")]
    [SerializeField] private GameObject endCardBlackScreen; // [EndCard]
    private AdsEndCardFlow _endCardFlow; // [EndCard]

    private bool _adsInitialized;
    private bool _appStateSubscribed;
    private bool _maxEventsInitialized;
    private bool _firebaseInitStarted;
    private const string NativeConfigKey = "rocket_native_config";

    [ShowInInspector]
    public float InterRewardedCooldownBonus { get; private set; }

    [ShowInInspector]
    public bool InterSkipAfterRewardedAtEndGame { get; private set; }

    private bool IsRemoveAds => DataManager.Instance?.IsAdsRemoved == true;
    private bool _isBannerMaxReady;

    private void Awake()
    {
        if (ins != null && ins != this)
        {
            Destroy(gameObject);
            return;
        }

        ins = this;
        DontDestroyOnLoad(gameObject);
        AdsSegmentService.ConfigChanged += OnAdsSegmentConfigChanged; // [AdsSegment]
        InitAds();
    }

    private void Start()
    {
        isFirstOpen = PlayerPrefs.GetInt("isFirstOpen", 0);
        InitFbase();
        StarCMP_Admob();
    }

    private void InitAds()
    {
        MobileAds.SetiOSAppPauseOnBackground(true);
        MobileAds.RaiseAdEventsOnUnityMainThread = true;
    }

    public void InitLoadAds()
    {
        if (_adsInitialized)
            return;

        _adsInitialized = true;

        MobileAds.Initialize(initStatus =>
        {
            if (!_appStateSubscribed)
            {
                AppStateEventNotifier.AppStateChanged += OnAppStateChanged;
                _appStateSubscribed = true;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
try
{
    using var cls =
        new AndroidJavaClass(
            "com.hc.fullscreennative.NativeAdManager"
        );
 
    Debug.Log(
        "[NativeTest] NativeAdManager CLASS FOUND"
    );
}
catch (Exception e)
{
    Debug.LogError(
        "[NativeTest] NativeAdManager CLASS NOT FOUND\n" +
        e
    );
}
#endif

            InitializeNativeBanner();
            InitializeNativeInter();
            InitializeNativeEndCard(); // [EndCard]
            InitializeNativeAppOpen();
            ApplyNativeRemoteConfigFromCache();
        });

        Debug.Log("[ManagerAds] Initializing MAX");
        InitializeMAX();
    }

    //
    void InitializeMAX()
    {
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
        _isBannerMaxReady = true;
    }

    private void OnBannerAdLoadFailedEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo)
    {
        _isBannerMaxReady = false;
    }

    private void OnBannerAdClickedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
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

        Invoke(nameof(LoadInterstitialMax), (float)retryDelay);
    }

    private void OnInterstitialDisplayedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
    }

    private void OnInterstitialAdFailedToDisplayEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo,
        MaxSdkBase.AdInfo adInfo)
    {
        // Interstitial ad failed to display. AppLovin recommends that you load the next ad.
        _endCardFlow?.Cancel(); // [EndCard] inter lỗi → tắt màn đen, không có endcard
        isAdsShowing = false;
        LoadInterstitialMax();
        ShowBanner();
    }

    private void OnInterstitialClickedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
    }

    private void OnInterstitialHiddenEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        // Interstitial ad is hidden. Pre-load the next ad.
        // [EndCard] TapJoy: show Native EndCard Inter ngay. Đang show → giữ isAdsShowing = true (chặn AOA) và chưa ShowBanner;
        // AdsEndCardFlow gọi onFinished (isAdsShowing = false + ShowBanner) khi endcard đóng / lỗi / timeout.
        bool endCardShowing = _endCardFlow != null && _endCardFlow.TryShowAfterMainAd(AdsEndCardType.Inter); // [EndCard]
        isAdsShowing = endCardShowing; // [EndCard] was: isAdsShowing = false;
        LoadInterstitialMax();
        CompleteInterstitial();
        if (!endCardShowing) ShowBanner(); // [EndCard] was: ShowBanner();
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

        Invoke(nameof(LoadRewardedAd), (float)retryDelay);
    }

    private void OnRewardedAdDisplayedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
    }

    private void OnRewardedAdFailedToDisplayEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo,
        MaxSdkBase.AdInfo adInfo)
    {
        // Edit
        _endCardFlow?.Cancel(); // [EndCard] reward lỗi → tắt màn đen, không có endcard
        receivedRewardComplete = false;
        CompleteRewardedVideo(false);
        isAdsShowing = false;
        ShowBanner();

        // Rewarded ad failed to display. AppLovin recommends that you load the next ad.
        LoadRewardedAd();
    }

    private void OnRewardedAdClickedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
    }

    private void OnRewardedAdHiddenEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        // Rewarded ad is hidden. Pre-load the next ad
        // [EndCard] TapJoy: show Native EndCard Reward ngay (kể cả đóng sớm không nhận thưởng). Đang show → giữ isAdsShowing = true
        // và chưa ShowBanner; AdsEndCardFlow onFinished làm khi endcard đóng. Callback thưởng không đổi (vẫn chạy lúc nhận thưởng).
        bool endCardShowing = _endCardFlow != null && _endCardFlow.TryShowAfterMainAd(AdsEndCardType.Reward); // [EndCard]
        isAdsShowing = endCardShowing; // [EndCard] was: isAdsShowing = false;
        if (!endCardShowing) ShowBanner(); // [EndCard] was: ShowBanner();
        LoadRewardedAd();

        if (!receivedRewardComplete && !_rewardedFinished) // [AdsSegment] closed early: still finish the flow
            StartCoroutine(CompleteRewardedIfNoReward(_rewardedShowId));
    }

    private void OnRewardedAdReceivedRewardEvent(string adUnitId, MaxSdk.Reward reward, MaxSdkBase.AdInfo adInfo)
    {
        // The rewarded ad displayed and the user should receive the reward.
        if (_rewardedFinished) // [AdsSegment] reward after the closed-early timeout already reported failure
        {
            Debug.LogWarning("[AdsSegment] Rewarded reward arrived after completion, ignored");
            return;
        }

        receivedRewardComplete = true;
        GameManager.Instance?.LogRewardedAdCompleteForLevel(_rewardedPlaceId); // [TapJoyEvent]
        CompleteRewardedVideo(true);
    }
    private void InitEvents()
    {
        if (_maxEventsInitialized)
            return;

        _maxEventsInitialized = true;

        MaxSdkCallbacks.Rewarded.OnAdLoadedEvent += OnRewardedAdLoadedEvent;
        MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent += OnRewardedAdLoadFailedEvent;
        MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent += OnRewardedAdDisplayedEvent;
        MaxSdkCallbacks.Rewarded.OnAdClickedEvent += OnRewardedAdClickedEvent;
        MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent += OnRevenueMAXPaidEvent;
        MaxSdkCallbacks.Rewarded.OnAdHiddenEvent += OnRewardedAdHiddenEvent;
        MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent += OnRewardedAdFailedToDisplayEvent;
        MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent += OnRewardedAdReceivedRewardEvent;

        MaxSdkCallbacks.Interstitial.OnAdLoadedEvent += OnInterstitialLoadedEvent;
        MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent += OnInterstitialLoadFailedEvent;
        MaxSdkCallbacks.Interstitial.OnAdDisplayedEvent += OnInterstitialDisplayedEvent;
        MaxSdkCallbacks.Interstitial.OnAdClickedEvent += OnInterstitialClickedEvent;
        MaxSdkCallbacks.Interstitial.OnAdHiddenEvent += OnInterstitialHiddenEvent;
        MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent += OnInterstitialAdFailedToDisplayEvent;
        MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent += OnRevenueMAXPaidEvent;

        var adViewConfiguration = new MaxSdk.AdViewConfiguration(MaxSdk.AdViewPosition.BottomCenter);
        MaxSdk.CreateBanner(bannerAdUnitId, adViewConfiguration);
        MaxSdk.SetBannerExtraParameter(bannerAdUnitId, "adaptive_banner", "true");
        MaxSdk.SetBannerBackgroundColor(bannerAdUnitId, colorBanner);

        MaxSdkCallbacks.Banner.OnAdLoadedEvent += OnBannerAdLoadedEvent;
        MaxSdkCallbacks.Banner.OnAdLoadFailedEvent += OnBannerAdLoadFailedEvent;
        MaxSdkCallbacks.Banner.OnAdClickedEvent += OnBannerAdClickedEvent;
        MaxSdkCallbacks.Banner.OnAdRevenuePaidEvent += OnRevenueMAXPaidEvent;
        MaxSdkCallbacks.Banner.OnAdExpandedEvent += OnBannerAdExpandedEvent;
        MaxSdkCallbacks.Banner.OnAdCollapsedEvent += OnBannerAdCollapsedEvent;

        MaxSdkCallbacks.AppOpen.OnAdHiddenEvent += OnAppOpenDismissedEvent;
        MaxSdkCallbacks.AppOpen.OnAdDisplayFailedEvent += OnAppOpenDisplayFailedEvent;
        MaxSdkCallbacks.AppOpen.OnAdRevenuePaidEvent += OnRevenueMAXPaidEvent;

        LoadRewardedAd();
        LoadInterstitialMax();
        LoadBannerMax();
        HideBannerMax();
        MaxSdk.LoadAppOpenAd(AppOpenAdUnitId);
    }

    public void LoadBannerMax()
    {
        MaxSdk.LoadBanner(bannerAdUnitId);
    }

    public void ShowBannerMax()
    {
        if (isMarketing)
            return;

        HideBannerNative();
        MaxSdk.ShowBanner(bannerAdUnitId);
    }

    public void HideBannerMax()
    {
        MaxSdk.HideBanner(bannerAdUnitId);
    }

    private void InitializeNativeBanner()
    {
        if (nativeBanner == null)
        {
            Debug.LogWarning("[ManagerAds] NativeBannerObject is not assigned.");
            return;
        }

        nativeBanner.Init(nativeBannerAdUnitId, _refreshInterval);
    }

    public bool NativeBannerReady()
    {
        return nativeBanner != null && nativeBanner.IsAdLoaded && !nativeBanner.IsShowingAd;
    }

    public bool ShowBannerNative()
    {
        if (isMarketing|| !NativeBannerReady())
            return false;

        HideBannerMax();
        return nativeBanner.ShowAd();
    }

    public void HideBannerNative()
    {
        nativeBanner?.CloseAd();
    }

    public void ShowBanner()
    {
        if (IsRemoveAds) return;
        if (isMarketing)
            return;
        if (!AdsSegmentService.CanShowBanner) return; // [AdsSegment]

        //Native Banner disabled - only use MAX
        //if (nativeBanner != null && nativeBanner.IsShowingAd)
        //    return;

        //if (ShowBannerNative())
        //    return;

        //ShowBannerMax();

        //Ưu tiên Max
        if (_isBannerMaxReady)
        {
            ShowBannerMax();
            return;
        }

        if (nativeBanner != null && nativeBanner.IsShowingAd)
            return;

        ShowBannerNative();
    }

    public void HideBanner()
    {
        HideBannerNative();
        HideBannerMax();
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
        if (!MaxSdk.IsInterstitialReady(interstitialAdUnitId))
        {
            LoadInterstitialMax();
            return;
        }

        isAdsShowing = true;
        HideBanner();

        _endCardFlow?.Arm(AdsEndCardType.Inter, IsRemoveAds); // [EndCard] TapJoy + endcard đã load → bật màn đen trước khi show
        MaxSdk.ShowInterstitial(interstitialAdUnitId, placement);
        FirebaseAnalytics.LogEvent("SHOW_INTER_MAX");
    }

    private void CompleteInterstitial()
    {
        var callback = OnInterstitialClosed;
        OnInterstitialClosed = null;
        callback?.Invoke();
    }

    public void ShowInterside(string placement)
    {
        if (IsRemoveAds) return;
        if (isMarketing )
            return;
        if (!AdsSegmentService.CanShowInter) return; // [AdsSegment]

        // 1. Native Interstitial disabled - only use MAX
        //if (NativeInterReady() && ShowNativeInterstitial(placement))
        //    return;

        //nativeInter?.LoadAd();

        //if (CanShowInterstitialMax())
        //{
        //    ShowInterstitialMax(placement);
        //    FirebaseAnalytics.LogEvent("SHOW_INTER");
        //    return;
        //}
        //LoadInterstitialMax();

        // 2. Ưu tiên MAX
        if (CanShowInterstitialMax())
        {
            ShowInterstitialMax(placement);
            FirebaseAnalytics.LogEvent("SHOW_INTER");
            return;
        }
        LoadInterstitialMax();

        // 2. MAX không ready -> fallback Native
        if (ShowNativeInterstitial(placement))
        {
            FirebaseAnalytics.LogEvent("SHOW_INTER");
        }
    }

    public bool CanShowInter() => AdsSegmentService.CanShowInter && (NativeInterReady() || CanShowInterstitialMax()); // [AdsSegment] added CanShowInter gate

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

        if (!AdsSegmentService.CanShowRewarded) // [AdsSegment]
        {
            callback?.Invoke(false);
            return;
        }

        if (!MaxSdk.IsRewardedAdReady(rewardedAdsAdUnitId))
        {
            callback?.Invoke(false);
            LoadRewardedAd();
            return;
        }

        receivedRewardComplete = false;
        _rewardedShowId++; // [AdsSegment]
        _rewardedFinished = false; // [AdsSegment]
        OnCompleteRewardMethod = callback;
        _rewardedPlaceId = placeId; // [TapJoyEvent]
        isAdsShowing = true;
        HideBanner();
        _endCardFlow?.Arm(AdsEndCardType.Reward, IsRemoveAds); // [EndCard] TapJoy + endcard đã load → bật màn đen trước khi show
        MaxSdk.ShowRewardedAd(rewardedAdsAdUnitId, placeId);
        FirebaseAnalytics.LogEvent("SHOW_REWARDED");

        // COde new
        AdsCountDownManager.Instance?.NotifyRewardedStarted();
    }

    private void CompleteRewardedVideo(bool success)
    {
        _rewardedFinished = true; // [AdsSegment]
        var callback = OnCompleteRewardMethod;
        OnCompleteRewardMethod = null;
        callback?.Invoke(success);

        // Code them rieng
        AdsCountDownManager.Instance?.NotifyRewardedFinished(success);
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
        var logRevenue = new AFAdRevenueData(adInfo.NetworkName, MediationNetwork.ApplovinMax, "USD", adInfo.Revenue);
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
            new Firebase.Analytics.Parameter("currency", args.CurrencyCode),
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


    #region OPEN ADS NATIVE

    private void OnAppStateChanged(AppState state)
    {
        Debug.Log("App State changed to: " + state);

        if (state != AppState.Foreground || isAdsShowing || SceneManager.GetActiveScene().name == LoadingSceneName)
            return;

        CancelInvoke(nameof(TryShowAppOpenAfterForeground));
        Invoke(nameof(TryShowAppOpenAfterForeground), 0.35f);
    }

    private void TryShowAppOpenAfterForeground()
    {
        //if (!isAdsShowing && SceneManager.GetActiveScene().name != LoadingSceneName)
            ShowAppOpen();
    }

    private void InitializeNativeAppOpen()
    {
        if (nativeAppOpen == null)
        {
            Debug.LogWarning("[ManagerAds] NativeAppOpenObject is not assigned.");
            return;
        }

        nativeAppOpen.Init(nativeAppOpenAdUnitId);
    }

    public bool ShowNativeAppOpen(string placement)
    {
        if (nativeAppOpen == null ||!nativeAppOpen.IsAdLoaded || nativeAppOpen.IsShowingAd)
            return false;

        bool result = nativeAppOpen.ShowAd(
            placement,
            randomizeCloseButtonPosition: false,
            onAdOpened: () =>
            {
                if (SceneManager.GetActiveScene().name != LoadingSceneName)
                    HideBanner();
            },
            onAdClosed: () =>
            {

                if (SceneManager.GetActiveScene().name != LoadingSceneName)
                    ShowBanner();
                nativeAppOpen.LoadAd();
            });

        if (!result)
        {

        }    
        return result;
    }

    public void ShowAppOpen()
    {
        if (IsRemoveAds) return;
        if (isMarketing)
            return;

        // [AdsSegment] First open: always mark; Normal scenario skips it, TapJoy shows it.
        if (isFirstOpen == 0)
        {
            isFirstOpen = 1;
            PlayerPrefs.SetInt("isFirstOpen", 1);
            PlayerPrefs.Save();
            if (AdsScenario.SkipAppOpenOnFirstOpen(AdsScenario.Current))
                return;
        }

        if (!AdsSegmentService.CanShowAppOpen) return; // [AdsSegment]

        // 1. Ưu tiên Native App Open
        //if (nativeAppOpen != null)
        //{
        //    //Native App Open disabled -keep loading only
        //    if (nativeAppOpen.IsAdLoaded && ShowNativeAppOpen("OnAppStateChange"))
        //        return;

        //    nativeAppOpen.LoadAd();
        //}
        //ShowAppOpenAdMax("OnAppStateChange");

        // 2. Ưu tiên MAX
        if (IsAppOpenAdReadyMax())
        {
            ShowAppOpenAdMax("OnAppStateChange");
            return;
        }
        MaxSdk.LoadAppOpenAd(AppOpenAdUnitId);

        // MAX chưa ready -> fallback Native
        if (nativeAppOpen != null)
        {
            if (nativeAppOpen.IsAdLoaded &&
                ShowNativeAppOpen("OnAppStateChange"))
            {
                return;
            }
            nativeAppOpen.LoadAd();
        }
    }

    #endregion

    #region Native Inter

    private void InitializeNativeInter()
    {
        if (nativeInter == null)
        {
            Debug.LogWarning("[ManagerAds] NativeInterstitialObject is not assigned.");
            return;
        }

        nativeInter.Init(nativeInterAdUnitId);
    }

    // [EndCard] Tạo flow + init 2 Native EndCard. Chuỗi endcard kết thúc → trả trạng thái như lúc quảng cáo chính vừa đóng ở luồng cũ.
    private void InitializeNativeEndCard()
    {
        _endCardFlow = new AdsEndCardFlow(this, nativeEndCardInter, nativeEndCardReward, endCardBlackScreen, () =>
        {
            isAdsShowing = false;
            ShowBanner();
        });
        _endCardFlow.Init(nativeEndCardInterAdUnitId, nativeEndCardRewardAdUnitId);
    }

    public bool NativeInterReady()
    {
        return nativeInter != null && nativeInter.IsAdLoaded && !nativeInter.IsShowingAd;
    }

    public bool ShowNativeInterstitial(string placement)
    {
        if (!NativeInterReady())
        {
            nativeInter?.LoadAd();
            return false;
        }

        isAdsShowing = true;
        HideBanner();

        _endCardFlow?.Arm(AdsEndCardType.Inter, IsRemoveAds); // [EndCard] Native + Native: bật màn đen trước khi show
        bool result = nativeInter.ShowAd(
            placement,
            randomizeCloseButtonPosition: false,
            onAdOpened: () => FirebaseAnalytics.LogEvent("SHOW_INTER_NATIVE"),
            onAdClosed: () =>
            {
                // [EndCard] như Max Inter: endcard đang show → giữ isAdsShowing = true, chưa ShowBanner
                bool endCardShowing = _endCardFlow != null && _endCardFlow.TryShowAfterMainAd(AdsEndCardType.Inter); // [EndCard]
                isAdsShowing = endCardShowing; // [EndCard] was: isAdsShowing = false;
                if (!endCardShowing) ShowBanner(); // [EndCard] was: ShowBanner();
                nativeInter.LoadAd();
            });

        if (!result)
        {
            _endCardFlow?.Cancel(); // [EndCard] native inter show lỗi → tắt màn đen
            isAdsShowing = false;
            ShowBanner();
        }

        return result;
    }

    #endregion

    #region OPEN ADS - MAX

    [Header("App Open MAX")]
    public string AppOpenAdUnitId = "«Android-ad-unit-ID»";

    public void OnAppOpenDismissedEvent(string adUnitId, MaxSdk.AdInfo adInfo)
    {
        MaxSdk.LoadAppOpenAd(AppOpenAdUnitId);

        if (SceneManager.GetActiveScene().name != LoadingSceneName)
            ShowBanner();
    }

    private void OnAppOpenDisplayFailedEvent(string adUnitId, MaxSdk.ErrorInfo errorInfo, MaxSdk.AdInfo adInfo)
    {
        MaxSdk.LoadAppOpenAd(AppOpenAdUnitId);

        if (SceneManager.GetActiveScene().name != LoadingSceneName)
            ShowBanner();
    }

    public void ShowAppOpenAdMax(string placement)
    {
        if (isMarketing)
            return;
        if (!AdsSegmentService.CanShowAppOpen) return; // [AdsSegment]

        if (!IsAppOpenAdReadyMax())
        {
            MaxSdk.LoadAppOpenAd(AppOpenAdUnitId);
            return;
        }

        if (SceneManager.GetActiveScene().name != LoadingSceneName)
            HideBanner();

        MaxSdk.ShowAppOpenAd(AppOpenAdUnitId);
    }

    public bool IsAppOpenAdReadyMax()
    {
        return MaxSdk.IsAppOpenAdReady(AppOpenAdUnitId);
    }

    #endregion

    #region Init Firebase

    private void InitFbase()
    {
        if (_firebaseInitStarted)
            return;

        _firebaseInitStarted = true;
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
        AdsSegmentService.FetchAndActivateAsync() // [AdsSegment] was FirebaseRemoteConfig.DefaultInstance.FetchAndActivateAsync()
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    Debug.LogError("Remote Config failed.");
                    return;
                }
                //timeShowAds = GetTimeShowAds(); // [AdsSegment] read by AdsSegmentService

                InterRewardedCooldownBonus = GetInterRewardedCooldownBonus();
                InterSkipAfterRewardedAtEndGame = GetInterSkipAfterRewarded();

                ApplyNativeRemoteConfigFromCache();

                Debug.Log(
                    $"Remote Config loaded. " +
                    $"InterRewardedCooldownBonus = {InterRewardedCooldownBonus}s, " +
                    $"InterSkipAfterRewardedAtEndGame = {InterSkipAfterRewardedAtEndGame}");
            });
    }

    // [AdsSegment] Interval now read by AdsSegmentService (ads_interstitial_interval_sec)
    //private int GetTimeShowAds()
    //{
    //    int value = (int)FirebaseRemoteConfig.DefaultInstance.GetValue("Time_Show_Ads").LongValue;
    //    if (value == 0)
    //    {
    //        value = 45;
    //    }
    //    return value;
    //}

    private float GetInterRewardedCooldownBonus()
    {
        double value = FirebaseRemoteConfig.DefaultInstance
            .GetValue("Inter_Rewarded_Cooldown_Bonus")
            .DoubleValue;

        return value > 0 ? (float)value : 0f; // [AdsSegment] was 20f: RC value 0 must mean no bonus
    }

    private bool GetInterSkipAfterRewarded()
    {
        return FirebaseRemoteConfig.DefaultInstance
            .GetValue("Inter_Skip_After_Rewarded_At_EndGame")
            .BooleanValue;
    }

    private void ApplyNativeRemoteConfigFromCache()
    {
        try
        {
            string config = FirebaseRemoteConfig.DefaultInstance.GetValue(NativeConfigKey).StringValue;
            if (string.IsNullOrWhiteSpace(config))
                return;

            nativeBanner?.ApplyConfig(config);
            nativeInter?.ApplyConfig(config);
            _endCardFlow?.ApplyConfig(config); // [EndCard]
            nativeAppOpen?.ApplyConfig(config);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[ManagerAds] Native config is not available yet: {e.Message}");
        }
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
        float density = MaxSdkUtils.GetScreenDensity();
        Rect safeAreaPx = Screen.safeArea;

        const float mrecWidthDp = 300f;
        const float mrecHeightDp = 250f;
        const float bottomMarginDp = 50f;

        float leftInsetDp = safeAreaPx.x / density;
        float topInsetDp = (Screen.height - safeAreaPx.yMax) / density;
        float safeWidthDp = safeAreaPx.width / density;
        float safeHeightDp = safeAreaPx.height / density;

        float x = leftInsetDp + Mathf.Max(0f, (safeWidthDp - mrecWidthDp) * 0.5f);
        float y = topInsetDp + Mathf.Max(0f, safeHeightDp - mrecHeightDp - bottomMarginDp);

        var config = new MaxSdk.AdViewConfiguration(x, y);
        MaxSdk.CreateMRec(mrecAdUnitId, config);
    }

    public void ChangeMRrecPosition()
    {
        // MAX SDK versions that use AdViewConfiguration do not expose a reliable
        // runtime XY setter for MREC. Recreate it at the desired safe-area position.
        MaxSdk.DestroyMRec(mrecAdUnitId);
        LoadMRecAds();
    }

    public void ShowMRecAds()
    {
        if (isMarketing) return;
        if (!AdsSegmentService.CanShowBanner) return; // [AdsSegment]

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

    private void OnDestroy()
    {
        CancelInvoke();

        if (_appStateSubscribed)
        {
            AppStateEventNotifier.AppStateChanged -= OnAppStateChanged;
            _appStateSubscribed = false;
        }

        if (ins == this)
        {
            AdsSegmentService.ConfigChanged -= OnAdsSegmentConfigChanged; // [AdsSegment]
            ins = null;
        }
    }

    #region AdsSegment

    // [AdsSegment] Banner follows segment config changed mid-session (after re-fetch).
    private void OnAdsSegmentConfigChanged()
    {
        if (!AdsSegmentService.CanShowBanner)
        {
            HideBanner();
            return;
        }

        if (!isAdsShowing && SceneManager.GetActiveScene().name != LoadingSceneName)
            ShowBanner();
    }

    // [AdsSegment] MAX raises Hidden without ReceivedReward when the user closes early.
    // Wait briefly in case the reward event arrives after Hidden, then report failure
    // so the caller's callback and the inter countdown are not left hanging.
    private const float RewardedLateRewardGraceSec = 1.5f;

    private System.Collections.IEnumerator CompleteRewardedIfNoReward(int showId)
    {
        yield return new WaitForSecondsRealtime(RewardedLateRewardGraceSec);

        if (showId != _rewardedShowId || receivedRewardComplete || _rewardedFinished)
            yield break;

        Debug.Log("[AdsSegment] Rewarded closed without reward");
        CompleteRewardedVideo(false);
    }

    #endregion
}


