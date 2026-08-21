using UnityEngine;

public sealed class NativeInterstitialBridge
{
    private readonly AndroidJavaObject _adManager;

    public NativeInterstitialBridge(GameObject eventListenerObject)
    {
        if (Application.platform != RuntimePlatform.Android)
            return;

        if (eventListenerObject == null)
        {
            Debug.LogError("[NativeInterstitialBridge] Event listener object is null.");
            return;
        }

        try
        {
            using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            var currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
            _adManager = new AndroidJavaObject("com.hc.fullscreennative.NativeAdManager");
            _adManager.Call("init", currentActivity);
            _adManager.Call("setListenerObject", eventListenerObject.name);
        }
        catch (AndroidJavaException e)
        {
            Debug.LogError($"[NativeInterstitialBridge] Init failed: {e}");
        }
    }

    public bool IsReady => Application.platform == RuntimePlatform.Android && _adManager != null;

    public void SetAdLoadedListener(string methodName) => Call("setAdLoadedListener", methodName);
    public void SetAdOpenedListener(string methodName) => Call("setAdOpenedListener", methodName);
    public void SetAdLoadFailListener(string methodName) => Call("setAdLoadFailListener", methodName);
    public void SetAdClosedListener(string methodName) => Call("setAdClosedListener", methodName);
    public void SetAdPaidListener(string methodName) => Call("setAdPaidListener", methodName);
    public void SetAdClickListener(string methodName) => Call("setAdClickListener", methodName);

    public void LoadNativeInterstitial(string adUnitId)
    {
        if (!IsReady || string.IsNullOrWhiteSpace(adUnitId))
            return;

        Call("loadNativeAd", adUnitId);
    }

    public bool ShowNativeInterstitial(string placement, int closeDelay, bool randomizeCloseButtonPosition)
    {
        return TryCall("showNativeAd", placement ?? string.Empty, Mathf.Max(0, closeDelay), randomizeCloseButtonPosition);
    }

    public bool ShowNativeInterstitialDouble(string placement, string extraAdId, int closeDelay,
        bool randomizeCloseButtonPosition)
    {
        if (string.IsNullOrWhiteSpace(extraAdId))
            return false;

        return TryCall("showNativeAdDouble", placement ?? string.Empty, extraAdId, Mathf.Max(0, closeDelay),
            randomizeCloseButtonPosition);
    }

    public void SetNativeInterstitialConfig(string config)
    {
        if (!string.IsNullOrWhiteSpace(config))
            Call("setNativeAdConfig", config);
    }

    private void Call(string methodName, params object[] args)
    {
        TryCall(methodName, args);
    }

    private bool TryCall(string methodName, params object[] args)
    {
        if (!IsReady)
            return false;

        try
        {
            _adManager.Call(methodName, args);
            return true;
        }
        catch (AndroidJavaException e)
        {
            Debug.LogError($"[NativeInterstitialBridge] {methodName} failed: {e}");
            return false;
        }
    }
}
