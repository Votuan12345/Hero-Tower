using AppsFlyerSDK;
using Firebase.Analytics;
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
        isFirstOpen =PlayerPrefs.GetInt("isFirstOpen", 0);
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
            //LoadBannerAd();
            //HideBannerAd();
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
        LoadBanner();
        HideBanner();
        LoadInterstitial();
        LoadRewardedAd();
        MaxSdk.LoadAppOpenAd(AppOpenAdUnitId);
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
        LoadInterstitial();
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
        LoadInterstitial();
    }

    private void OnInterstitialClickedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
    }

    private void OnInterstitialHiddenEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        // Interstitial ad is hidden. Pre-load the next ad.
        LoadInterstitial();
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
        //  Edit
        if (!receivedRewardComplete)
            CompleteRewardedVideo(false);

        receivedRewardComplete = false;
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
        LoadRewardedAd();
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

        LoadInterstitial();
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
        MaxSdk.CreateBanner(bannerAdUnitId, MaxSdkBase.BannerPosition.BottomCenter);

        // Set background or background color for banners to be fully functional
        MaxSdk.SetBannerBackgroundColor(bannerAdUnitId, colorBanner);

        LoadBanner();
        HideBanner();

        MaxSdkCallbacks.Banner.OnAdLoadedEvent += OnBannerAdLoadedEvent;
        MaxSdkCallbacks.Banner.OnAdLoadFailedEvent += OnBannerAdLoadFailedEvent;
        MaxSdkCallbacks.Banner.OnAdClickedEvent += OnBannerAdClickedEvent;
        MaxSdkCallbacks.Banner.OnAdRevenuePaidEvent += OnRevenueMAXPaidEvent;
        MaxSdkCallbacks.Banner.OnAdExpandedEvent += OnBannerAdExpandedEvent;
        MaxSdkCallbacks.Banner.OnAdCollapsedEvent += OnBannerAdCollapsedEvent;

        // Callback appOpen 
        MaxSdk.LoadAppOpenAd(AppOpenAdUnitId);
        MaxSdkCallbacks.AppOpen.OnAdHiddenEvent += OnAppOpenDismissedEvent;
        MaxSdkCallbacks.AppOpen.OnAdRevenuePaidEvent += OnRevenueMAXPaidEvent;
    }

    public void LoadBanner()
    {
        MaxSdk.LoadBanner(bannerAdUnitId);
    }

    public void ShowBanner()
    {
        if (isMarketing) return;
        MaxSdk.ShowBanner(bannerAdUnitId);
    }

    public void HideBanner()
    {
        MaxSdk.HideBanner(bannerAdUnitId);
    }

    public void DestroyBanner()
    {
        MaxSdk.DestroyBanner(bannerAdUnitId);
    }

    public bool CanShowInterstitial()
    {
        return MaxSdk.IsInterstitialReady(interstitialAdUnitId);
    }

    private void LoadInterstitial()
    {
        MaxSdk.LoadInterstitial(interstitialAdUnitId);
    }

    public void ShowInterstitial(string placement)
    {
        if (isMarketing) return;

        if (MaxSdk.IsInterstitialReady(interstitialAdUnitId))
        {
            MaxSdk.ShowInterstitial(interstitialAdUnitId, placement);
            isAdsShowing = true;
            FirebaseAnalytics.LogEvent("SHOW_INTER");
        }
        else
        {
            LoadInterstitial();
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

        if (!MaxSdk.IsRewardedAdReady(rewardedAdsAdUnitId))
        {
            LoadRewardedAd();
            callback?.Invoke(false);
            return;
        }

        receivedRewardComplete = false;
        OnCompleteRewardMethod = callback;
        MaxSdk.ShowRewardedAd(rewardedAdsAdUnitId, placeId);
        isAdsShowing = true;
        FirebaseAnalytics.LogEvent("SHOW_REWARDED");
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

    #endregion


    #region OPEN ADS

    //-------------------------------OPEN ADS----------------------------------------
    private bool isShowingOpenAds = false;
    public string AppOpenAdUnitId = "«Android-ad-unit-ID»";

    public void OnAppOpenDismissedEvent(string adUnitId, MaxSdk.AdInfo adInfo)
    {
        MaxSdk.LoadAppOpenAd(AppOpenAdUnitId);
        isShowingOpenAds = false;
        ShowBanner();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (!pauseStatus && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Loading" &&
            !isAdsShowing)
        {
            isShowingOpenAds = true;
            ShowAppOpenAd("OnAppStateChange");
        }
    }


    public void ShowAppOpenAd(string placement)
    {
        if (isMarketing) return;
        if (isFirstOpen == 0)
        {
            isFirstOpen = 1;
            PlayerPrefs.SetInt("isFirstOpen", 1);
        }
        else
        {
            if (MaxSdk.IsAppOpenAdReady(AppOpenAdUnitId))
            {
                MaxSdk.ShowAppOpenAd(AppOpenAdUnitId);
                HideBanner();
            }
            else
            {
                MaxSdk.LoadAppOpenAd(AppOpenAdUnitId);
            }
        }
    }

    #endregion

    #region Init Firebase

    private void InitFbase()
    {
        Firebase.FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(task =>
        {
            FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
            var dependencyStatus = task.Result;
            if (dependencyStatus == Firebase.DependencyStatus.Available)
            {
                // Create and hold a reference to your FirebaseApp,
                // where app is a Firebase.FirebaseApp property of your application class.
                //   app = Firebase.FirebaseApp.DefaultInstance;

                // Set a flag here to indicate whether Firebase is ready to use by your app.
            }
            else
            {
                UnityEngine.Debug.LogError(System.String.Format(
                    "Could not resolve all Firebase dependencies: {0}", dependencyStatus));
                // Firebase Unity SDK is not safe to use here.
            }
        });
    }

    #endregion
    
    #region MrecBanner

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
}