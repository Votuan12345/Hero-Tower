using GoogleMobileAds.Api;
using System;
using UnityEngine;
using GSM.Analytics;
using GSM.Core;

/// <summary>
/// Lớp Base cho Native Ad kiểu collapsible (trượt từ đáy màn hình) — bọc <see cref="CollapsibleNativeAd"/>.
/// Đọc adUnitId + cấu hình enabled từ GSM Settings/Config, tracking GSM, tự retry khi load lỗi.
/// Khác <see cref="InterNativeAdBase"/>: KHÔNG có lớp phủ đen và không đổi <c>Time.timeScale</c>
/// (thư viện tự render UI + nút close + đếm ngược).
/// </summary>
public abstract class CollapsibleNativeAdBase : MonoBehaviour
{
    private string _adUnitId = "";
    private CollapsibleNativeAd collapsibleNativeAd;
    int retryAttempt;
    private bool _enabled = false;
    public bool IsEnable => _enabled;
    private Action _onAdClosed;
    private string _version = "1.0.0";

    #region Public events (đăng ký từ bên ngoài qua += / -=)
    public event Action<string> OnAdStartLoadEvent;
    public event Action<string> OnAdLoadedEvent;
    public event Action<string, string> OnAdFailedToLoadEvent;
    public event Action<string> OnAdClickedEvent;
    public event Action<string> OnAdFullScreenContentOpenedEvent;
    public event Action<string> OnAdFullScreenContentClosedEvent;
    public event Action<string, string> OnAdFullScreenContentFailedEvent;
    public event Action<string> OnAdImpressionRecordedEvent;
    public event Action<string, long, string, int> OnAdPaidEvent;
    #endregion

    /// <summary>Tên placement trong GSM Settings. Override nếu dự án dùng tên khác.</summary>
    protected virtual string PlacementName => "CollapsibleNativeAd";

    protected virtual void Awake()
    {
        Init();
        LoadAdUnitId();
    }

    protected virtual void Start()
    {
        GSMCore.Instance.SendSdkInfo("CollapsibleNativeAd", _version);
        StartCoroutine(WaitAndGetConfig());
    }

