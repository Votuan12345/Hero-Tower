using System;
using GoogleMobileAds.Api;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Demo tự dựng UI để thử 3 loại Native Ad qua các class cầu nối
/// (<see cref="InterNativeAd"/> / <see cref="CollapsibleNativeAd"/> / <see cref="BannerNativeAd"/>).
///
/// Giao diện:
///  - Label "Mode:" + 3 nút: Full / Collaps / Banner (chọn mode nào thì nút đó bị disable).
///  - 2 nút: Load Video Ad / Load Image Ad → dùng đúng class của mode đang chọn để load.
///  - Load thành công → hiện nút Show. Bấm Show → gọi ShowAd() của mode tương ứng.
///
/// Chỉ cần gắn script này vào 1 GameObject rỗng trong scene và bấm Play (trên thiết bị Android).
/// </summary>
public class NativeAdSampleController : MonoBehaviour
{
    private enum AdMode { Full, Collapsible, Banner }

    // Ad Unit test công khai của Google (Native Advanced).
    private const string VIDEO_AD_UNIT = "ca-app-pub-3940256099942544/1044960115";
    private const string IMAGE_AD_UNIT = "ca-app-pub-3940256099942544/2247696110";

    // Các class cầu nối tương ứng từng mode.
    private InterNativeAd _inter;
    private CollapsibleNativeAd _collapsible;
    private BannerNativeAd _banner;

    private AdMode _currentMode = AdMode.Full;

    // UI
    private TMP_FontAsset _font;
    private TMP_Text _txtStatus;
    private Button _btnFull, _btnCollaps, _btnBanner;
    private Button _btnShow;

    // Hàng chọn Layout cho Full (chỉ hiện khi mode = Full).
    private GameObject _layoutRow;
    private NativeAdFullLayout _selectedFullLayout = NativeAdFullLayout.RANDOM;
    private readonly System.Collections.Generic.Dictionary<NativeAdFullLayout, Button> _layoutButtons
        = new System.Collections.Generic.Dictionary<NativeAdFullLayout, Button>();

    private void Start()
    {
        EnsureEventSystem();
        _font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

        InitBridges();
        RequestDeviceTest();
        NativeAdBridge.InitializeSdk();

        BuildUI();
        SelectMode(AdMode.Full);      // trạng thái mặc định
        SetStatus("Sẵn sàng. Chọn Mode rồi Load.");
    }

    // ---------------------------------------------------------------- Bridges

    private void InitBridges()
    {
        _inter = new InterNativeAd();
        _inter.OnAdStartLoadEvent += id => OnStartLoad(AdMode.Full, id);
        _inter.OnAdLoadedEvent += id => OnLoaded(AdMode.Full, id);
        _inter.OnAdFailedToLoadEvent += (id, e) => OnLoadFailed(AdMode.Full, e);
        _inter.OnAdFullScreenContentClosedEvent += id => OnClosed(AdMode.Full);

        _collapsible = new CollapsibleNativeAd();
        _collapsible.OnAdStartLoadEvent += id => OnStartLoad(AdMode.Collapsible, id);
        _collapsible.OnAdLoadedEvent += id => OnLoaded(AdMode.Collapsible, id);
        _collapsible.OnAdFailedToLoadEvent += (id, e) => OnLoadFailed(AdMode.Collapsible, e);
        _collapsible.OnAdFullScreenContentClosedEvent += id => OnClosed(AdMode.Collapsible);

        _banner = new BannerNativeAd();
        _banner.SetRefreshSeconds(10);
        _banner.OnAdStartLoadEvent += id => OnStartLoad(AdMode.Banner, id);
        _banner.OnAdLoadedEvent += id => OnLoaded(AdMode.Banner, id);
        _banner.OnAdFailedToLoadEvent += (id, e) => OnLoadFailed(AdMode.Banner, e);
    }

    private void RequestDeviceTest()
    {
        try
        {
            var config = new RequestConfiguration
            {
                TestDeviceIds = new System.Collections.Generic.List<string> { SystemInfo.deviceUniqueIdentifier }
            };
            MobileAds.SetRequestConfiguration(config);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
        }
    }

    // ---------------------------------------------------------------- Actions

