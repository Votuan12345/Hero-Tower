using GoogleMobileAds.Api;
using System;
using UnityEngine;
using TMPro;
using GSM.Analytics;
using GSM.Core;

/// <summary>
/// Lớp Base cho Native Ad full màn hình (kiểu Interstitial) — bọc <see cref="InterNativeAd"/>.
/// Đọc adUnitId + cấu hình enabled từ GSM Settings/Config, tracking GSM, tự retry khi load lỗi,
/// và hiển thị lớp phủ đen "Loading Ads..." + "Tap to close" giống NativeAdFull.
/// Kế thừa và override <see cref="GetTargetLevel"/> / <see cref="GetGroup"/> / <see cref="GetUserType"/>.
/// </summary>
public abstract class InterNativeAdBase : MonoBehaviour
{
    private string _adUnitId = "";
    private InterNativeAd interNativeAd;
    int retryAttempt;
    [SerializeField] protected GameObject _blackOverlay;
    [SerializeField] protected GameObject _tapToCloseTextObj;
    private Coroutine _showTapToCloseCoroutine;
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
    protected virtual string PlacementName => "InterNativeAd";

    protected virtual void Awake()
    {
        CreateBlackOverlay();
        Init();
        LoadAdUnitId();
    }

    protected virtual void Start()
    {
        GSMCore.Instance.SendSdkInfo("InterNativeAd", _version);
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
                var configData = JsonUtility.FromJson<InterNativeAdConfigWrapper>(currentConfig.data);
                if (configData != null && configData.interNativeAd != null)
                {
                    _enabled = configData.interNativeAd.enabled;
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }
    }

    [Serializable]
    private class InterNativeAdConfigData
    {
        public bool enabled;
    }

    [Serializable]
    private class InterNativeAdConfigWrapper
    {
        public InterNativeAdConfigData interNativeAd;
    }

    private void Init()
    {
        interNativeAd = new InterNativeAd();
        interNativeAd.OnAdPaidEvent += OnAdPaid;
        interNativeAd.OnAdClickedEvent += OnAdClicked;
        interNativeAd.OnAdStartLoadEvent += OnAdStartLoad;
        interNativeAd.OnAdLoadedEvent += OnAdLoaded;
        interNativeAd.OnAdFailedToLoadEvent += OnAdFailedToLoad;
        interNativeAd.OnAdImpressionRecordedEvent += OnAdImpressionRecorded;
        interNativeAd.OnAdFullScreenContentOpenedEvent += OnAdFullScreenContentOpened;
        interNativeAd.OnAdFullScreenContentFailedEvent += OnAdFullScreenContentFailed;
        interNativeAd.OnAdFullScreenContentClosedEvent += OnAdFullScreenContentClosed;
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
        if (interNativeAd != null)
        {
            return interNativeAd.IsReady();
        }
        return false;
    }

    public void LoadAd()
    {
        if (!string.IsNullOrEmpty(_adUnitId))
        {
            interNativeAd.LoadAd(_adUnitId);
        }
        else
        {
            Debug.LogError("InterNativeAd adUnitId is empty!");
        }
    }

    /// <summary>Chọn layout cho lần show kế tiếp (<see cref="NativeAdFullLayout.RANDOM"/> hoặc LAYOUT_1..6).</summary>
    public void SetLayout(NativeAdFullLayout layout)
    {
        if (interNativeAd != null)
        {
            interNativeAd.SetLayout(layout);
        }
    }

    public void Show()
    {
        if (!_enabled) return;
        if (interNativeAd != null)
        {
            GSMAdTracking.OnAdShow(AdPlatform.GoogleMobileAds, AdType.native, _adUnitId);
            Time.timeScale = 0;
            interNativeAd.ShowAd();
        }
    }

