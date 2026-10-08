using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AppsFlyerSDK;
using Firebase.Analytics;
using Firebase.RemoteConfig;
using UnityEngine;

public static class AdsSegmentService
{
    public const string CampaignProperty = "Campaign_Name";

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

    public static AdsSegmentConfig Current =>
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
            await rc.SetDefaultsAsync(AdsSegmentConfig.CreateDefault().ToRemoteDefaults());

            string campaign = SavedCampaign;
            if (!string.IsNullOrEmpty(campaign))
                FirebaseAnalytics.SetUserProperty(CampaignProperty, campaign);

            await rc.FetchAsync(TimeSpan.Zero);
            await rc.ActivateAsync();
            ApplyFromRemoteConfig();
        }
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
        Dictionary<string, object> data;
        try
        {
            data = AppsFlyer.CallbackStringToDictionary(json);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[AdsSegment] Invalid conversion data: {e.Message}");
            return;
        }

        if (!TryExtractCampaign(data, out string campaign))
            return;

        var action = DecideCampaignAction(SavedCampaign, campaign, _firebaseReady, _fetchInProgress);
        if (action == CampaignAction.Ignore)
            return;

        PlayerPrefs.SetString(CampaignPrefsKey, campaign);
        PlayerPrefs.Save();
        Debug.Log($"[AdsSegment] Campaign saved: {campaign} ({action})");

        if (action == CampaignAction.SaveOnly)
            return;

        FirebaseAnalytics.SetUserProperty(CampaignProperty, campaign);

        if (action == CampaignAction.SaveSetAndMarkRefetch)
            _refetchPending = true;
        else
            RefetchAsync();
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

        if (json == Current.ToJson())
            return;

        _current = config;
        PlayerPrefs.SetString(ConfigPrefsKey, json);
        PlayerPrefs.Save();
        ConfigChanged?.Invoke();
    }
}
