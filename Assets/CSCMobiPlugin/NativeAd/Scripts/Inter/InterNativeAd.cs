using GoogleMobileAds.Common;
using UnityEngine;

/// <summary>
/// Cầu nối C# tới Java <c>com.cscmobi.ads.InterNativeAd</c> — Native Ad toàn màn hình
/// (kiểu Interstitial), cố định <c>Mode.FULL</c>.
/// Luồng dùng: <see cref="LoadAd"/> → nhận <see cref="OnAdLoadedEvent"/> → <see cref="ShowAd"/>.
/// </summary>
public class InterNativeAd
{
    private AndroidJavaObject _ad;
    private NativeAdListenerCallback _listener;
    private string _currentAdUnitId = string.Empty;

    // Các event C# (đã được marshal về Unity main thread).
    public System.Action<string> OnAdStartLoadEvent;
    public System.Action<string> OnAdLoadedEvent;
    public System.Action<string, string> OnAdFailedToLoadEvent;
    public System.Action<string> OnAdFullScreenContentOpenedEvent;
    public System.Action<string> OnAdFullScreenContentClosedEvent;
    public System.Action<string, string> OnAdFullScreenContentFailedEvent;
    public System.Action<string> OnCloseClickEvent;
    public System.Action<string> OnMediaClickEvent;
    public System.Action<string> OnAdClickedEvent;
    public System.Action<string> OnAdImpressionRecordedEvent;
    public System.Action<string, long, string, int> OnAdPaidEvent;

    public InterNativeAd()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        _ad = new AndroidJavaObject("com.cscmobi.ads.InterNativeAd");
#endif
    }

    private NativeAdListenerCallback BuildListener()
    {
        return new NativeAdListenerCallback("InterNativeAd")
        {
            OnAdStartLoad = id => OnAdStartLoadEvent?.Invoke(id),
            OnAdLoaded = id => OnAdLoadedEvent?.Invoke(id),
            OnAdFailedToLoad = (id, e) => OnAdFailedToLoadEvent?.Invoke(id, e),
            OnAdFullScreenContentOpened = id => OnAdFullScreenContentOpenedEvent?.Invoke(id),
            OnAdFullScreenContentClosed = id => OnAdFullScreenContentClosedEvent?.Invoke(id),
            OnAdFullScreenContentFailed = (id, e) => OnAdFullScreenContentFailedEvent?.Invoke(id, e),
            OnCloseClick = id => OnCloseClickEvent?.Invoke(id),
            OnMediaClick = id => OnMediaClickEvent?.Invoke(id),
            OnAdClicked = id => OnAdClickedEvent?.Invoke(id),
            OnAdImpressionRecorded = id => OnAdImpressionRecordedEvent?.Invoke(id),
            OnAdPaid = (id, micros, cur, prec) => OnAdPaidEvent?.Invoke(id, micros, cur, prec),
        };
    }

    /// <summary>Tải quảng cáo cho <paramref name="adUnitId"/> (Native Advanced unit).</summary>
    public void LoadAd(string adUnitId)
    {
#if UNITY_EDITOR
        Debug.LogWarning("InterNativeAd in Editor not active");
#else
        if (_ad == null) return;
        _currentAdUnitId = adUnitId;
        _listener = BuildListener();
        var activity = NativeAdBridge.CurrentActivity();
        NativeAdBridge.RunOnUiThread(() => _ad.Call("load", activity, adUnitId, _listener));
#endif
    }

    /// <summary>
    /// Chọn layout cho lần show kế tiếp (<see cref="NativeAdFullLayout.RANDOM"/> hoặc LAYOUT_1..6).
    /// Gọi trước <see cref="ShowAd"/>.
    /// </summary>
    public void SetLayout(NativeAdFullLayout layout)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (_ad == null) return;
        var layoutObj = NativeAdBridge.GetFullLayout(layout.ToString());
        if (layoutObj != null) _ad.Call("setLayout", layoutObj);
#endif
    }

    /// <summary>Hiện quảng cáo full màn hình (gọi sau khi nhận <see cref="OnAdLoadedEvent"/>).</summary>
    public void ShowAd()
    {
#if UNITY_EDITOR
        Debug.LogWarning("InterNativeAd in Editor not active");
#else
        if (_ad == null || !IsReady())
        {
            string adId = string.IsNullOrEmpty(_currentAdUnitId) ? "Unknown" : _currentAdUnitId;
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
                OnAdFullScreenContentFailedEvent?.Invoke(adId, "Ad is not ready"));
            return;
        }
        var activity = NativeAdBridge.CurrentActivity();
        NativeAdBridge.RunOnUiThread(() => _ad.Call<bool>("show", activity));
#endif
    }

    /// <summary>Ẩn tạm (không destroy) — <see cref="IsReady"/> vẫn true, show lại được.</summary>
    public void Hide()
    {
        if (_ad == null) return;
        NativeAdBridge.RunOnUiThread(() => _ad.Call<bool>("hide"));
    }

    /// <summary>Hủy quảng cáo, giải phóng tài nguyên. Muốn dùng lại phải <see cref="LoadAd"/>.</summary>
    public void Destroy()
    {
        if (_ad == null) return;
        NativeAdBridge.RunOnUiThread(() => _ad.Call("destroy"));
    }

    public bool IsReady()
    {
        if (_ad == null) return false;
        return _ad.Call<bool>("isReady");
    }

    public bool IsShowing()
    {
        if (_ad == null) return false;
        return _ad.Call<bool>("isShowing");
    }
}
