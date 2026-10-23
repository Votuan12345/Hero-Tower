using GoogleMobileAds.Api;
using System;
using UnityEngine;
using GSM.Analytics;
using GSM.Core;

/// <summary>
/// Lớp Base cho Native Ad kiểu banner (dính đáy/đỉnh, tự refresh) — bọc <see cref="BannerNativeAd"/>.
/// Đọc adUnitId + cấu hình enabled từ GSM Settings/Config, tracking GSM, tự retry khi load lỗi.
/// Khác Inter/Collapsible: banner tồn tại lâu dài (không "show 1 lần rồi đóng"), có
/// <see cref="Show"/>/<see cref="Hide"/> và tự refresh nội dung theo chu kỳ.
/// </summary>
public abstract class BannerNativeAdBase : MonoBehaviour
{
    private string _adUnitId = "";
    private BannerNativeAd bannerNativeAd;
    int retryAttempt;
    private bool _enabled = true;
    public bool IsEnable => _enabled;
    private string _version = "1.0.0";

    [Header("Banner options")]
    [SerializeField] protected bool _alignBottom = true;
    [SerializeField] protected bool _autoRefresh = true;
    [SerializeField] protected int _refreshSeconds = 10;
    [Tooltip("Tự động Show ngay khi ad load xong lần đầu.")]
    [SerializeField] protected bool _autoShowOnLoaded = false;
    [Tooltip("Số lần load fail LIÊN TIẾP tối đa. Vượt ngưỡng: dừng load và tắt auto-refresh.")]
    [SerializeField] protected int _maxConsecutiveFails = 15;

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
    protected virtual string PlacementName => "BannerNativeAd";

    protected virtual void Awake()
    {
        Init();
        LoadAdUnitId();
    }

    protected virtual void Start()
    {
        GSMCore.Instance.SendSdkInfo("BannerNativeAd", _version);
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
                var configData = JsonUtility.FromJson<BannerNativeAdConfigWrapper>(currentConfig.data);
                if (configData != null && configData.bannerNativeAd != null)
                {
                    _enabled = configData.bannerNativeAd.enabled;
                    _refreshSeconds = configData.bannerNativeAd.refreshSeconds;
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }
    }

    [Serializable]
    private class BannerNativeAdConfigData
    {
        public bool enabled;
        public int refreshSeconds = 10;
    }

    [Serializable]
    private class BannerNativeAdConfigWrapper
    {
        public BannerNativeAdConfigData bannerNativeAd;
    }

    private void Init()
    {
        bannerNativeAd = new BannerNativeAd();
        bannerNativeAd.OnAdPaidEvent += OnAdPaid;
        bannerNativeAd.OnAdClickedEvent += OnAdClicked;
        bannerNativeAd.OnAdStartLoadEvent += OnAdStartLoad;
        bannerNativeAd.OnAdLoadedEvent += OnAdLoaded;
        bannerNativeAd.OnAdFailedToLoadEvent += OnAdFailedToLoad;
        bannerNativeAd.OnAdImpressionRecordedEvent += OnAdImpressionRecorded;
        bannerNativeAd.OnAdFullScreenContentOpenedEvent += OnAdFullScreenContentOpened;
        bannerNativeAd.OnAdFullScreenContentFailedEvent += OnAdFullScreenContentFailed;
        bannerNativeAd.OnAdFullScreenContentClosedEvent += OnAdFullScreenContentClosed;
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
        if (bannerNativeAd != null)
        {
            return bannerNativeAd.IsReady();
        }
        return false;
    }

    public void LoadAd()
    {
        if (string.IsNullOrEmpty(_adUnitId))
        {
            Debug.LogError("BannerNativeAd adUnitId is empty!");
            return;
        }
        Debug.Log($"{PlacementName}: LoadAd");
        bannerNativeAd.SetAlignBottom(_alignBottom);
        bannerNativeAd.SetRefreshSeconds(_refreshSeconds);
        bannerNativeAd.SetAutoRefresh(_autoRefresh);

        bannerNativeAd.LoadAd(_adUnitId);
    }

    public void Show()
    {
        Debug.Log($"{PlacementName}: Show");
        if (!_enabled) return;
        if (bannerNativeAd != null)
        {
            GSMAdTracking.OnAdShow(AdPlatform.GoogleMobileAds, AdType.native, _adUnitId);
            bannerNativeAd.ShowAd();
        }
    }

    /// <summary>Ẩn tạm (gỡ view, dừng hiệu ứng) — không destroy, show lại được ngay.</summary>
    public void Hide()
    {
        Debug.Log($"{PlacementName}: Hide");
        if (bannerNativeAd != null)
        {
            bannerNativeAd.Hide();
        }
    }

    /// <summary>Hủy banner. Muốn dùng lại phải <see cref="LoadAd"/>.</summary>
    public void Destroy()
    {
        Debug.Log($"{PlacementName}: Destroy");
        if (bannerNativeAd != null)
        {
            bannerNativeAd.Destroy();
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
        retryAttempt = 0;
        if (_autoShowOnLoaded)
        {
            Show();
        }
    }

    protected virtual void OnAdFailedToLoad(string adUnitId, string error)
    {
        GSMAdTracking.OnAdLoadFailed(AdPlatform.GoogleMobileAds, AdType.native, _adUnitId);
        SafeInvoke(() => OnAdFailedToLoadEvent?.Invoke(adUnitId, error));
        retryAttempt++;

        // Fail liên tiếp quá ngưỡng: dừng hẳn — hủy retry đang chờ + tắt auto-refresh.
        // Muốn chạy lại phải gọi LoadAd() thủ công. Reset khi OnAdLoaded thành công.
        if (retryAttempt >= _maxConsecutiveFails)
        {
            Debug.LogWarning($"{PlacementName}: {retryAttempt} consecutive load fails, stop loading & disable auto-refresh.");
            CancelInvoke(nameof(LoadAd));
            bannerNativeAd.SetAutoRefresh(false);
            return;
        }

        // Nếu bật auto-refresh: native tự lo load lại theo chu kỳ → C# KHÔNG retry để tránh trùng.
        // Chỉ retry phía C# khi auto-refresh tắt.
        if (_autoRefresh) return;

        double retryDelay = Math.Pow(2, Math.Min(6, retryAttempt));
        Invoke(nameof(LoadAd), (float)retryDelay);
    }

    protected virtual void OnAdClicked(string adUnitId)
    {
        GSMAdTracking.OnAdClick(AdPlatform.GoogleMobileAds, AdType.native, _adUnitId);
        SafeInvoke(() => OnAdClickedEvent?.Invoke(adUnitId));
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
    }

    protected virtual void OnAdFullScreenContentFailed(string adUnitId, string error)
    {
        GSMAdTracking.OnAdShowFailed(AdPlatform.GoogleMobileAds, AdType.native, _adUnitId);
        SafeInvoke(() => OnAdFullScreenContentFailedEvent?.Invoke(adUnitId, error));
        Invoke(nameof(LoadAd), 1);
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
        AdmobNativeAdFullTracking.LogImpression(bannerNativeAd.GetAdSourceName(), adValue, adUnitId, GetTargetLevel, GetGroup, GetUserType);
        SafeInvoke(() => OnAdPaidEvent?.Invoke(adUnitId, valueMicros, currencyCode, precisionType));
    }

    #endregion
}
