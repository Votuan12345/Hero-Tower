using System;
using HeroTower.Level;
using System.Collections.Generic;
using System.Threading.Tasks;
using AppsFlyerSDK;
using Firebase.Analytics;
using Firebase.RemoteConfig;
using UnityEngine;

public static class AdsSegmentService
{
    public const string CampaignProperty = "Campaign_Name";
    public const int MaxUserPropertyLength = 36;

    private const string CampaignPrefsKey = "AdsSegment_Campaign";
    private const string ConfigPrefsKey = "AdsSegment_Config";
    private const string NonOrganicStatus = "Non-organic";

    private static readonly HashSet<string> InvalidCampaigns =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "none", "organic", "unknown", "null" };

    public enum CampaignAction
    {
        Ignore,
        SaveOnly,
        SaveSetAndRefetch,
        SaveSetAndMarkRefetch,
    }

    private static AdsSegmentConfig _current;
    private static bool _firebaseReady;
    private static bool _fetchInProgress;
    private static bool _refetchPending;

    public static event Action ConfigChanged;

#if QA_SEGMENT
    private const string QaConfigPrefsKey = "AdsSegment_QaConfig";
    private static AdsSegmentConfig _qaConfig;
    private static bool _qaConfigLoaded;
#endif

    // Effective config (QA build: the QA override wins over Remote Config).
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

    // Last config from Remote Config (saved for second-0 use).
    private static AdsSegmentConfig RemoteCurrent =>
        _current ??= AdsSegmentConfig.FromJson(PlayerPrefs.GetString(ConfigPrefsKey, null));

    public static string SavedCampaign => PlayerPrefs.GetString(CampaignPrefsKey, "");

    public static bool CanShowAppOpen => Current.AllowsAppOpen;
    public static bool CanShowBanner => Current.AllowsBanner;
    public static bool CanShowInter => Current.AllowsInter;
    public static bool CanShowRewarded => Current.AllowsRewarded;
    public static bool IsBackupInterEnabled => Current.BackupInterEnabled;

    public static bool IsFirebaseReady => _firebaseReady;
    public static bool IsFetchInProgress => _fetchInProgress;
    public static bool IsRefetchPending => _refetchPending;

    public static async Task FetchAndActivateAsync()
    {
        _firebaseReady = true;
        _fetchInProgress = true;

        try
        {
            var rc = FirebaseRemoteConfig.DefaultInstance;
            var defaults = AdsSegmentConfig.CreateDefault().ToRemoteDefaults();
            await rc.SetDefaultsAsync(defaults);

            string campaign = SavedCampaign;
            if (!string.IsNullOrEmpty(campaign))
            {
                FirebaseAnalytics.SetUserProperty(CampaignProperty, ToUserPropertyValue(campaign));
#if QA_SEGMENT
                QaSegmentDebugLog.FirebaseCampaignName = ToUserPropertyValue(campaign);
                QaSegmentDebugLog.Log($"Firebase set Campaign_Name={ToUserPropertyValue(campaign)} (saved, before fetch)");
#endif
            }

#if QA_SEGMENT
            QaSegmentDebugLog.Log($"RC fetch start (Campaign_Name={(!string.IsNullOrEmpty(campaign) ? ToUserPropertyValue(campaign) : "not set")})");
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

            if (_refetchPending)
            {
                _refetchPending = false;
                RefetchAsync();
            }
        }
    }

    public static void OnConversionData(string json)
    {
        bool refetch = HandleConversionData(json, out bool payloadValid);

        // [LevelSet] Level set locks here from the campaign (no RC); the refetch below is for ads config only.
        // A malformed payload is a failure (stay unresolved), not organic.
        if (payloadValid)
            LevelSetService.NotifyAttributionSuccess(SavedCampaign);
        else
            LevelSetService.NotifyAttributionFailed();

        if (refetch)
            RefetchAsync();
    }

    // Returns true when a refetch should start now.
    private static bool HandleConversionData(string json, out bool payloadValid)
    {
        payloadValid = false;
        Dictionary<string, object> data;
        try
        {
            data = AppsFlyer.CallbackStringToDictionary(json);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[AdsSegment] Invalid conversion data: {e.Message}");
#if QA_SEGMENT
            QaSegmentDebugLog.AfCallback = "INVALID payload";
            QaSegmentDebugLog.Log($"AF callback INVALID: {e.Message}");
#endif
            return false;
        }

        if (data == null || data.Count == 0)
        {
            Debug.LogWarning("[AdsSegment] Empty conversion data");
#if QA_SEGMENT
            QaSegmentDebugLog.AfCallback = "EMPTY payload";
            QaSegmentDebugLog.Log("AF callback EMPTY payload");
#endif
            return false;
        }

        payloadValid = true;
#if QA_SEGMENT
        QaSegmentDebugLog.AfCallback = QaSegmentDebugLog.DescribeConversion(data);
        QaSegmentDebugLog.Log($"AF callback: {QaSegmentDebugLog.AfCallback}");
#endif

        if (!TryExtractCampaign(data, out string campaign))
        {
#if QA_SEGMENT
            QaSegmentDebugLog.Log("No valid campaign (organic / empty) → Campaign_Name not set");
#endif
            return false;
        }

        var action = DecideCampaignAction(SavedCampaign, campaign, _firebaseReady, _fetchInProgress);
#if QA_SEGMENT
        QaSegmentDebugLog.Log($"Campaign action: {action}");
#endif
        if (action == CampaignAction.Ignore)
            return false;

        PlayerPrefs.SetString(CampaignPrefsKey, campaign);
        PlayerPrefs.Save();
        Debug.Log($"[AdsSegment] Campaign saved: {campaign} ({action})");

        if (action == CampaignAction.SaveOnly)
            return false;

        FirebaseAnalytics.SetUserProperty(CampaignProperty, ToUserPropertyValue(campaign));
#if QA_SEGMENT
        QaSegmentDebugLog.FirebaseCampaignName = ToUserPropertyValue(campaign);
        QaSegmentDebugLog.Log($"Firebase set Campaign_Name={ToUserPropertyValue(campaign)} (from AF callback)");
#endif

        if (action == CampaignAction.SaveSetAndMarkRefetch)
        {
            _refetchPending = true;
            return false;
        }

        return true;
    }

    // Firebase Analytics drops user property values longer than 36 chars. The prefix keeps "TJ" for the RC condition
    // (LevelSetSelector.IsTapJoyCampaign checks this same value).
    public static string ToUserPropertyValue(string campaign)
    {
        if (string.IsNullOrWhiteSpace(campaign))
            return "";

        string value = campaign.Trim();
        return value.Length > MaxUserPropertyLength ? value.Substring(0, MaxUserPropertyLength) : value;
    }

    public static bool TryExtractCampaign(IDictionary<string, object> data, out string campaign)
    {
        campaign = null;
        if (data == null)
            return false;

        if (!data.TryGetValue("af_status", out var status) || status == null ||
            !string.Equals(status.ToString().Trim(), NonOrganicStatus, StringComparison.OrdinalIgnoreCase))
            return false;

        if (!data.TryGetValue("campaign", out var raw) || raw == null)
            return false;

        string value = raw.ToString().Trim();
        if (value.Length == 0 || InvalidCampaigns.Contains(value))
            return false;

        campaign = value;
        return true;
    }

    public static CampaignAction DecideCampaignAction(string saved, string incoming, bool firebaseReady, bool fetchInProgress)
    {
        if (string.IsNullOrEmpty(incoming) || !string.IsNullOrEmpty(saved))
            return CampaignAction.Ignore;

        if (!firebaseReady)
            return CampaignAction.SaveOnly;

        return fetchInProgress ? CampaignAction.SaveSetAndMarkRefetch : CampaignAction.SaveSetAndRefetch;
    }