    public void Show(Action completed)
    {
        this._onAdClosed = completed;
        if (IsReady())
        {
            ShowBlackOverlay();
            StartCoroutine(WaitAndShowNativeAd());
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

    private System.Collections.IEnumerator WaitAndShowNativeAd()
    {
        yield return new WaitForEndOfFrame();
        Show();
    }

    private void CreateBlackOverlay()
    {
        if (_blackOverlay != null) return;

        _blackOverlay = new GameObject("InterNativeAdOverlay");
        _blackOverlay.transform.SetParent(this.transform);

        var canvas = _blackOverlay.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;

        var scaler = _blackOverlay.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(Screen.width, Screen.height);

        _blackOverlay.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        var image = _blackOverlay.AddComponent<UnityEngine.UI.Image>();
        image.color = Color.black;

        var rectTransform = image.GetComponent<RectTransform>();
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;

        var textObj = new GameObject("LoadingText");
        textObj.transform.SetParent(_blackOverlay.transform);

        var tmpText = textObj.AddComponent<TextMeshProUGUI>();
        var defaultFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (defaultFont != null)
        {
            tmpText.font = defaultFont;
        }
        tmpText.text = "Loading Ads...";
        tmpText.color = Color.white;
        tmpText.alignment = TextAlignmentOptions.Center;
        tmpText.enableAutoSizing = true;
        tmpText.fontSize = 48;
        tmpText.fontSizeMax = 48;
        tmpText.fontSizeMin = 18;

        var textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.1f, 0.4f);
        textRect.anchorMax = new Vector2(0.9f, 0.6f);
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        _tapToCloseTextObj = new GameObject("TapToCloseText");
        _tapToCloseTextObj.transform.SetParent(_blackOverlay.transform);

        var tapToCloseTmpText = _tapToCloseTextObj.AddComponent<TextMeshProUGUI>();
        if (defaultFont != null)
        {
            tapToCloseTmpText.font = defaultFont;
        }
        tapToCloseTmpText.text = "Tap to close.";
        tapToCloseTmpText.color = Color.white;
        tapToCloseTmpText.alignment = TextAlignmentOptions.Center;
        tapToCloseTmpText.enableAutoSizing = true;
        tapToCloseTmpText.fontSize = 48;
        tapToCloseTmpText.fontSizeMax = 48;
        tapToCloseTmpText.fontSizeMin = 18;

        var tapToCloseRect = _tapToCloseTextObj.GetComponent<RectTransform>();
        tapToCloseRect.anchorMin = new Vector2(0.1f, 0.2f);
        tapToCloseRect.anchorMax = new Vector2(0.9f, 0.4f);
        tapToCloseRect.offsetMin = Vector2.zero;
        tapToCloseRect.offsetMax = Vector2.zero;

        var tapToCloseButton = _blackOverlay.AddComponent<UnityEngine.UI.Button>();
        tapToCloseButton.onClick.AddListener(() =>
        {
            if (_tapToCloseTextObj != null && _tapToCloseTextObj.activeSelf)
            {
                Time.timeScale = 1;
                HideBlackOverlay();
                OnAdFullScreenContentClosed(GetAdUnitId());
            }
        });

        if (_tapToCloseTextObj != null) _tapToCloseTextObj.SetActive(false);
        _blackOverlay.SetActive(false);
    }

    public void ShowBlackOverlay()
    {
        if (!_enabled) return;
        if (_blackOverlay != null)
        {
            Debug.Log("Show BlackOverlay");
            _blackOverlay.SetActive(true);

            if (_tapToCloseTextObj != null)
            {
                _tapToCloseTextObj.SetActive(false);
                if (_showTapToCloseCoroutine != null)
                {
                    StopCoroutine(_showTapToCloseCoroutine);
                }
                _showTapToCloseCoroutine = StartCoroutine(ShowTapToCloseRoutine());
            }
        }
    }

    private System.Collections.IEnumerator ShowTapToCloseRoutine()
    {
        yield return new WaitForSecondsRealtime(2f);
        if (_tapToCloseTextObj != null)
        {
            _tapToCloseTextObj.SetActive(true);
        }
    }

    public void HideBlackOverlay()
    {
        if (_blackOverlay != null)
        {
            Debug.Log("Hide BlackOverlay");
            _blackOverlay.SetActive(false);

            if (_showTapToCloseCoroutine != null)
            {
                StopCoroutine(_showTapToCloseCoroutine);
                _showTapToCloseCoroutine = null;
            }
            if (_tapToCloseTextObj != null)
            {
                _tapToCloseTextObj.SetActive(false);
            }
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
        Time.timeScale = 1;
        HideBlackOverlay();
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
        Time.timeScale = 1;
        HideBlackOverlay();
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
