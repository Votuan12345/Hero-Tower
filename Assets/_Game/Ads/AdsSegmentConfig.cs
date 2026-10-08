using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

[Serializable]
public class AdsSegmentConfig
{
    public const string KeyAdsEnabled = "ads_enabled";
    public const string KeyInterstitialEnabled = "ads_interstitial_enabled";
    public const string KeyRewardedEnabled = "ads_rewarded_enabled";
    public const string KeyStartDelaySec = "ads_start_delay_sec";
    public const string KeyIntervalSec = "ads_interstitial_interval_sec";
    public const string KeyBackupInterEnabled = "ads_backup_inter_enabled";

    public const bool DefaultAdsEnabled = false;
    public const bool DefaultInterstitialEnabled = false;
    public const bool DefaultRewardedEnabled = true;
    public const int DefaultStartDelaySec = 90;
    public const int DefaultIntervalSec = 45;
    public const bool DefaultBackupInterEnabled = false;

    public bool AdsEnabled = DefaultAdsEnabled;
    public bool InterstitialEnabled = DefaultInterstitialEnabled;
    public bool RewardedEnabled = DefaultRewardedEnabled;
    public int StartDelaySec = DefaultStartDelaySec;
    public int InterstitialIntervalSec = DefaultIntervalSec;

    // Backup inter: true → inter bắn khi chạm node (thay cho inter end level).
    public bool BackupInterEnabled = DefaultBackupInterEnabled;

    public bool AllowsAppOpen => AdsEnabled;
    public bool AllowsBanner => AdsEnabled;
    public bool AllowsInter => AdsEnabled && InterstitialEnabled;
    public bool AllowsRewarded => RewardedEnabled;

    public static AdsSegmentConfig CreateDefault() => new AdsSegmentConfig();

    public static AdsSegmentConfig Parse(Func<string, string> getRaw)
    {
        return new AdsSegmentConfig
        {
            AdsEnabled = ParseBool(getRaw, KeyAdsEnabled, DefaultAdsEnabled),
            InterstitialEnabled = ParseBool(getRaw, KeyInterstitialEnabled, DefaultInterstitialEnabled),
            RewardedEnabled = ParseBool(getRaw, KeyRewardedEnabled, DefaultRewardedEnabled),
            StartDelaySec = ParseInt(getRaw, KeyStartDelaySec, DefaultStartDelaySec, 0),
            InterstitialIntervalSec = ParseInt(getRaw, KeyIntervalSec, DefaultIntervalSec, 1),
            BackupInterEnabled = ParseBool(getRaw, KeyBackupInterEnabled, DefaultBackupInterEnabled),
        };
    }

    public static AdsSegmentConfig FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return CreateDefault();

        try
        {
            return JsonUtility.FromJson<AdsSegmentConfig>(json) ?? CreateDefault();
        }
        catch (Exception)
        {
            return CreateDefault();
        }
    }

    public string ToJson() => JsonUtility.ToJson(this);

    public Dictionary<string, object> ToRemoteDefaults()
    {
        return new Dictionary<string, object>
        {
            { KeyAdsEnabled, AdsEnabled },
            { KeyInterstitialEnabled, InterstitialEnabled },
            { KeyRewardedEnabled, RewardedEnabled },
            { KeyStartDelaySec, (long)StartDelaySec },
            { KeyIntervalSec, (long)InterstitialIntervalSec },
            { KeyBackupInterEnabled, BackupInterEnabled },
        };
    }

    private static bool ParseBool(Func<string, string> getRaw, string key, bool fallback)
    {
        string raw = getRaw?.Invoke(key);
        if (string.IsNullOrWhiteSpace(raw))
            return fallback;

        switch (raw.Trim().ToLowerInvariant())
        {
            case "true":
            case "1":
                return true;
            case "false":
            case "0":
                return false;
        }

        Debug.LogWarning($"[AdsSegment] Invalid bool for '{key}': '{raw}'. Using default {fallback}.");
        return fallback;
    }

    private static int ParseInt(Func<string, string> getRaw, string key, int fallback, int min)
    {
        string raw = getRaw?.Invoke(key);
        if (string.IsNullOrWhiteSpace(raw))
            return fallback;

        if (int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) && value >= min)
            return value;

        Debug.LogWarning($"[AdsSegment] Invalid int for '{key}': '{raw}'. Using default {fallback}.");
        return fallback;
    }
}
