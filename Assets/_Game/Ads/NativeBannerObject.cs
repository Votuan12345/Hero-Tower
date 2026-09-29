using AppsFlyerSDK;
using Firebase.Analytics;
using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Rendering.DebugUI;

public sealed class NativeBannerObject : MonoBehaviour
{
    public bool IsAdLoaded { get; private set; }
    public bool IsShowingAd { get; private set; }

    [SerializeField] private float baseRetryDelay = 5f;
    [SerializeField] private float maxRetryDelay = 60f;

    private string _adId;
    private int _refreshInterval = 30;
    private NativeBannerPosition _bannerPosition = NativeBannerPosition.Bottom;
    private NativeBannerBridge _bridge;
    private Action _onAdOpened;
    private Action _onAdClosed;
    private int _retryAttempt;
    private bool _isInitialized;
    private bool _isLoading;
    private string _pendingConfig;

    public void Init(string adId, int refreshInterval = 30,
        NativeBannerPosition bannerPosition = NativeBannerPosition.Bottom)
    {
        if (_isInitialized)
            return;

        if (string.IsNullOrWhiteSpace(adId))
        {
            Debug.LogWarning("[NativeBanner] Ad Unit ID is empty.");
            return;
        }

        _adId = adId;
        _refreshInterval = Mathf.Max(0, refreshInterval);
        _bannerPosition = bannerPosition;
        _bridge = new NativeBannerBridge(gameObject);
        RegisterCallbacks();
        _isInitialized = true;

        if (!string.IsNullOrWhiteSpace(_pendingConfig))
            _bridge.SetNativeBannerConfig(_pendingConfig);

        LoadAd();
    }

    public void ApplyConfig(string config)
    {
        _pendingConfig = config;
        if (_isInitialized && _bridge != null && !string.IsNullOrWhiteSpace(config))
            _bridge.SetNativeBannerConfig(config);
    }

    public void LoadAd()
    {
        if (!_isInitialized || _bridge == null || IsAdLoaded || _isLoading)
            return;

        CancelInvoke(nameof(LoadAd));
        _isLoading = true;
        _bridge.LoadNativeBanner(_adId);
    }

    public bool ShowAd(Action onAdOpened = null, Action onAdClosed = null)
    {
        return ShowAd(_refreshInterval, _bannerPosition, onAdOpened, onAdClosed);
    }

    public bool ShowAd(int refreshInterval, NativeBannerPosition bannerPosition,
        Action onAdOpened = null, Action onAdClosed = null)
    {
        if (!_isInitialized || _bridge == null || !IsAdLoaded || IsShowingAd)
        {
            if (!IsAdLoaded)
                DelayLoadAd();
            return false;
        }

        _refreshInterval = Mathf.Max(0, refreshInterval);
        _bannerPosition = bannerPosition;
        _onAdOpened = onAdOpened;
        _onAdClosed = onAdClosed;
        IsShowingAd = true;

        if (_bridge.ShowNativeBanner(_refreshInterval, (int)_bannerPosition))
            return true;

        IsShowingAd = false;
        ClearCallbacks();
        return false;
    }

    public void CloseAd()
    {
        if (!_isInitialized || _bridge == null || !IsShowingAd)
            return;
        _bridge.CloseNativeBanner();
    }

    public int GetBannerHeight()
    {
        return _bridge == null ? 0 : _bridge.GetNativeBannerHeight();
    }

    public void OnNativeBannerLoaded(string message)
    {
        _isLoading = false;
        IsAdLoaded = true;
        _retryAttempt = 0;
        Debug.Log($"[NativeBanner] [{_adId}] Loaded: {message}");
    }

    public void OnNativeBannerOpened(string message)
    {
        IsShowingAd = true;
        _onAdOpened?.Invoke();
        Debug.Log($"[NativeBanner] [{_adId}] Opened: {message}");
    }

    public void OnNativeBannerLoadFail(string message)
    {
        _isLoading = false;
        IsAdLoaded = false;
        Debug.LogWarning($"[NativeBanner] [{_adId}] Load failed: {message}");
        DelayLoadAd();
    }

    public void OnNativeBannerClosed(string message)
    {
        IsShowingAd = false;
        IsAdLoaded = false;
        var callback = _onAdClosed;
        ClearCallbacks();
        callback?.Invoke();
        Debug.Log($"[NativeBanner] [{_adId}] Closed: {message}");
        DelayLoadAd();
    }

    public void OnNativeBannerPaid(string message)
    {
        Debug.Log($"[NativeBanner] Paid: {message}");

        var data = JsonUtility.FromJson<ImpressionData>(message);

        if (data == null || data.Revenue < 0 || data.Revenue >= 1)
            return;

        var additionalParams = new Dictionary<string, string>
    {
        { AdRevenueScheme.AD_TYPE, "native" }
    };

        var revenueData = new AFAdRevenueData("admob", MediationNetwork.GoogleAdMob, data.CurrencyCode, data.Revenue);

        AppsFlyer.logAdRevenue(revenueData, additionalParams);

        // Firebase
        Firebase.Analytics.Parameter[] adParameters =
       {
            new Firebase.Analytics.Parameter("ad_source", "admob"),
            new Firebase.Analytics.Parameter("ad_format", "native"),
            new Firebase.Analytics.Parameter("currency", data.CurrencyCode),
            new Firebase.Analytics.Parameter("value", data.Revenue)
        };
        FirebaseAnalytics.LogEvent("ad_impression", adParameters);
    }

    public void OnNativeBannerClick(string message) => Debug.Log($"[NativeBanner] [{_adId}] Clicked: {message}");

    private void RegisterCallbacks()
    {
        _bridge.SetAdLoadedListener(nameof(OnNativeBannerLoaded));
        _bridge.SetAdOpenedListener(nameof(OnNativeBannerOpened));
        _bridge.SetAdLoadFailListener(nameof(OnNativeBannerLoadFail));
        _bridge.SetAdClosedListener(nameof(OnNativeBannerClosed));
        _bridge.SetAdPaidListener(nameof(OnNativeBannerPaid));
        _bridge.SetAdClickListener(nameof(OnNativeBannerClick));
    }

    private void DelayLoadAd()
    {
        if (!_isInitialized)
            return;

        CancelInvoke(nameof(LoadAd));
        _isLoading = false;
        var delay = Mathf.Min(baseRetryDelay * Mathf.Pow(2f, _retryAttempt), maxRetryDelay);
        _retryAttempt++;
        Invoke(nameof(LoadAd), delay);
    }

    private void ClearCallbacks()
    {
        _onAdOpened = null;
        _onAdClosed = null;
    }

    private void OnDestroy()
    {
        CancelInvoke();
        if (IsShowingAd)
            _bridge?.CloseNativeBanner();
        ClearCallbacks();
    }
}