    private void SelectMode(AdMode mode)
    {
        _currentMode = mode;

        // Mode đang chọn thì disable, các mode khác enable lại.
        _btnFull.interactable = mode != AdMode.Full;
        _btnCollaps.interactable = mode != AdMode.Collapsible;
        _btnBanner.interactable = mode != AdMode.Banner;

        // Chỉ Full mới có nhiều layout để chọn.
        if (_layoutRow != null) _layoutRow.SetActive(mode == AdMode.Full);

        HideShowButton();
        SetStatus($"Mode: {mode}. Bấm Load Video/Image.");
    }

    private void AddLayoutButton(Transform parent, string label, NativeAdFullLayout layout)
    {
        var btn = CreateButton(parent, "BtnLayout_" + label, label,
            new Color(0.35f, 0.35f, 0.55f), () => SelectLayout(layout));
        _layoutButtons[layout] = btn;
    }

    private void SelectLayout(NativeAdFullLayout layout)
    {
        _selectedFullLayout = layout;
        _inter.SetLayout(layout);
        UpdateLayoutButtons();
        SetStatus($"Layout: {layout}. Bấm Show để xem.");
    }

    /// <summary>Layout đang chọn thì disable (làm dấu), còn lại enable.</summary>
    private void UpdateLayoutButtons()
    {
        foreach (var kv in _layoutButtons)
            kv.Value.interactable = kv.Key != _selectedFullLayout;
    }

    private void LoadCurrent(string adUnitId, string kind)
    {
        HideShowButton();
        SetStatus($"Đang load {kind} ({_currentMode})...");

        switch (_currentMode)
        {
            case AdMode.Full: _inter.LoadAd(adUnitId); break;
            case AdMode.Collapsible: _collapsible.LoadAd(adUnitId); break;
            case AdMode.Banner: _banner.LoadAd(adUnitId); break;
        }
    }

    private void ShowCurrent()
    {
        SetStatus($"Show ({_currentMode})");
        switch (_currentMode)
        {
            case AdMode.Full:
                _inter.SetLayout(_selectedFullLayout);   // áp layout đang chọn cho lần show này
                _inter.ShowAd();
                break;
            case AdMode.Collapsible: _collapsible.ShowAd(); break;
            case AdMode.Banner: _banner.ShowAd(); break;
        }
    }

    // ---------------------------------------------------------------- Callbacks

    private void OnStartLoad(AdMode mode, string adUnitId)
    {
        if (mode != _currentMode) return;   // bỏ qua nếu người dùng đã chuyển mode
        SetStatus($"Đang load ({mode})...");
    }

    private void OnLoaded(AdMode mode, string adUnitId)
    {
        if (mode != _currentMode) return;   // bỏ qua nếu người dùng đã chuyển mode
        SetStatus($"Đã load xong ({mode}). Bấm Show để hiển thị.");
        ShowShowButton();
    }

    private void OnLoadFailed(AdMode mode, string error)
    {
        if (mode != _currentMode) return;
        SetStatus($"Load thất bại ({mode}): {error}");
    }

    private void OnClosed(AdMode mode)
    {
        if (mode != _currentMode) return;
        HideShowButton();
        SetStatus($"Ad đã đóng ({mode}). Load lại để hiển thị tiếp.");
    }

    // ---------------------------------------------------------------- UI helpers

    private void ShowShowButton() { if (_btnShow != null) _btnShow.gameObject.SetActive(true); }
    private void HideShowButton() { if (_btnShow != null) _btnShow.gameObject.SetActive(false); }

    private void SetStatus(string message)
    {
        if (_txtStatus != null) _txtStatus.text = message;
        Debug.Log("[NativeAdSample] " + message);
    }

    // ---------------------------------------------------------------- UI build

