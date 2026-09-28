using AppsFlyerSDK;
using Firebase.Analytics;
using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class NativeAppOpenObject : MonoBehaviour
{
    public bool IsAdLoaded { get; private set; }
    public bool IsShowingAd { get; private set; }

    [SerializeField] private float baseRetryDelay = 5f;
    [SerializeField] private float maxRetryDelay = 60f;

    private string _adId;
    private NativeAppOpenBridge _bridge;
    private Action _onAdOpened;
    private Action _onAdClosed;
    private int _retryAttempt;
    private bool _isInitialized;
    private bool _isLoading;
    private string _pendingConfig;

    public void Init(string adId)
    {
        if (_isInitialized)
            return;

        if (string.IsNullOrWhiteSpace(adId))
        {
            Debug.LogWarning("[NativeAppOpen] Ad Unit ID is empty.");
            return;
        }

        _adId = adId;
        _bridge = new NativeAppOpenBridge(gameObject);
        RegisterCallbacks();
        _isInitialized = true;

        if (!string.IsNullOrWhiteSpace(_pendingConfig))
            _bridge.SetNativeAppOpenConfig(_pendingConfig);

        LoadAd();
    }

    public void ApplyConfig(string config)
    {
        _pendingConfig = config;
        if (_isInitialized && _bridge != null && !string.IsNullOrWhiteSpace(config))
            _bridge.SetNativeAppOpenConfig(config);
    }

    public void LoadAd()
    {
        if (!_isInitialized || _bridge == null || IsAdLoaded || IsShowingAd || _isLoading)
            return;

        CancelInvoke(nameof(LoadAd));
        _isLoading = true;
        _bridge.LoadNativeAppOpen(_adId);
    }

    public bool ShowAd(string placement, bool randomizeCloseButtonPosition = false,
        Action onAdOpened = null, Action onAdClosed = null)
    {
        return ShowAd(placement, 3, randomizeCloseButtonPosition, onAdOpened, onAdClosed);
    }

    public bool ShowAd(string placement, int closeDelay, bool randomizeCloseButtonPosition = false,
        Action onAdOpened = null, Action onAdClosed = null)
    {
        if (!_isInitialized || _bridge == null || !IsAdLoaded || IsShowingAd)
        {
            if (!IsAdLoaded)
                DelayLoadAd();
            return false;
        }

        _onAdOpened = onAdOpened;
        _onAdClosed = onAdClosed;
        IsAdLoaded = false;
        IsShowingAd = true;

        if (_bridge.ShowNativeAppOpen(placement, closeDelay, randomizeCloseButtonPosition))
            return true;

        IsShowingAd = false;
        ClearCallbacks();
        DelayLoadAd();
        return false;
    }

    public void OnNativeAppOpenLoaded(string message)
    {
        _isLoading = false;
        IsAdLoaded = true;
        _retryAttempt = 0;
        Debug.Log($"[NativeAppOpen] [{_adId}] Loaded: {message}");
    }

    public void OnNativeAppOpenOpened(string message)
    {
        IsShowingAd = true;
        _onAdOpened?.Invoke();
        Debug.Log($"[NativeAppOpen] [{_adId}] Opened: {message}");
    }

    public void OnNativeAppOpenLoadFail(string message)
    {
        _isLoading = false;
        IsAdLoaded = false;
        Debug.LogWarning($"[NativeAppOpen] [{_adId}] Load failed: {message}");
        DelayLoadAd();
    }

    public void OnNativeAppOpenClosed(string message)
    {
        IsShowingAd = false;
        IsAdLoaded = false;
        var callback = _onAdClosed;
        ClearCallbacks();
        callback?.Invoke();
        Debug.Log($"[NativeAppOpen] [{_adId}] Closed: {message}");
        DelayLoadAd();
    }

    public void OnNativeAppOpenPaid(string message)
    {
        Debug.Log($"[NativeAppOpen] [{_adId}] Paid: {message}");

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

    public void OnNativeAppOpenClick(string message) => Debug.Log($"[NativeAppOpen] [{_adId}] Clicked: {message}");

    private void RegisterCallbacks()
    {
        _bridge.SetAdLoadedListener(nameof(OnNativeAppOpenLoaded));
        _bridge.SetAdOpenedListener(nameof(OnNativeAppOpenOpened));
        _bridge.SetAdLoadFailListener(nameof(OnNativeAppOpenLoadFail));
        _bridge.SetAdClosedListener(nameof(OnNativeAppOpenClosed));
        _bridge.SetAdPaidListener(nameof(OnNativeAppOpenPaid));
        _bridge.SetAdClickListener(nameof(OnNativeAppOpenClick));
    }

    private void DelayLoadAd()
    {
        if (!_isInitialized || IsShowingAd)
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
        ClearCallbacks();
    }
}
