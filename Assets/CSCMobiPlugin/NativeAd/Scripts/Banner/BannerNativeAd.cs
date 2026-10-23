using UnityEngine;

/// <summary>
/// Cầu nối C# tới Java <c>com.cscmobi.ads.BannerNativeAd</c> — Native Ad kiểu banner,
/// cố định <c>Mode.BANNER</c> và tự động refresh nội dung theo chu kỳ.
///
/// Banner cần một container <c>ViewGroup</c>. Unity không có sẵn nên bridge tự tạo một
/// <c>FrameLayout</c> và add vào content view của Activity (mặc định dính đáy màn hình).
/// </summary>
public class BannerNativeAd
{
    // Gravity: TOP=48, BOTTOM=80, CENTER_HORIZONTAL=1
    private const int GRAVITY_TOP = 48 | 1;
    private const int GRAVITY_BOTTOM = 80 | 1;

    private AndroidJavaObject _banner;
    private AndroidJavaObject _container;
    private NativeAdListenerCallback _listener;
    private string _currentAdUnitId = string.Empty;
    private bool _alignBottom = true;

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

    public BannerNativeAd()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        _banner = new AndroidJavaObject("com.cscmobi.ads.BannerNativeAd");
#endif
    }

    /// <summary>Đặt banner dính đáy (true) hay đỉnh (false) màn hình. Gọi trước <see cref="LoadAd"/>.</summary>
    public void SetAlignBottom(bool alignBottom) { _alignBottom = alignBottom; }

    /// <summary>Chu kỳ auto-refresh (giây), tối thiểu 1, mặc định 30.</summary>
    public void SetRefreshSeconds(int seconds)
    {
        if (_banner == null) return;
        _banner.Call("setRefreshSeconds", seconds);
    }

    public int GetRefreshSeconds()
    {
        if (_banner == null) return 0;
        return _banner.Call<int>("getRefreshSeconds");
    }

    /// <summary>Bật/tắt auto-refresh.</summary>
    public void SetAutoRefresh(bool autoRefresh)
    {
        if (_banner == null) return;
        _banner.Call("setAutoRefresh", autoRefresh);
    }

    public bool IsAutoRefresh()
    {
        if (_banner == null) return false;
        return _banner.Call<bool>("isAutoRefresh");
    }

    private NativeAdListenerCallback BuildListener()
    {
        return new NativeAdListenerCallback("BannerNativeAd")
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

    // Tạo FrameLayout container và add vào content view của Activity (chạy trên UI thread).
    private void EnsureContainer(AndroidJavaObject activity)
    {
        if (_container != null || activity == null) return;

        _container = new AndroidJavaObject("android.widget.FrameLayout", activity);
        var lp = new AndroidJavaObject(
            "android.widget.FrameLayout$LayoutParams",
            NativeAdBridge.MATCH_PARENT, NativeAdBridge.WRAP_CONTENT);
        lp.Set("gravity", _alignBottom ? GRAVITY_BOTTOM : GRAVITY_TOP);
        activity.Call("addContentView", _container, lp);
    }

    public void LoadAd(string adUnitId)
    {
#if UNITY_EDITOR
        Debug.LogWarning("BannerNativeAd in Editor not active");
#else
        if (_banner == null) return;
        _currentAdUnitId = adUnitId;
        _listener = BuildListener();
        var activity = NativeAdBridge.CurrentActivity();
        NativeAdBridge.RunOnUiThread(() =>
        {
            EnsureContainer(activity);
            _banner.Call("loadAd", activity, adUnitId, _listener);
        });
#endif
    }

    /// <summary>Hiện banner vào container do bridge quản lý.</summary>
    public void ShowAd()
    {
#if UNITY_EDITOR
        Debug.LogWarning("BannerNativeAd in Editor not active");
#else
        if (_banner == null || !IsReady()) return;
        var activity = NativeAdBridge.CurrentActivity();
        NativeAdBridge.RunOnUiThread(() =>
        {
            EnsureContainer(activity);
            _banner.Call<bool>("show", activity, _container);
        });
#endif
    }

    /// <summary>Ẩn tạm (gỡ view, dừng hiệu ứng) — không destroy, show lại được ngay.</summary>
    public void Hide()
    {
        if (_banner == null) return;
        NativeAdBridge.RunOnUiThread(() => _banner.Call<bool>("hide"));
    }

    /// <summary>Hủy banner. Muốn dùng lại phải <see cref="LoadAd"/>.</summary>
    public void Destroy()
    {
        if (_banner == null) return;
        NativeAdBridge.RunOnUiThread(() => _banner.Call("destroy"));
    }

    public bool IsReady()
    {
        if (_banner == null) return false;
        return _banner.Call<bool>("isReady");
    }

    // Thông tin nguồn ad (debug/analytics) — BannerNativeAd kế thừa NativeAd nên có sẵn.
    public string GetAdSourceName()
    {
        if (_banner == null) return string.Empty;
        return _banner.Call<string>("getAdSourceName");
    }

    public string GetAdapterClassName()
    {
        if (_banner == null) return string.Empty;
        return _banner.Call<string>("getAdapterClassName");
    }

    public string GetResponseId()
    {
        if (_banner == null) return string.Empty;
        return _banner.Call<string>("getResponseId");
    }
}
