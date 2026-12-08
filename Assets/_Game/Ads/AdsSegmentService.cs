using System;
using System.Threading.Tasks;
using Firebase.RemoteConfig;
using HeroTower.Level;
using UnityEngine;

// Remote Config chung cho mọi user: thời gian Inter + bộ level (level_set). Không còn chia user theo campaign.
public static class AdsSegmentService
{
    private const string ConfigPrefsKey = "AdsSegment_Config";

    private static AdsSegmentConfig _current;
    private static bool _firebaseReady;
    private static bool _fetchInProgress;

    public static event Action ConfigChanged;

#if QA_SEGMENT
    private const string QaConfigPrefsKey = "AdsSegment_QaConfig";
    private static AdsSegmentConfig _qaConfig;
    private static bool _qaConfigLoaded;
#endif

    // Thời gian Inter đang hiệu lực (QA build: cấu hình QA nếu có).
    public static AdsSegmentConfig Current
    {
        get
        {
#if QA_SEGMENT
            var qa = QaConfig;
            if (qa != null)
                return qa;
#endif
            return RemoteCurrent;
        }
    }

    private static AdsSegmentConfig RemoteCurrent =>
        _current ??= AdsSegmentConfig.FromJson(PlayerPrefs.GetString(ConfigPrefsKey, null));

    // Bộ level luôn theo giá trị Remote thật; QA đổi bộ level qua LevelSetService.QaOverride.
    public static LevelSet RemoteLevelSet => LevelSetSelector.Parse(RemoteCurrent.LevelSet);

    public static bool IsFirebaseReady => _firebaseReady;
    public static bool IsFetchInProgress => _fetchInProgress;

    public static async Task FetchAndActivateAsync()
    {
        _firebaseReady = true;
        _fetchInProgress = true;

        try
        {
            var rc = FirebaseRemoteConfig.DefaultInstance;
            var defaults = AdsSegmentConfig.CreateDefault().ToRemoteDefaults();
            await rc.SetDefaultsAsync(defaults);

#if QA_SEGMENT
            QaSegmentDebugLog.Log("RC fetch start");
#endif
            await rc.FetchAsync(TimeSpan.Zero);
            await rc.ActivateAsync();
#if QA_SEGMENT
            QaSegmentDebugLog.RemoteFetchInfo = $"status={rc.Info.LastFetchStatus}";
            QaSegmentDebugLog.Log($"RC done: {QaSegmentDebugLog.RemoteFetchInfo}");
#endif
            ApplyFromRemoteConfig();
        }
#if QA_SEGMENT
        catch (Exception e)
        {
            QaSegmentDebugLog.Log($"RC fetch EXCEPTION: {e.Message}");
            throw;
        }
#endif
        finally
        {
            _fetchInProgress = false;
        }
    }

#if QA_SEGMENT
    public static AdsSegmentConfig QaConfig
    {
        get
        {
            if (!_qaConfigLoaded)
            {
                _qaConfigLoaded = true;
                string json = PlayerPrefs.GetString(QaConfigPrefsKey, "");
                _qaConfig = string.IsNullOrWhiteSpace(json) ? null : AdsSegmentConfig.FromJson(json);
            }
            return _qaConfig;
        }
    }

    public static AdsSegmentConfig RemoteConfigValue => RemoteCurrent;

    public static void SetQaConfig(AdsSegmentConfig config)
    {
        _qaConfigLoaded = true;
        _qaConfig = config;

        if (config != null)
            PlayerPrefs.SetString(QaConfigPrefsKey, config.ToJson());
        else
            PlayerPrefs.DeleteKey(QaConfigPrefsKey);
        PlayerPrefs.Save();

        Debug.Log($"[AdsSegment] QA config: {(config != null ? config.ToJson() : "off (Remote Config)")}");
        ConfigChanged?.Invoke();
    }
#endif

#if UNITY_EDITOR
    public static void EditorOverrideConfig(AdsSegmentConfig config)
    {
        _current = config ?? AdsSegmentConfig.CreateDefault();
        ConfigChanged?.Invoke();
    }

    public static void EditorReloadSaved()
    {
        _current = null;
    }

    public static void EditorClearSaved()
    {
        PlayerPrefs.DeleteKey(ConfigPrefsKey);
        PlayerPrefs.Save();
        _current = null;
        ConfigChanged?.Invoke();
    }
#endif

    private static void ApplyFromRemoteConfig()
    {
        var rc = FirebaseRemoteConfig.DefaultInstance;
        var config = AdsSegmentConfig.Parse(key => rc.GetValue(key).StringValue);
        string json = config.ToJson();

        Debug.Log($"[AdsSegment] Config: {json}");
#if QA_SEGMENT
        QaSegmentDebugLog.Log($"RC level_set={config.LevelSet}, delay={config.StartDelaySec}s, interval={config.InterstitialIntervalSec}s, interNative={config.InterNativeEnabled}, rewardEndCard={config.RewardEndCardEnabled}, endCardEvery inter={config.InterEndCardInterval} reward={config.RewardEndCardInterval}");
#endif

        if (json == RemoteCurrent.ToJson())
            return;

        _current = config;
        PlayerPrefs.SetString(ConfigPrefsKey, json);
        PlayerPrefs.Save();
#if QA_SEGMENT
        if (QaConfig != null)
            return;
#endif
        ConfigChanged?.Invoke();
    }
}
