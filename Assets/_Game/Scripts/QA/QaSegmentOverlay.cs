#if QA_SEGMENT
using HeroTower.Level;
using UnityEngine;

// QA build only (Scripting Define Symbol QA_SEGMENT): force level set Normal / TapJoy and override ads config on device.
// Self-spawned, no scene / prefab setup. Release builds without the define contain none of this.
public class QaSegmentOverlay : MonoBehaviour
{
    private const float BaseHeight = 1280f;

    private bool _open;
    private Vector2 _scroll;

    private bool _qaAdsOn;
    private string _delay;
    private string _interval;
    private bool _interNative = AdsSegmentConfig.DefaultInterNativeEnabled;
    private bool _rewardEndCard = AdsSegmentConfig.DefaultRewardEndCardEnabled;
    private bool _removeAdsOfferV2 = AdsSegmentConfig.DefaultRemoveAdsOfferV2Enabled;
    private string _message = "";

    private bool _infoCollapsed;
    private bool _timelineExpanded;
    private Vector2 _timelineScroll;
    private GUIStyle _infoStyle;
    private GUIStyle _warnStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Spawn()
    {
        var go = new GameObject("[QA] Segment Overlay");
        DontDestroyOnLoad(go);
        go.AddComponent<QaSegmentOverlay>();
    }

    private void Awake()
    {
        var qa = AdsSegmentService.QaConfig;
        _qaAdsOn = qa != null;
        LoadFields(qa ?? AdsSegmentService.RemoteConfigValue);
    }

