using UnityEngine;

// NOTE: This bridge uses the AAR's fullscreen native API at an app-open placement.
// It is not Google Mobile Ads AppOpenAd format.
public sealed class NativeAppOpenBridge
{
    private readonly AndroidJavaObject _adManager;

    public NativeAppOpenBridge(GameObject eventListenerObject)
    {
        if (Application.platform != RuntimePlatform.Android)
            return;

        if (eventListenerObject == null)
        {
            Debug.LogError("[NativeAppOpenBridge] Event listener object is null.");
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
            Debug.LogError($"[NativeAppOpenBridge] Init failed: {e}");
        }
    }

    public bool IsReady => Application.platform == RuntimePlatform.Android && _adManager != null;

    public void SetAdLoadedListener(string methodName) => Call("setAdLoadedListener", methodName);
    public void SetAdOpenedListener(string methodName) => Call("setAdOpenedListener", methodName);
    public void SetAdLoadFailListener(string methodName) => Call("setAdLoadFailListener", methodName);
    public void SetAdClosedListener(string methodName) => Call("setAdClosedListener", methodName);
    public void SetAdPaidListener(string methodName) => Call("setAdPaidListener", methodName);
    public void SetAdClickListener(string methodName) => Call("setAdClickListener", methodName);

    public void LoadNativeAppOpen(string adUnitId)
    {
        if (!IsReady || string.IsNullOrWhiteSpace(adUnitId))
            return;
        Call("loadNativeAd", adUnitId);
    }

    public bool ShowNativeAppOpen(string placement, int closeDelay, bool randomizeCloseButtonPosition)
    {
        return TryCall("showNativeAd", placement ?? string.Empty, Mathf.Max(0, closeDelay), randomizeCloseButtonPosition);
    }

    public void SetNativeAppOpenConfig(string config)
    {
        if (!string.IsNullOrWhiteSpace(config))
            Call("setNativeAdConfig", config);
    }

    private void Call(string methodName, params object[] args) => TryCall(methodName, args);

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
            Debug.LogError($"[NativeAppOpenBridge] {methodName} failed: {e}");
            return false;
        }
    }
}