    private System.Collections.IEnumerator WaitAndGetConfig()
    {
        while (GSMCore.Instance == null || GSMCore.Instance.GetCurrentConfig() == null)
        {
            yield return null;
        }

        var currentConfig = GSMCore.Instance.GetCurrentConfig();
        if (currentConfig != null && !string.IsNullOrEmpty(currentConfig.data))
        {
            try
            {
                var configData = JsonUtility.FromJson<CollapsibleNativeAdConfigWrapper>(currentConfig.data);
                if (configData != null && configData.collapsibleNativeAd != null)
                {
                    _enabled = configData.collapsibleNativeAd.enabled;
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }
    }

    [Serializable]
    private class CollapsibleNativeAdConfigData
    {
        public bool enabled;
    }

    [Serializable]
    private class CollapsibleNativeAdConfigWrapper
    {
        public CollapsibleNativeAdConfigData collapsibleNativeAd;
    }

    private void Init()
    {
        collapsibleNativeAd = new CollapsibleNativeAd();
        collapsibleNativeAd.OnAdPaidEvent += OnAdPaid;
        collapsibleNativeAd.OnAdClickedEvent += OnAdClicked;
        collapsibleNativeAd.OnAdStartLoadEvent += OnAdStartLoad;
        collapsibleNativeAd.OnAdLoadedEvent += OnAdLoaded;
        collapsibleNativeAd.OnAdFailedToLoadEvent += OnAdFailedToLoad;
        collapsibleNativeAd.OnAdImpressionRecordedEvent += OnAdImpressionRecorded;
        collapsibleNativeAd.OnAdFullScreenContentOpenedEvent += OnAdFullScreenContentOpened;
        collapsibleNativeAd.OnAdFullScreenContentFailedEvent += OnAdFullScreenContentFailed;
        collapsibleNativeAd.OnAdFullScreenContentClosedEvent += OnAdFullScreenContentClosed;
    }

    private void LoadAdUnitId()
    {
        var gsmSettings = GSMInitialization.GsmSettings;
        if (gsmSettings != null)
        {
            var adUnitIdSetting = gsmSettings.GetAdmobAdUnit(PlacementName);
            if (adUnitIdSetting != null && adUnitIdSetting.adFormat == GSM.Models.Mediations.AdmobInfo.AdmobAdFormat.NativeAd)
            {
                _adUnitId = adUnitIdSetting.adUnitId;
            }
            else
            {
                Debug.LogError($"Not exist {PlacementName} Name in GSM Settings");
            }
        }
    }

    public string GetAdUnitId() { return _adUnitId; }

    public bool IsReady()
    {
        if (!_enabled) return false;
        if (collapsibleNativeAd != null)
        {
            return collapsibleNativeAd.IsReady();
        }
        return false;
    }

    public void LoadAd()
    {
        if (!string.IsNullOrEmpty(_adUnitId))
        {
            collapsibleNativeAd.LoadAd(_adUnitId);
        }
        else
        {
            Debug.LogError("CollapsibleNativeAd adUnitId is empty!");
        }
    }

    public void Show()
    {
        if (!_enabled) return;
        if (collapsibleNativeAd != null)
        {
            GSMAdTracking.OnAdShow(AdPlatform.GoogleMobileAds, AdType.native, _adUnitId);
            collapsibleNativeAd.ShowAd();
        }
    }

    public void Show(Action completed)
    {
        this._onAdClosed = completed;
        if (IsReady())
        {
            Show();
        }
        else
        {
            try
            {
                completed?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }
    }

    /// <summary>Ẩn tạm (không destroy) — show lại được.</summary>
    public void Hide()
    {
        if (collapsibleNativeAd != null)
        {
            collapsibleNativeAd.Hide();
        }
    }

    #region abstract method
    public abstract string GetTargetLevel();
    public abstract string GetGroup();
    public abstract string GetUserType();
    #endregion

    /// <summary>Bắn event ra ngoài an toàn — subscriber ném exception không làm hỏng luồng nội bộ.</summary>
    private void SafeInvoke(Action raise)
    {
        try
        {
            raise?.Invoke();
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
        }
    }

    #region Vitual method
    protected virtual void OnAdStartLoad(string adUnitId)
    {
        GSMAdTracking.LoadAd(AdPlatform.GoogleMobileAds, AdType.native, _adUnitId);
        SafeInvoke(() => OnAdStartLoadEvent?.Invoke(adUnitId));
    }

    protected virtual void OnAdLoaded(string adUnitId)
    {
        GSMAdTracking.OnAdLoaded(AdPlatform.GoogleMobileAds, AdType.native, _adUnitId);
        SafeInvoke(() => OnAdLoadedEvent?.Invoke(adUnitId));
    }

    protected virtual void OnAdFailedToLoad(string adUnitId, string error)
    {
        GSMAdTracking.OnAdLoadFailed(AdPlatform.GoogleMobileAds, AdType.native, _adUnitId);
        SafeInvoke(() => OnAdFailedToLoadEvent?.Invoke(adUnitId, error));
        retryAttempt++;
        double retryDelay = Math.Pow(2, Math.Min(6, retryAttempt));

        Invoke(nameof(LoadAd), (float)retryDelay);
    }

    protected virtual void OnAdFullScreenContentOpened(string adUnitId)
    {
        GSMAdTracking.OnAdShowSuccess(AdPlatform.GoogleMobileAds, AdType.native, _adUnitId);
        SafeInvoke(() => OnAdFullScreenContentOpenedEvent?.Invoke(adUnitId));
    }

    protected virtual void OnAdFullScreenContentClosed(string adUnitId)
    {
        GSMAdTracking.OnAdHidden(AdPlatform.GoogleMobileAds, AdType.native, _adUnitId);
        SafeInvoke(() => OnAdFullScreenContentClosedEvent?.Invoke(adUnitId));
        try
        {
            _onAdClosed?.Invoke();
            _onAdClosed = null;
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
        }
        Invoke(nameof(LoadAd), 1);
    }

    protected virtual void OnAdFullScreenContentFailed(string adUnitId, string error)
    {
        GSMAdTracking.OnAdShowFailed(AdPlatform.GoogleMobileAds, AdType.native, _adUnitId);
        SafeInvoke(() => OnAdFullScreenContentFailedEvent?.Invoke(adUnitId, error));
        try
        {
            _onAdClosed?.Invoke();
            _onAdClosed = null;
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
        }
        Invoke(nameof(LoadAd), 1);
    }

    protected virtual void OnAdClicked(string adUnitId)
    {
        GSMAdTracking.OnAdClick(AdPlatform.GoogleMobileAds, AdType.native, _adUnitId);
        SafeInvoke(() => OnAdClickedEvent?.Invoke(adUnitId));
    }

    protected virtual void OnAdImpressionRecorded(string adUnitId)
    {
        SafeInvoke(() => OnAdImpressionRecordedEvent?.Invoke(adUnitId));
    }

    protected virtual void OnAdPaid(string adUnitId, long valueMicros, string currencyCode, int precisionType)
    {
        AdValue adValue = new AdValue();
        adValue.Value = valueMicros;
        adValue.CurrencyCode = currencyCode;
        adValue.Precision = (AdValue.PrecisionType)precisionType;
        GSMAdTracking.OnAdRevenuePaid(AdPlatform.GoogleMobileAds, AdType.native, _adUnitId, (double)valueMicros / 1000000);
        AdmobNativeAdFullTracking.LogImpression(string.Empty, adValue, adUnitId, GetTargetLevel, GetGroup, GetUserType);
        SafeInvoke(() => OnAdPaidEvent?.Invoke(adUnitId, valueMicros, currencyCode, precisionType));
    }
    #endregion
}