#if QA_SEGMENT
    // QA build override (QaSegmentOverlay). Saved in its own key; Remote Config keeps updating the real config underneath.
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
    // Editor-only test hooks (Tools/Ads Segment Debug). Override is not saved to PlayerPrefs.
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
        PlayerPrefs.DeleteKey(CampaignPrefsKey);
        PlayerPrefs.DeleteKey(ConfigPrefsKey);
        PlayerPrefs.Save();
        _current = null;
        ConfigChanged?.Invoke();
    }

    public static string EditorBuildConversionJson(string campaign)
    {
        string escaped = (campaign ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
        return "{\"af_status\":\"" + NonOrganicStatus + "\",\"campaign\":\"" + escaped + "\"}";
    }
#endif

    private static async void RefetchAsync()
    {
        try
        {
            await FetchAndActivateAsync();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[AdsSegment] Refetch failed: {e.Message}");
        }
    }

    private static void ApplyFromRemoteConfig()
    {
        var rc = FirebaseRemoteConfig.DefaultInstance;
        var config = AdsSegmentConfig.Parse(key => rc.GetValue(key).StringValue);
        string json = config.ToJson();

        Debug.Log($"[AdsSegment] Config: {json}, campaign={SavedCampaign}");

        if (json == RemoteCurrent.ToJson())
            return;

        _current = config;
        PlayerPrefs.SetString(ConfigPrefsKey, json);
        PlayerPrefs.Save();
#if QA_SEGMENT
        if (QaConfig != null)
            return; // QA override still wins, nothing changed for listeners
#endif
        ConfigChanged?.Invoke();
    }
}
