using UnityEngine;

public class NativeBannerBridge
{
    private readonly AndroidJavaObject _adManager;
    private readonly GameObject _eventListenerObject;

    public NativeBannerBridge(GameObject eventListenerObject)
    {
        _eventListenerObject = eventListenerObject;
#if UNITY_EDITOR
        return; // Không có SDK Android thật trong Editor — Load/Show bên dưới sẽ mock.
#endif
        if (Application.platform != RuntimePlatform.Android)
            return;

        if (eventListenerObject == null)
        {
            Debug.LogError("[NativeBannerBridge] Event listener object is null.");
            return;
        }

        var unityPlayer = new AndroidJavaClass(
            "com.unity3d.player.UnityPlayer"
        );

        var currentActivity =
            unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");

        _adManager = new AndroidJavaObject(
            "com.hc.fullscreennative.NativeAdManager"
        );

        _adManager.Call("init", currentActivity);

        _adManager.Call(
            "setListenerObject",
            eventListenerObject.name
        );
    }

    #region Listener

    public void SetAdLoadedListener(string methodName)
    {
        if (!IsAndroid())
            return;

        _adManager.Call(
            "setAdLoadedListener",
            methodName
        );
    }

    public void SetAdOpenedListener(string methodName)
    {
        if (!IsAndroid())
            return;

        _adManager.Call(
            "setAdOpenedListener",
            methodName
        );
    }

    public void SetAdLoadFailListener(string methodName)
    {
        if (!IsAndroid())
            return;

        _adManager.Call(
            "setAdLoadFailListener",
            methodName
        );
    }

    public void SetAdClosedListener(string methodName)
    {
        if (!IsAndroid())
            return;

        _adManager.Call(
            "setAdClosedListener",
            methodName
        );
    }

    public void SetAdPaidListener(string methodName)
    {
        if (!IsAndroid())
            return;

        _adManager.Call(
            "setAdPaidListener",
            methodName
        );
    }

    public void SetAdClickListener(string methodName)
    {
        if (!IsAndroid())
            return;

        _adManager.Call(
            "setAdClickListener",
            methodName
        );
    }

    #endregion

    #region Load

    public void LoadNativeBanner(string adUnitId)
    {
#if UNITY_EDITOR
        _eventListenerObject?.SendMessage("OnNativeBannerLoaded", "Editor Mock Ad", SendMessageOptions.DontRequireReceiver);
        return;
#endif

        if (!IsAndroid())
            return;

        if (string.IsNullOrEmpty(adUnitId))
        {
            Debug.LogWarning(
                "[NativeBannerBridge] Ad Unit ID is empty."
            );

            return;
        }

        // NativeAdManager hiện tại dùng chung API loadNativeAd.
        _adManager.Call(
            "loadNativeAd",
            adUnitId
        );
    }

    #endregion

    #region Show / Hide

    public bool ShowNativeBanner(
    int refreshInterval,
    int bannerPosition)
    {

#if UNITY_EDITOR

        _eventListenerObject?.SendMessage(

            "OnNativeBannerOpened",

            "Editor Mock Ad",

            SendMessageOptions.DontRequireReceiver

        );

        return true;

#else

    if (!IsAndroid())

        return false;
 
    try

    {

        _adManager.Call(

            "showNativeAdBanner",

            refreshInterval,

            bannerPosition

        );
 
        return true;

    }

    catch (AndroidJavaException e)

    {

        Debug.LogError(

            $"[NativeBannerBridge] showNativeAdBanner failed: {e}"

        );
 
        return false;

    }

#endif

    }


    public void CloseNativeBanner()
    {

#if UNITY_EDITOR
        _eventListenerObject?.SendMessage("OnNativeBannerClosed", "Editor Mock Ad", SendMessageOptions.DontRequireReceiver);
        return;
#endif

        if (!IsAndroid())
            return;

        _adManager.Call(
            "closeNativeAdBanner"
        );
    }

    #endregion

    #region Info

    public int GetNativeBannerHeight()
    {
        if (!IsAndroid())
            return 0;

        return _adManager.Call<int>(
            "getBannerHeight"
        );
    }

    #endregion

    #region Config

    public void SetNativeBannerConfig(string config)
    {
        if (!IsAndroid())
            return;

        _adManager.Call(
            "setNativeAdConfig",
            config
        );
    }

    #endregion

    #region Utility

    private bool IsAndroid()
    {
        return Application.platform == RuntimePlatform.Android
               && _adManager != null;
    }

    #endregion
}
