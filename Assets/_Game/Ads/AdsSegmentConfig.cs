using System;
using System.Collections.Generic;
using System.Globalization;
using HeroTower.Level;
using UnityEngine;

[Serializable]
public class AdsSegmentConfig
{
    public const string KeyStartDelaySec = "ads_start_delay_sec";
    public const string KeyIntervalSec = "ads_interstitial_interval_sec";
    public const string KeyLevelSet = "level_set";

    public const int DefaultStartDelaySec = 45;
    public const int DefaultIntervalSec = 45;
    public const string DefaultLevelSet = LevelSetSelector.NormalValue;

    public int StartDelaySec = DefaultStartDelaySec;
    public int InterstitialIntervalSec = DefaultIntervalSec;
    // "normal" | "tapjoy" (Remote level_set, đã chuẩn hoá).
    public string LevelSet = DefaultLevelSet;

    public static AdsSegmentConfig CreateDefault() => new AdsSegmentConfig();

    public static AdsSegmentConfig Parse(Func<string, string> getRaw)
    {
        return new AdsSegmentConfig
        {
            StartDelaySec = ParseInt(getRaw, KeyStartDelaySec, DefaultStartDelaySec, 0),
            InterstitialIntervalSec = ParseInt(getRaw, KeyIntervalSec, DefaultIntervalSec, 1),
            LevelSet = ParseLevelSet(getRaw, KeyLevelSet),
        };
    }

    public static AdsSegmentConfig FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return CreateDefault();

        try
        {
            var config = JsonUtility.FromJson<AdsSegmentConfig>(json) ?? CreateDefault();
            config.LevelSet = Normalize(config.LevelSet);
            return config;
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
            { KeyStartDelaySec, (long)StartDelaySec },
            { KeyIntervalSec, (long)InterstitialIntervalSec },
            { KeyLevelSet, LevelSet },
        };
    }

    private static string Normalize(string raw)
    {
        return LevelSetSelector.IsValid(raw)
            ? LevelSetSelector.ToStoredValue(LevelSetSelector.Parse(raw))
            : DefaultLevelSet;
    }

    private static string ParseLevelSet(Func<string, string> getRaw, string key)
    {
        string raw = getRaw?.Invoke(key);
        if (string.IsNullOrWhiteSpace(raw))
            return DefaultLevelSet;

        if (LevelSetSelector.IsValid(raw))
            return Normalize(raw);

        Debug.LogWarning($"[AdsSegment] Invalid level set for '{key}': '{raw}'. Using default {DefaultLevelSet}.");
        return DefaultLevelSet;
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