    private void BuildUI()
    {
        // Canvas
        var canvasGo = new GameObject("NativeAdSampleCanvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // Panel gốc: neo trên cùng, xếp dọc.
        var panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(canvasGo.transform, false);
        var panelRect = (RectTransform)panel.transform;
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.anchoredPosition = new Vector2(0f, -60f);
        panelRect.sizeDelta = new Vector2(-60f, 0f);

        var vlg = panel.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 24;
        vlg.padding = new RectOffset(20, 20, 20, 20);
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        var fitter = panel.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Status
        _txtStatus = CreateText(panel.transform, "Status", "Status", 34, TextAlignmentOptions.Left);
        SetLayoutHeight(_txtStatus.gameObject, 90);

        // Hàng Mode: label + 3 nút
        var modeRow = CreateRow(panel.transform, "ModeRow");
        var lblMode = CreateText(modeRow.transform, "LabelMode", "Mode:", 36, TextAlignmentOptions.Left);
        SetLayoutWidth(lblMode.gameObject, 150, flexible: 0);
        _btnFull = CreateButton(modeRow.transform, "BtnFull", "Full", new Color(0.20f, 0.45f, 0.85f), () => SelectMode(AdMode.Full));
        _btnCollaps = CreateButton(modeRow.transform, "BtnCollaps", "Collaps", new Color(0.20f, 0.45f, 0.85f), () => SelectMode(AdMode.Collapsible));
        _btnBanner = CreateButton(modeRow.transform, "BtnBanner", "Banner", new Color(0.20f, 0.45f, 0.85f), () => SelectMode(AdMode.Banner));

        // Hàng Layout: label + Rnd + 1..6 (chỉ dùng cho Full)
        _layoutRow = CreateRow(panel.transform, "LayoutRow");
        var lblLayout = CreateText(_layoutRow.transform, "LabelLayout", "Layout:", 36, TextAlignmentOptions.Left);
        SetLayoutWidth(lblLayout.gameObject, 150, flexible: 0);
        AddLayoutButton(_layoutRow.transform, "Rnd", NativeAdFullLayout.RANDOM);
        AddLayoutButton(_layoutRow.transform, "1", NativeAdFullLayout.LAYOUT_1);
        AddLayoutButton(_layoutRow.transform, "2", NativeAdFullLayout.LAYOUT_2);
        AddLayoutButton(_layoutRow.transform, "3", NativeAdFullLayout.LAYOUT_3);
        AddLayoutButton(_layoutRow.transform, "4", NativeAdFullLayout.LAYOUT_4);
        AddLayoutButton(_layoutRow.transform, "5", NativeAdFullLayout.LAYOUT_5);
        AddLayoutButton(_layoutRow.transform, "6", NativeAdFullLayout.LAYOUT_6);
        UpdateLayoutButtons();

        // Hàng Load
        var loadRow = CreateRow(panel.transform, "LoadRow");
        CreateButton(loadRow.transform, "BtnLoadVideo", "Load Video Ad", new Color(0.85f, 0.5f, 0.15f), () => LoadCurrent(VIDEO_AD_UNIT, "Video"));
        CreateButton(loadRow.transform, "BtnLoadImage", "Load Image Ad", new Color(0.85f, 0.5f, 0.15f), () => LoadCurrent(IMAGE_AD_UNIT, "Image"));

        // Nút Show (ẩn ban đầu)
        _btnShow = CreateButton(panel.transform, "BtnShow", "Show", new Color(0.15f, 0.65f, 0.30f), ShowCurrent);
        SetLayoutHeight(_btnShow.gameObject, 120);
        _btnShow.gameObject.SetActive(false);
    }

    private GameObject CreateRow(Transform parent, string name)
    {
        var row = new GameObject(name, typeof(RectTransform));
        row.transform.SetParent(parent, false);
        var hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 16;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        SetLayoutHeight(row, 110);
        return row;
    }

    private Button CreateButton(Transform parent, string name, string label, Color color, Action onClick)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var img = go.AddComponent<Image>();
        img.color = color;

        var btn = go.AddComponent<Button>();
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.9f, 0.9f, 0.9f);
        colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
        colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
        btn.colors = colors;
        btn.targetGraphic = img;
        if (onClick != null) btn.onClick.AddListener(() => onClick());

        var txt = CreateText(go.transform, "Text", label, 32, TextAlignmentOptions.Center);
        var txtRect = (RectTransform)txt.transform;
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = Vector2.zero;
        txtRect.offsetMax = Vector2.zero;

        SetLayoutHeight(go, 110);
        return btn;
    }

    private TMP_Text CreateText(Transform parent, string name, string content, float fontSize, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (_font != null) tmp.font = _font;
        tmp.text = content;
        tmp.color = Color.white;
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        tmp.enableWordWrapping = true;
        return tmp;
    }

    private static void SetLayoutHeight(GameObject go, float height)
    {
        var le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        le.minHeight = height;
        le.preferredHeight = height;
    }

    private static void SetLayoutWidth(GameObject go, float width, float flexible)
    {
        var le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        le.minWidth = width;
        le.preferredWidth = width;
        le.flexibleWidth = flexible;
    }

    private static void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }
}
