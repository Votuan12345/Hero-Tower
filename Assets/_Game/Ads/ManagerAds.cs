using AdjustSdk;
using Facebook.Unity;
using Firebase.Analytics;
using Firebase.Extensions;
using Firebase.RemoteConfig;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using static MaxSdkCallbacks;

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

    [Header("App Open Ads")]
    public string adAppOpenId = "ca-app-pub-3940256099942544/9257395921";
    private AppOpenAd appOpenAd;

    [Header("Admob Options")]
    public string adInterId = "ca-app-pub-3940256099942544/2247696110"; // Native Advanced unit (không phải App ID)

    [Header("Other")] private bool receivedRewardComplete = false;
    private UnityAction OnInterstitialClosed;
    private UnityAction<bool> OnCompleteRewardMethod;
    private string _rewardedPlaceId = ""; // [TapJoyEvent]
    private int _rewardedShowId; // [AdsSegment] guards the closed-without-reward completion
    private bool _rewardedFinished = true; // [AdsSegment]

    public bool isMarketing;
    private int isFirstOpen = 0;
    private const string LoadingSceneName = "Loading";

    private InterNativeAd _inter;

    [Header("EndCard Inter - Max đóng xong hiện tiếp Inter Native")]
    [SerializeField] private GameObject endCardOverlay; // [EndCard] lớp phủ đen giữa Max và Native (để TẮT sẵn, nằm dưới ManagerAds)
    private AdsEndCardFlow _endCardFlow; // [EndCard]

    [Header("EndCard Reward - Reward Max đóng xong hiện tiếp Native (ID riêng)")]
    public string adRewardEndCardId = ""; // [EndCard] Native Advanced unit riêng cho EndCard Reward; rỗng = không có EndCard Reward
    private InterNativeAd _rewardEndCard; // [EndCard]
    private AdsEndCardFlow _rewardEndCardFlow; // [EndCard] dùng chung endCardOverlay với EndCard Inter

    [ShowInInspector]
    public float InterRewardedCooldownBonus { get; private set; }

    [ShowInInspector]
    public bool InterSkipAfterRewardedAtEndGame { get; private set; }

    private bool IsRemoveAds => DataManager.Instance?.IsAdsRemoved == true;

    private void Awake()
    {
        if (ins != null && ins != this)
        {
            Destroy(gameObject);
            return;
        }

        ins = this;
        DontDestroyOnLoad(gameObject);
        _endCardFlow = new AdsEndCardFlow(endCardOverlay, CanShowInterNative, ShowInterNative, AbortInterNative,
            () => AdsSegmentService.Current.InterEndCardInterval); // [EndCard] Remote ads_inter_endcard_interval
        _rewardEndCardFlow = new AdsEndCardFlow(endCardOverlay, CanShowRewardEndCard, ShowRewardEndCard, AbortRewardEndCard,
            () => AdsSegmentService.Current.RewardEndCardInterval); // [EndCard] Remote ads_reward_endcard_interval
        InitAds();
    }

    private void Start()
    {
        isFirstOpen = PlayerPrefs.GetInt("isFirstOpen", 0);
        InitFbase();
        InitFaceBook();
        StarCMP_Admob();
    }

    private void Update()
    {
        _endCardFlow?.Tick(Time.unscaledDeltaTime); // [EndCard] timeout chờ Native mở
        _rewardEndCardFlow?.Tick(Time.unscaledDeltaTime); // [EndCard]
    }

    private void InitAds()
    {
        MobileAds.SetiOSAppPauseOnBackground(true);
        MobileAds.RaiseAdEventsOnUnityMainThread = true;
    }

    public void InitLoadAds()
    {
        MobileAds.Initialize(initStatus =>
        {
            AppStateEventNotifier.AppStateChanged += OnAppStateChanged;
            LoadAppOpenAd();
            InitBridges();
            NativeAdBridge.InitializeSdk();
            LoadInterNative();
            LoadRewardEndCard(); // [EndCard]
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
            InitializeMRecAds();
        };
        //Add Init Event
        MaxSdk.InitializeSdk();
    }

    private bool isAdsShowing = false;
    // [AdsSegment] Thời điểm AOA (Max / Native) vừa đóng; Foreground tới trong AppOpenReshowBlockSec sau đó bị bỏ qua.
    private float _appOpenClosedAt = -100f;
    private const float AppOpenReshowBlockSec = 2f;

    private void LoadAds()
    {
        LoadBannerMax();
        HideBannerMax();
        LoadInterstitialMax();
        LoadRewardedAd();
    }

    /////////////////////////Inter Native (CSCMobi)////////////////////////////
    //////////////////////////////////////////////////////////////////////////

    int retryAttemptInterNative;
    private bool _interNativeShowing;
    private bool _interNativeLoading;

    private void InitBridges()
    {
        _inter = new InterNativeAd();
        _inter.OnAdLoadedEvent += OnInterNativeLoaded;
        _inter.OnAdFailedToLoadEvent += OnInterNativeLoadFailed;
        _inter.OnAdFullScreenContentFailedEvent += OnInterNativeShowFailed;
        _inter.OnAdFullScreenContentClosedEvent += OnInterNativeClosed;
        _inter.OnCloseClickEvent += OnInterNativeClosed;
        _inter.OnAdFullScreenContentOpenedEvent += OnInterNativeOpened; // [EndCard]
        _inter.OnAdPaidEvent += OnInterNativePaid;

        // [EndCard] Native EndCard Reward: object riêng, ID riêng
        _rewardEndCard = new InterNativeAd();
        _rewardEndCard.OnAdLoadedEvent += OnRewardEndCardLoaded;
        _rewardEndCard.OnAdFailedToLoadEvent += OnRewardEndCardLoadFailed;
        _rewardEndCard.OnAdFullScreenContentFailedEvent += OnRewardEndCardShowFailed;
        _rewardEndCard.OnAdFullScreenContentClosedEvent += OnRewardEndCardClosed;
        _rewardEndCard.OnCloseClickEvent += OnRewardEndCardClosed;
        _rewardEndCard.OnAdFullScreenContentOpenedEvent += OnRewardEndCardOpened;
        _rewardEndCard.OnAdPaidEvent += OnRewardEndCardPaid;
    }

    private void LoadInterNative()
    {
        CancelInvoke(nameof(LoadInterNative));
        if (_inter == null || string.IsNullOrEmpty(adInterId)) return;
        _interNativeLoading = true;
        _inter.LoadAd(adInterId);
    }

    public bool CanShowInterNative() => AdsSegmentService.Current.InterNativeEnabled && _inter != null && _inter.IsReady(); // [AdsSegment] Remote ads_inter_native_enabled=false → chặn cả fallback lẫn EndCard

    private void ShowInterNative()
    {
        _interNativeShowing = true;
        isAdsShowing = true;
        HideBanner();
        _inter.ShowAd();
        FirebaseAnalytics.LogEvent("SHOW_INTER_NATIVE");
    }

    private void OnInterNativeLoaded(string adUnitId)
    {
        _interNativeLoading = false;
        retryAttemptInterNative = 0;
    }

    private void OnInterNativeLoadFailed(string adUnitId, string error)
    {
        Debug.LogWarning($"[ManagerAds] Inter Native load failed: {error}");
        _interNativeLoading = false;
        retryAttemptInterNative++;
        double retryDelay = Math.Pow(2, Math.Min(6, retryAttemptInterNative));

        Invoke(nameof(LoadInterNative), (float)retryDelay);
    }

    private void OnInterNativeShowFailed(string adUnitId, string error)
    {
        Debug.LogWarning($"[ManagerAds] Inter Native show failed: {error}");
        FinishInterNative();
    }

    private void OnInterNativeOpened(string adUnitId) => _endCardFlow?.NotifyNativeOpened(); // [EndCard]

    // [EndCard] Native không mở sau timeout: huỷ ad (không cho mở muộn), kết thúc như khi đóng
    private void AbortInterNative()
    {
        if (!_interNativeShowing) return;
        _inter?.Destroy();
        FinishInterNative();
    }

    // Closed và CloseClick có thể cùng bắn → chỉ xử lý lần đầu
    private void OnInterNativeClosed(string adUnitId)
    {
        if (!_interNativeShowing) return;
        FinishInterNative();
    }

    private void FinishInterNative()
    {
        _interNativeShowing = false;
        isAdsShowing = false;
        _endCardFlow?.NotifyNativeFinished(); // [EndCard] tắt lớp phủ
        AdsCountDownManager.Instance?.NotifyAdFinished(); // [AdsCountdown] ads đóng → countdown inter đếm tiếp
        LoadInterNative();
        ShowBanner();
    }

    private void OnInterNativePaid(string adUnitId, long valueMicros, string currencyCode, int precisionType)
    {
        var adValue = new AdValue
        {
            Value = valueMicros,
            CurrencyCode = currencyCode,
            Precision = (AdValue.PrecisionType)precisionType
        };
        SendRevenueAdmob(adValue, "native_inter");
    }

    /////////////////////////EndCard Reward (Native, CSCMobi)//////////////////////////// [EndCard]

    int retryAttemptRewardEndCard;
    private bool _rewardEndCardShowing;
    private bool _rewardEndCardLoading;

    private void LoadRewardEndCard()
    {
        CancelInvoke(nameof(LoadRewardEndCard));
        if (_rewardEndCard == null || string.IsNullOrEmpty(adRewardEndCardId) || _rewardEndCardLoading) return;
        _rewardEndCardLoading = true;
        _rewardEndCard.LoadAd(adRewardEndCardId);
    }

    // Remote ads_reward_endcard_enabled + không có Remove Ads + đã load
    private bool CanShowRewardEndCard() =>
        AdsSegmentService.Current.RewardEndCardEnabled && !IsRemoveAds && _rewardEndCard != null && _rewardEndCard.IsReady();

    private void ShowRewardEndCard()
    {
        _rewardEndCardShowing = true;
        isAdsShowing = true;
        HideBanner();
        _rewardEndCard.ShowAd();
    }

    private void OnRewardEndCardLoaded(string adUnitId)
    {
        _rewardEndCardLoading = false;
        retryAttemptRewardEndCard = 0;
    }

    private void OnRewardEndCardLoadFailed(string adUnitId, string error)
    {
        Debug.LogWarning($"[EndCard] Reward EndCard load failed: {error}");
        _rewardEndCardLoading = false;
        retryAttemptRewardEndCard++;
        double retryDelay = Math.Pow(2, Math.Min(6, retryAttemptRewardEndCard));

        Invoke(nameof(LoadRewardEndCard), (float)retryDelay);
    }

    private void OnRewardEndCardShowFailed(string adUnitId, string error)
    {
        Debug.LogWarning($"[EndCard] Reward EndCard show failed: {error}");
        FinishRewardEndCard();
    }

    private void OnRewardEndCardOpened(string adUnitId)
    {
        _rewardEndCardFlow?.NotifyNativeOpened();
        FirebaseAnalytics.LogEvent("SHOW_INTER"); // [EndCard] was: SHOW_ENDCARD_REWARD
        FirebaseAnalytics.LogEvent("SHOW_REWARD_NATIVE"); // [EndCard] SHOW_INTER_NATIVE gộp cả Native thường + 2 EndCard
    }

    // Native không mở sau timeout: huỷ ad (không cho mở muộn), kết thúc như khi đóng
    private void AbortRewardEndCard()
    {
        if (!_rewardEndCardShowing) return;
        _rewardEndCard?.Destroy();
        FinishRewardEndCard();
    }

    // Closed và CloseClick có thể cùng bắn → chỉ xử lý lần đầu
    private void OnRewardEndCardClosed(string adUnitId)
    {
        if (!_rewardEndCardShowing) return;
        FinishRewardEndCard();
    }

    private void FinishRewardEndCard()
    {
        _rewardEndCardShowing = false;
        isAdsShowing = false;
        _rewardEndCardFlow?.NotifyNativeFinished(); // tắt lớp phủ
        AdsCountDownManager.Instance?.NotifyAdFinished(); // [AdsCountdown]
        LoadRewardEndCard();
        ShowBanner();
    }

    private void OnRewardEndCardPaid(string adUnitId, long valueMicros, string currencyCode, int precisionType)
    {
        var adValue = new AdValue
        {
            Value = valueMicros,
            CurrencyCode = currencyCode,
            Precision = (AdValue.PrecisionType)precisionType
        };
        SendRevenueAdmob(adValue, "native_endcard_reward");
    }

    private void OnBannerAdLoadedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {

    }

    private void OnBannerAdLoadFailedEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo)
    {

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
        //// Interstitial ad failed to display. AppLovin recommends that you load the next ad.
        _endCardFlow?.Cancel(); // [EndCard] inter lỗi → tắt lớp phủ, không có endcard
        isAdsShowing = false;
        AdsCountDownManager.Instance?.NotifyAdFinished(); // [AdsCountdown]
        LoadInterstitialMax();
        ShowBanner();
    }

    private void OnInterstitialClickedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
    }

    private void OnInterstitialHiddenEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        bool endCardShowing = _endCardFlow != null && _endCardFlow.TryShowAfterMax(); // [EndCard] Native sẵn sàng → hiện tiếp
        LoadInterstitialMax();
        CompleteInterstitial();
        if (endCardShowing) return; // [EndCard] đang hiện Native: giữ isAdsShowing, banner vẫn ẩn
        isAdsShowing = false;
        AdsCountDownManager.Instance?.NotifyAdFinished(); // [AdsCountdown]
        ShowBanner();
    }

    /////////////////////////RewardedAds////////////////////////////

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
        _rewardEndCardFlow?.Cancel(); // [EndCard] reward lỗi → tắt lớp phủ, không có endcard
        receivedRewardComplete = false;
        CompleteRewardedVideo(false);
        isAdsShowing = false;
        AdsCountDownManager.Instance?.NotifyAdFinished(); // [AdsCountdown]
        ShowBanner();

        // Rewarded ad failed to display. AppLovin recommends that you load the next ad.
        LoadRewardedAd();
    }

    private void OnRewardedAdClickedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
    }

    private void OnRewardedAdHiddenEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        bool endCardShowing = _rewardEndCardFlow != null && _rewardEndCardFlow.TryShowAfterMax(); // [EndCard] Native sẵn sàng → hiện tiếp (kể cả đóng sớm)
        isAdsShowing = endCardShowing; // [EndCard] was: isAdsShowing = false; đang hiện EndCard thì giữ để chặn AOA
        LoadRewardedAd();

        if (!endCardShowing)
        {
            AdsCountDownManager.Instance?.NotifyAdFinished(); // [AdsCountdown]
            ShowBanner(); // [EndCard] was: ShowBanner(); banner hiện lại khi EndCard đóng
        }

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

        LoadRewardedAd();
        LoadInterstitialMax();
        LoadBannerMax();
        HideBannerMax();
    }

    public void LoadBannerMax()
    {
        MaxSdk.LoadBanner(bannerAdUnitId);
    }

    public void ShowBannerMax()
    {
        if (isMarketing)
            return;

        MaxSdk.ShowBanner(bannerAdUnitId);
    }

    public void HideBannerMax()
    {
        MaxSdk.HideBanner(bannerAdUnitId);
    }

    public void ShowBanner()
    {
        if (IsRemoveAds) return;
        if (isMarketing) return;
        ShowBannerMax();
    }

    public void HideBanner()
    {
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

        _endCardFlow?.Arm(); // [EndCard] Native sẵn sàng → bật lớp phủ trước khi Max đóng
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
        // [AdsSegment] bỏ gate CanShowInter (không còn ads_interstitial_enabled)

        if (CanShowInterstitialMax()) // [AdsSegment] mở lại Max: Max trước, Native fallback / EndCard
        {
            ShowInterstitialMax(placement);
            FirebaseAnalytics.LogEvent("SHOW_INTER");
            return;
        }
        LoadInterstitialMax();

        if (CanShowInterNative())
        {
            FirebaseAnalytics.LogEvent("SHOW_INTER");
            _endCardFlow?.CountAdWithoutEndCard(); // [EndCard] Native dự phòng vẫn tính 1 lần xem Inter
            ShowInterNative();
            return;
        }

        if (!_interNativeLoading && !IsInvoking(nameof(LoadInterNative)))
            LoadInterNative();
    }

    public bool CanShowInter() => CanShowInterstitialMax() || CanShowInterNative(); // [AdsSegment] bỏ gate CanShowInter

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

        // [AdsSegment] bỏ gate CanShowRewarded (không còn ads_rewarded_enabled)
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
        _rewardEndCardFlow?.Arm(); // [EndCard] Native EndCard sẵn sàng → bật lớp phủ trước khi Reward đóng
        AdsCountDownManager.Instance?.NotifyRewardedStarted(); // [AdsCountdown] dừng countdown khi mở Reward (was: gọi sau ShowRewardedAd)
        MaxSdk.ShowRewardedAd(rewardedAdsAdUnitId, placeId);
        FirebaseAnalytics.LogEvent("SHOW_REWARDED");
    }

    private void CompleteRewardedVideo(bool success)
    {
        _rewardedFinished = true; // [AdsSegment]
        var callback = OnCompleteRewardMethod;
        OnCompleteRewardMethod = null;
        callback?.Invoke(success);

        // Ghi nhận reward/bonus; countdown chỉ chạy lại khi MAX và endCard đều kết thúc.
        AdsCountDownManager.Instance?.NotifyRewardedResult(success); // [AdsCountdown] was: NotifyRewardedFinished(success)
    }

    #region OPEN ADS
    //-------------------------------OPEN ADS----------------------------------------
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
    private bool _appOpenLoading;

    public void LoadAppOpenAd()
    {
        CancelInvoke(nameof(ReLoadOpenAds));
        if (_appOpenLoading) return; // đang có request, tránh 2 ad cùng về (ad cũ bị bỏ, không Destroy)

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
        _appOpenLoading = true;
        AppOpenAd.Load(adAppOpenId, adRequest,
            (AppOpenAd ad, LoadAdError error) =>
            {
                _appOpenLoading = false;
                // if error is not null, the load request failed.
                if (error != null || ad == null)
                {
                    Debug.LogError("app open ad failed to load an ad " +
                                   "with error : " + error);
                    Invoke(nameof(ReLoadOpenAds), (float)Math.Pow(2, Math.Min(6, countLoadOpenAds + 1)));
                    return;
                }

                Debug.Log("App open ad loaded with response : "
                          + ad.GetResponseInfo());

                countLoadOpenAds = 0;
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
            //Debug.Log(String.Format("App open ad paid {0} {1}.",
            //    adValue.Value,
            //    adValue.CurrencyCode));
            SendRevenueAdmob(adValue, "app_open");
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
            isAdsShowing = false;
            _appOpenClosedAt = Time.realtimeSinceStartup; // [AdsSegment] chặn Foreground bắn thêm sau khi đóng
            LoadAppOpenAd();
            ShowBanner();
        };
        // Raised when the ad failed to open full screen content.
        ad.OnAdFullScreenContentFailed += (AdError error) =>
        {
            Debug.LogError("App open ad failed to open full screen content " +
                           "with error : " + error);
            isAdsShowing = false;
            _appOpenClosedAt = Time.realtimeSinceStartup;
            ReLoadOpenAds();
            ShowBanner();
        };
    }

    private void OnAppStateChanged(AppState state)
    {
        if (state != AppState.Foreground || isAdsShowing || SceneManager.GetActiveScene().name == LoadingSceneName)
            return;
        // [AdsSegment] Đóng AOA có thể bắn thêm Foreground (sau khi isAdsShowing đã về false) => bỏ qua để không show AOA lần 2.
        if (Time.realtimeSinceStartup - _appOpenClosedAt < AppOpenReshowBlockSec)
            return;

        ShowAppOpen();
    }

    public void ShowAppOpen()
    {
        if (IsRemoveAds) return;
        if (isMarketing)
            return;

        if (isFirstOpen == 0)
        {
            isFirstOpen = 1;
            PlayerPrefs.SetInt("isFirstOpen", 1);
            PlayerPrefs.Save();
            return;
        }
        if (IsAdAvailable())
        {
            isAdsShowing = true;
            HideBanner();
            Debug.LogError("Show AppOpen");
            appOpenAd.Show();
        }
        else
        {
            LoadAppOpenAd();
        }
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
        AdsSegmentService.FetchAndActivateAsync() // [AdsSegment] RC chung: thời gian Inter + level_set
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    Debug.LogError("Remote Config failed.");
                    return;
                }

                InterRewardedCooldownBonus = GetInterRewardedCooldownBonus();
                InterSkipAfterRewardedAtEndGame = GetInterSkipAfterRewarded();

                Debug.Log(
                    $"Remote Config loaded. " +
                    $"InterRewardedCooldownBonus = {InterRewardedCooldownBonus}s, " +
                    $"InterSkipAfterRewardedAtEndGame = {InterSkipAfterRewardedAtEndGame}");
            });
    }

    private float GetInterRewardedCooldownBonus()
    {
        double value = FirebaseRemoteConfig.DefaultInstance
            .GetValue("Inter_Rewarded_Cooldown_Bonus")
            .DoubleValue;

        return value > 0 ? (float)value : 0f; 
    }

    private bool GetInterSkipAfterRewarded()
    {
        return FirebaseRemoteConfig.DefaultInstance
            .GetValue("Inter_Skip_After_Rewarded_At_EndGame")
            .BooleanValue;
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
        // Show có thể được gọi trước khi MREC được tạo → giữ trạng thái đó
        if (_mrecShowing) MaxSdk.ShowMRec(mrecAdUnitId);
        else MaxSdk.HideMRec(mrecAdUnitId);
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
        countLoadMrecAd = 0;
    }

    public void OnMRecAdLoadFailedEvent(string adUnitId, MaxSdkBase.ErrorInfo error)
    {
        countLoadMrecAd++;
        if (countLoadMrecAd < 4)
        {
            // Destroy rồi tạo lại (gọi CreateMRec chồng lên MREC cũ sẽ bị trùng), chờ 2^n giây
            Invoke(nameof(ChangeMRrecPosition), (float)Math.Pow(2, countLoadMrecAd));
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
        const float bottomMarginDp = 100f;

        float safeWidthDp = safeAreaPx.width / density;
        float safeHeightDp = safeAreaPx.height / density;

        // MAX tính (x, y) từ góc trên-trái của safe area => không cộng thêm inset
        float x = Mathf.Max(0f, (safeWidthDp - mrecWidthDp) * 0.5f);
        float y = Mathf.Max(0f, safeHeightDp - mrecHeightDp - bottomMarginDp);

        var config = new MaxSdk.AdViewConfiguration(x, y);
        MaxSdk.CreateMRec(mrecAdUnitId, config);
    }

    public void ChangeMRrecPosition()
    {
        // MAX SDK versions that use AdViewConfiguration do not expose a reliable
        // runtime XY setter for MREC. Recreate it at the desired safe-area position.
        CancelInvoke(nameof(ChangeMRrecPosition));
        MaxSdk.DestroyMRec(mrecAdUnitId);
        LoadMRecAds();
        // Giữ đúng trạng thái hiện/ẩn trước khi tạo lại
        if (_mrecShowing) MaxSdk.ShowMRec(mrecAdUnitId);
        else MaxSdk.HideMRec(mrecAdUnitId);
    }

    private bool _mrecShowing;

    public void ShowMRecAds()
    {
        if (isMarketing) return;
        if (IsRemoveAds) return;
        _mrecShowing = true;
        MaxSdk.ShowMRec(mrecAdUnitId);
        //Debug.LogError("SHOW MREC ADS");
    }

    public void HideMRecAds()
    {
        _mrecShowing = false;
        MaxSdk.HideMRec(mrecAdUnitId);
    }

    public void DestroyMRecAds()
    {
        MaxSdk.DestroyMRec(mrecAdUnitId);
    }

    #endregion

    #region Init Facebook SDK
    private void InitFaceBook()
    {
        if (!FB.IsInitialized)
        {
            // Initialize the Facebook SDK
            FB.Init(InitCallback, OnHideUnity);
        }
        else
        {
            // Already initialized, signal an app activation App Event
            FB.ActivateApp();
        }
    }
    private void InitCallback()
    {
        if (FB.IsInitialized)
        {
            // Signal an app activation App Event
            FB.ActivateApp();
            // Continue with Facebook SDK
            // ...
        }
        else
        {
            Debug.Log("Failed to Initialize the Facebook SDK");
        }
    }
    private void OnHideUnity(bool isGameShown)
    {
        if (!isGameShown)
        {
            // Pause the game - we will need to hide
            Time.timeScale = 0;
        }
        else
        {
            // Resume the game - we're getting focus again
            Time.timeScale = 1;
        }
    }
    #endregion

    #region Rev MAX to Firebase && Adjust
    private void OnRevenueMAXPaidEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        // Ad revenue paid. Use this callback to track user revenue.
        SendRevenueMAXToAdjust(adUnitId, adInfo);
        SendRevenueMAXToFirebase(adUnitId, adInfo);
    }


    void SendRevenueMAXToAdjust(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        if (adInfo == null) return;
        if (adInfo.Revenue < 0 || adInfo.Revenue >= 1) return;
        var adRevenue = new AdjustAdRevenue("applovin_max_sdk");
        adRevenue.SetRevenue(adInfo.Revenue, "USD");
        adRevenue.AdRevenueNetwork = adInfo.NetworkName;
        adRevenue.AdRevenueUnit = adInfo.AdUnitIdentifier;
        adRevenue.AdRevenuePlacement = adInfo.Placement;
        Adjust.TrackAdRevenue(adRevenue);
        Debug.Log($"Ad MAX revenue: {adRevenue}");
    }

    private void SendRevenueMAXToFirebase(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        if (adInfo == null) return;
        if (adInfo.Revenue < 0 || adInfo.Revenue >= 1) return;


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
    }


    #endregion


    #region =============== EVENT ADREVENUE ADMOD=================


    public void SendRevenueAdmob(AdValue args, string adFormat = "app_open")
    {
        SendRevenueAdmodToAdjust(args);
        SendRevenueAdmodToFirebase(args, adFormat);
    }

    public void SendRevenueAdmodToAdjust(AdValue args)
    {
        if (args == null) return;
        double value = args.Value * 0.000001f;
        if (value < 0 || value >= 1) return;
        AdjustAdRevenue adRevenue = new AdjustAdRevenue("admob_sdk");
        adRevenue.SetRevenue(value, "USD");
        Adjust.TrackAdRevenue(adRevenue);
    }

    public void SendRevenueAdmodToFirebase(AdValue args, string adFormat = "app_open")
    {
        if (args == null) return;
        double value = args.Value * 0.000001f;
        if (value < 0 || value >= 1) return;

        Firebase.Analytics.Parameter[] adParameters =
        {
           new Firebase.Analytics.Parameter("ad_source", "admob"),
           new Firebase.Analytics.Parameter("ad_format", adFormat),
           new Firebase.Analytics.Parameter("currency", "USD"),
           new Firebase.Analytics.Parameter("value", value)
       };
        FirebaseAnalytics.LogEvent("ad_impression", adParameters);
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
        AppStateEventNotifier.AppStateChanged -= OnAppStateChanged;
        if (ins == this)
        {
            _endCardFlow?.Dispose(); // [EndCard]
            _rewardEndCardFlow?.Dispose(); // [EndCard]
            ins = null;
        }
    }

    #region AdsSegment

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


