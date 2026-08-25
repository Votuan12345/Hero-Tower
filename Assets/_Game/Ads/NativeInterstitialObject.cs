using System;
using UnityEngine;

public class NativeInterstitialObject : MonoBehaviour
{
    public bool IsAdLoaded { get; private set; }
    public bool IsShowingAd { get; private set; }

    private string _adId;

    private NativeInterstitialBridge _bridge;
    private string _pendingConfig;

    private Action _onAdOpened;
    private Action _onAdClosed;

    private int _retryAttempt;
    private bool _isInitialized;

    #region Init

    public void Init(string adId)

    {

        if (_isInitialized)

            return;

        if (string.IsNullOrWhiteSpace(adId))

        {

            Debug.LogWarning(

                "[NativeInterstitial] Ad Unit ID is empty."

            );

            return;

        }

        _adId = adId;

        _bridge =

            new NativeInterstitialBridge(gameObject);

        RegisterCallbacks();

        _isInitialized = true;

        if (!string.IsNullOrWhiteSpace(_pendingConfig))

        {

            _bridge.SetNativeInterstitialConfig(

                _pendingConfig

            );

        }

        LoadAd();

    }

    private void RegisterCallbacks()
    {
        _bridge.SetAdLoadedListener(
            nameof(OnNativeInterstitialLoaded)
        );

        _bridge.SetAdOpenedListener(
            nameof(OnNativeInterstitialOpened)
        );

        _bridge.SetAdLoadFailListener(
            nameof(OnNativeInterstitialLoadFail)
        );

        _bridge.SetAdClosedListener(
            nameof(OnNativeInterstitialClosed)
        );

        _bridge.SetAdPaidListener(
            nameof(OnNativeInterstitialPaid)
        );

        _bridge.SetAdClickListener(
            nameof(OnNativeInterstitialClick)
        );
    }

    #endregion

    #region Load

    public void LoadAd()
    {
        if (!_isInitialized)
            return;

        if (IsAdLoaded)
            return;

        CancelInvoke(nameof(LoadAd));

        IsAdLoaded = false;

        _bridge.LoadNativeInterstitial(_adId);
    }

    private void DelayLoadAd()
    {
        CancelInvoke(nameof(LoadAd));

        const float retryDelay = 5f;

        Invoke(
            nameof(LoadAd),
            retryDelay
        );

        _retryAttempt++;
    }

    #endregion

    #region Show

    public bool ShowAd(
        string placement,
        bool randomizeCloseButtonPosition = false,
        Action onAdOpened = null,
        Action onAdClosed = null)
    {
        if (!IsAdLoaded)
        {
            DelayLoadAd();
            return false;
        }

        _onAdOpened = onAdOpened;
        _onAdClosed = onAdClosed;

        _bridge.ShowNativeInterstitial(
            placement,
            3,
            randomizeCloseButtonPosition
        );

        return true;
    }

    public bool ShowAd(
        string placement,
        int closeDelay,
        bool randomizeCloseButtonPosition = false,
        Action onAdOpened = null,
        Action onAdClosed = null)
    {
        if (!IsAdLoaded)
        {
            DelayLoadAd();
            return false;
        }

        _onAdOpened = onAdOpened;
        _onAdClosed = onAdClosed;

        _bridge.ShowNativeInterstitial(
            placement,
            closeDelay,
            randomizeCloseButtonPosition
        );

        return true;
    }

    public bool ShowAdDouble(
        string placement,
        string extraAdId,
        bool randomizeCloseButtonPosition = false,
        Action onAdOpened = null,
        Action onAdClosed = null)
    {
        if (!IsAdLoaded)
        {
            DelayLoadAd();
            return false;
        }

        _onAdOpened = onAdOpened;
        _onAdClosed = onAdClosed;

        _bridge.ShowNativeInterstitialDouble(
            placement,
            extraAdId,
            3,
            randomizeCloseButtonPosition
        );

        return true;
    }

    public void ApplyConfig(string config)
    {
        if (string.IsNullOrWhiteSpace(config))
            return;

        _pendingConfig = config;

        if (_isInitialized && _bridge != null)
        {
            _bridge.SetNativeInterstitialConfig(config);
        }
    }

    #endregion

    #region Callbacks

    public void OnNativeInterstitialLoaded(string message)
    {
        IsAdLoaded = true;
        _retryAttempt = 0;

        Debug.Log(
            $"[NativeInterstitial] [{_adId}] Loaded: {message}"
        );
    }

    public void OnNativeInterstitialOpened(string message)
    {
        IsShowingAd = true;

        _onAdOpened?.Invoke();

        Debug.Log(
            $"[NativeInterstitial] [{_adId}] Opened: {message}"
        );
    }

    public void OnNativeInterstitialLoadFail(string message)
    {
        IsAdLoaded = false;

        Debug.LogWarning(
            $"[NativeInterstitial] [{_adId}] Load failed: {message}"
        );

        DelayLoadAd();
    }

    public void OnNativeInterstitialClosed(string message)
    {
        IsShowingAd = false;
        IsAdLoaded = false;

        _onAdClosed?.Invoke();

        Debug.Log(
            $"[NativeInterstitial] [{_adId}] Closed: {message}"
        );

        // Load the next ad after the current one is consumed.
        DelayLoadAd();
    }

    public void OnNativeInterstitialPaid(string message)
    {
        Debug.Log(
            $"[NativeInterstitial] [{_adId}] Paid: {message}"
        );

        // TODO:
        // Parse impression/revenue data here if needed.
    }

    public void OnNativeInterstitialClick(string message)
    {
        Debug.Log(
            $"[NativeInterstitial] [{_adId}] Clicked: {message}"
        );
    }

    #endregion

    #region Remote Config

    private void SetNativeInterstitialConfig()
    {
        const string configName = "rocket_native_config";

        // TODO:
        // Read Firebase Remote Config and pass the value to the bridge.
        //
        // string configValue =
        //     FirebaseRemoteConfig.DefaultInstance
        //         .GetValue(configName)
        //         .StringValue;
        //
        // _bridge.SetNativeInterstitialConfig(configValue);

        Debug.Log(
            $"[NativeInterstitial] Waiting for Remote Config: {configName}"
        );
    }

    #endregion

    private void OnDestroy()
    {
        CancelInvoke();

        _onAdOpened = null;
        _onAdClosed = null;
    }
}
