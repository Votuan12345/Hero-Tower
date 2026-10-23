using GoogleMobileAds.Common;
using UnityEngine;

/// <summary>
/// Các helper dùng chung cho cầu nối Native Ad (thư viện Java <c>com.cscmobi.ads</c>):
/// lấy Activity hiện tại của Unity, chạy hành động trên Android UI thread,
/// khởi tạo Google Mobile Ads và lấy enum FullLayout.
/// Xem tài liệu: Assets/CSCMobiPlugin/NativeAd/unity-nativead-integration.md
/// </summary>
public static class NativeAdBridge
{
    // Hằng số ViewGroup.LayoutParams
    public const int MATCH_PARENT = -1;
    public const int WRAP_CONTENT = -2;

    /// <summary>Lấy Activity hiện tại của Unity (null khi chạy trong Editor).</summary>
    public static AndroidJavaObject CurrentActivity()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            return player.GetStatic<AndroidJavaObject>("currentActivity");
#else
        return null;
#endif
    }

    /// <summary>
    /// Chạy một hành động trên Android UI thread. Bắt buộc cho mọi lệnh
    /// load / show / hide / destroy của Native Ad.
    /// </summary>
    public static void RunOnUiThread(System.Action action)
    {
        if (action == null) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        var activity = CurrentActivity();
        if (activity == null) return;
        activity.Call("runOnUiThread", new AndroidJavaRunnable(() => action()));
#else
        action();
#endif
    }

    /// <summary>
    /// Khởi tạo Google Mobile Ads qua <c>NativeAd.initialize</c>. Gọi 1 lần lúc app khởi động.
    /// </summary>
    public static void InitializeSdk()
    {
        // Bơm callback từ Android UI thread về Unity main thread. Proxy
        // NativeAdListenerCallback đẩy Action vào MobileAdsEventExecutor, nhưng
        // hàng đợi chỉ được xả trong Update() của GameObject do Initialize() tạo.
        // Không có bước này thì mọi callback (onAdLoaded/onAdFailedToLoad...) kẹt
        // trong hàng đợi và event C# không bao giờ chạy. Gọi trên Unity main thread.
        MobileAdsEventExecutor.Initialize();

#if UNITY_ANDROID && !UNITY_EDITOR
        var activity = CurrentActivity();
        if (activity == null) return;
        activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
        {
            using (var cls = new AndroidJavaClass("com.cscmobi.ads.NativeAd"))
                cls.CallStatic("initialize", activity);
        }));
#endif
    }

    /// <summary>
    /// Lấy giá trị enum <c>NativeAd.FullLayout</c> theo tên
    /// ("RANDOM", "LAYOUT_1".."LAYOUT_6"). Trả null trong Editor.
    /// </summary>
    public static AndroidJavaObject GetFullLayout(string valueName)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using (var cls = new AndroidJavaClass("com.cscmobi.ads.NativeAd$FullLayout"))
            return cls.GetStatic<AndroidJavaObject>(valueName);
#else
        return null;
#endif
    }
}