    private void OnGUI()
    {
        float scale = Screen.height / BaseHeight;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float width = Screen.width / scale;

        GUI.skin.label.fontSize = 18;
        GUI.skin.button.fontSize = 18;
        GUI.skin.toggle.fontSize = 18;
        GUI.skin.textField.fontSize = 18;

        if (GUI.Button(new Rect(8, 8, 70, 44), _open ? "X" : "QA"))
            _open = !_open;

        if (!_open)
        {
            DrawDebugInfo(width);
            return;
        }

        var area = new Rect(8, 58, Mathf.Min(520, width - 16), 760);
        GUI.Box(area, "");
        GUILayout.BeginArea(new Rect(area.x + 8, area.y + 8, area.width - 16, area.height - 16));
        _scroll = GUILayout.BeginScrollView(_scroll);

        DrawLevelSet();
        GUILayout.Space(16);
        DrawAdsConfig();

        if (!string.IsNullOrEmpty(_message))
        {
            GUILayout.Space(8);
            GUILayout.Label(_message);
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    // Always-on Debug Info (GD request): realtime RC / level set state + recent timeline.
    private void DrawDebugInfo(float width)
    {
        EnsureStyles();

        float boxWidth = Mathf.Min(560, width - 96);
        float x = width - boxWidth - 8;

        if (_infoCollapsed)
        {
            if (GUI.Button(new Rect(width - 130, 8, 122, 44), "Debug +"))
                _infoCollapsed = false;
            return;
        }

        float height = _timelineExpanded ? 900 : 470;
        var area = new Rect(x, 8, boxWidth, height);
        GUI.Box(area, "");
        GUI.Box(area, ""); // drawn twice: darker background for readability over gameplay
        GUILayout.BeginArea(new Rect(area.x + 6, area.y + 6, area.width - 12, area.height - 12));

        GUILayout.BeginHorizontal();
        GUILayout.Label("ADS DEBUG", _infoStyle);
        if (GUILayout.Button(_timelineExpanded ? "Thu" : "Timeline", GUILayout.Width(110), GUILayout.Height(36)))
            _timelineExpanded = !_timelineExpanded;
        if (GUILayout.Button("-", GUILayout.Width(50), GUILayout.Height(36)))
            _infoCollapsed = true;
        GUILayout.EndHorizontal();

        if (LevelSetService.QaOverride.HasValue || AdsSegmentService.QaConfig != null)
            GUILayout.Label("!! QA override đang BẬT → KHÔNG phải luồng thật", _warnStyle);

        GUILayout.Label($"RC: {QaSegmentDebugLog.RemoteFetchInfo ?? "(chưa fetch)"}  delay={AdsSegmentService.Current.StartDelaySec}s  interval={AdsSegmentService.Current.InterstitialIntervalSec}s", _infoStyle);
        GUILayout.Label($"Level Set: Current={LevelSetService.Active}  Remote={AdsSegmentService.RemoteLevelSet}", _infoStyle);

        GUILayout.Space(4);
        var entries = QaSegmentDebugLog.Entries;
        int start = _timelineExpanded ? 0 : Mathf.Max(0, entries.Count - 8);
        if (!_timelineExpanded)
            _timelineScroll.y = float.MaxValue; // compact view follows the latest entries
        _timelineScroll = GUILayout.BeginScrollView(_timelineScroll);
        for (int i = start; i < entries.Count; i++)
            GUILayout.Label(entries[i], _infoStyle);
        GUILayout.EndScrollView();

        GUILayout.EndArea();
    }

    private void EnsureStyles()
    {
        if (_infoStyle != null)
            return;

        _infoStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
        _infoStyle.normal.textColor = Color.white;
        _warnStyle = new GUIStyle(_infoStyle) { fontStyle = FontStyle.Bold };
        _warnStyle.normal.textColor = new Color(1f, 0.35f, 0.35f);
    }

    private void DrawLevelSet()
    {
        var qaOverride = LevelSetService.QaOverride;

        GUILayout.Label("== BỘ LEVEL ==");
        GUILayout.Label($"Đang dùng: {LevelSetService.Active}   |   Remote level_set: {AdsSegmentService.RemoteLevelSet}");
        GUILayout.Label($"Ép bộ: {(qaOverride?.ToString() ?? "Tự động (Remote)")}");

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Normal", GUILayout.Height(48)))
            SetLevelSet(LevelSet.Normal);
        if (GUILayout.Button("TapJoy", GUILayout.Height(48)))
            SetLevelSet(LevelSet.TapJoy);
        if (GUILayout.Button("Tự động", GUILayout.Height(48)))
            SetLevelSet(null);
        GUILayout.EndHorizontal();
    }

    private void SetLevelSet(LevelSet? set)
    {
        LevelSetService.SetQaOverride(set);
        _message = $"Bộ {(set?.ToString() ?? "Tự động")}: áp dụng ở lần load level kế tiếp (Restart / Next / Home → Play).";
    }

    private void DrawAdsConfig()
    {
        var current = AdsSegmentService.Current;

        GUILayout.Label("== CONFIG ADS ==");
        GUILayout.Label($"Đang hiệu lực ({(AdsSegmentService.QaConfig != null ? "QA" : "Remote Config")}):");
        GUILayout.Label($"delay={current.StartDelaySec}s interval={current.InterstitialIntervalSec}s interNative={(current.InterNativeEnabled ? "ON" : "OFF")} rewardEndCard={(current.RewardEndCardEnabled ? "ON" : "OFF")} removeAdsV2={(current.RemoveAdsOfferV2Enabled ? "ON" : "OFF")}");

        GUILayout.Space(8);
        _qaAdsOn = GUILayout.Toggle(_qaAdsOn, " Dùng config QA (thắng Remote Config)");

        GUI.enabled = _qaAdsOn;

        GUILayout.BeginHorizontal();
        GUILayout.Label("delay (s)", GUILayout.Width(150));
        _delay = GUILayout.TextField(_delay, GUILayout.Height(36));
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label("interval (s)", GUILayout.Width(150));
        _interval = GUILayout.TextField(_interval, GUILayout.Height(36));
        GUILayout.EndHorizontal();

        _interNative = GUILayout.Toggle(_interNative, " Inter Native (fallback + EndCard)");
        _rewardEndCard = GUILayout.Toggle(_rewardEndCard, " EndCard Reward");
        _removeAdsOfferV2 = GUILayout.Toggle(_removeAdsOfferV2, " Popup Remove Ads kịch bản mới");

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Mặc định", GUILayout.Height(44)))
            LoadFields(AdsSegmentConfig.CreateDefault());
        GUILayout.EndHorizontal();
        GUI.enabled = true;

        if (GUILayout.Button("Apply", GUILayout.Height(52)))
            ApplyAds();
    }

    private void ApplyAds()
    {
        if (!_qaAdsOn)
        {
            AdsSegmentService.SetQaConfig(null);
            LoadFields(AdsSegmentService.RemoteConfigValue);
            _message = "Đã tắt config QA, dùng lại Remote Config.";
            return;
        }

        if (!int.TryParse(_delay, out int delay) || delay < 0 ||
            !int.TryParse(_interval, out int interval) || interval < 1)
        {
            _message = "delay phải >= 0, interval phải >= 1.";
            return;
        }

        AdsSegmentService.SetQaConfig(new AdsSegmentConfig
        {
            StartDelaySec = delay,
            InterstitialIntervalSec = interval,
            InterNativeEnabled = _interNative,
            RewardEndCardEnabled = _rewardEndCard,
            RemoveAdsOfferV2Enabled = _removeAdsOfferV2,
        });
        _message = "Đã áp config QA.";
    }

    private void LoadFields(AdsSegmentConfig config)
    {
        _delay = config.StartDelaySec.ToString();
        _interval = config.InterstitialIntervalSec.ToString();
        _interNative = config.InterNativeEnabled;
        _rewardEndCard = config.RewardEndCardEnabled;
        _removeAdsOfferV2 = config.RemoveAdsOfferV2Enabled;
    }
}
#endif
