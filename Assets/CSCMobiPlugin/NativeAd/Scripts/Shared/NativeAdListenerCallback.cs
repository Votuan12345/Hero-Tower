using GoogleMobileAds.Common;
using UnityEngine;

/// <summary>
/// Proxy hiện thực interface Java <c>com.cscmobi.ads.UnityAdListener</c>.
/// Nhận callback từ SDK (chạy trên Android UI thread) và marshal về Unity
/// main thread qua <see cref="MobileAdsEventExecutor"/> trước khi bắn Action.
///
/// LƯU Ý: phải khai báo ĐỦ tất cả method (kể cả <c>onCloseClick</c> / <c>onMediaClick</c>
/// vốn là <c>default</c> bên Java) để proxy không bị lỗi khi SDK gọi tới.
/// Tên method phải khớp CHÍNH XÁC camelCase với interface Java.
/// </summary>
public class NativeAdListenerCallback : AndroidJavaProxy
{
    public System.Action<string> OnAdStartLoad;
    public System.Action<string> OnAdLoaded;
    public System.Action<string, string> OnAdFailedToLoad;
    public System.Action<string, string> OnAdFullScreenContentFailed;
    public System.Action<string> OnAdFullScreenContentOpened;
    public System.Action<string> OnAdFullScreenContentClosed;
    public System.Action<string> OnCloseClick;
    public System.Action<string> OnMediaClick;
    public System.Action<string> OnAdClicked;
    public System.Action<string> OnAdImpressionRecorded;
    public System.Action<string, long, string, int> OnAdPaid;

    private readonly string _tag;

    public NativeAdListenerCallback(string tag = "NativeAd")
        : base("com.cscmobi.ads.UnityAdListener")
    {
        _tag = tag;
    }

    public void onAdStartLoad(string adUnitId)
    {
        Debug.Log($"===> [{_tag}] onAdStartLoad: {adUnitId}");
        MobileAdsEventExecutor.ExecuteInUpdate(() => OnAdStartLoad?.Invoke(adUnitId));
    }

    public void onAdLoaded(string adUnitId)
    {
        Debug.Log($"===> [{_tag}] onAdLoaded: {adUnitId}");
        MobileAdsEventExecutor.ExecuteInUpdate(() => OnAdLoaded?.Invoke(adUnitId));
    }

    public void onAdFailedToLoad(string adUnitId, string error)
    {
        Debug.Log($"===> [{_tag}] onAdFailedToLoad: {error}");
        MobileAdsEventExecutor.ExecuteInUpdate(() => OnAdFailedToLoad?.Invoke(adUnitId, error));
    }

    public void onAdFullScreenContentFailed(string adUnitId, string error)
    {
        Debug.Log($"===> [{_tag}] onAdFullScreenContentFailed: {error}");
        MobileAdsEventExecutor.ExecuteInUpdate(() => OnAdFullScreenContentFailed?.Invoke(adUnitId, error));
    }

    public void onAdFullScreenContentOpened(string adUnitId)
    {
        Debug.Log($"===> [{_tag}] onAdFullScreenContentOpened");
        MobileAdsEventExecutor.ExecuteInUpdate(() => OnAdFullScreenContentOpened?.Invoke(adUnitId));
    }

    public void onAdFullScreenContentClosed(string adUnitId)
    {
        Debug.Log($"===> [{_tag}] onAdFullScreenContentClosed");
        MobileAdsEventExecutor.ExecuteInUpdate(() => OnAdFullScreenContentClosed?.Invoke(adUnitId));
    }

    public void onCloseClick(string adUnitId)
    {
        Debug.Log($"===> [{_tag}] onCloseClick");
        MobileAdsEventExecutor.ExecuteInUpdate(() => OnCloseClick?.Invoke(adUnitId));
    }

    public void onMediaClick(string adUnitId)
    {
        Debug.Log($"===> [{_tag}] onMediaClick");
        MobileAdsEventExecutor.ExecuteInUpdate(() => OnMediaClick?.Invoke(adUnitId));
    }

    public void onAdClicked(string adUnitId)
    {
        Debug.Log($"===> [{_tag}] onAdClicked");
        MobileAdsEventExecutor.ExecuteInUpdate(() => OnAdClicked?.Invoke(adUnitId));
    }

    public void onAdImpressionRecorded(string adUnitId)
    {
        Debug.Log($"===> [{_tag}] onAdImpressionRecorded");
        MobileAdsEventExecutor.ExecuteInUpdate(() => OnAdImpressionRecorded?.Invoke(adUnitId));
    }

    public void onAdPaid(string adUnitId, long valueMicros, string currencyCode, int precisionType)
    {
        Debug.Log($"===> [{_tag}] onAdPaid: {valueMicros} {currencyCode}");
        MobileAdsEventExecutor.ExecuteInUpdate(() => OnAdPaid?.Invoke(adUnitId, valueMicros, currencyCode, precisionType));
    }
}
