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
    public const string KeyInterNativeEnabled = "ads_inter_native_enabled";
    public const string KeyRewardEndCardEnabled = "ads_reward_endcard_enabled";
    public const string KeyInterEndCardInterval = "ads_inter_endcard_interval";
    public const string KeyRewardEndCardInterval = "ads_reward_endcard_interval";
    public const string KeyRemoveAdsOfferV2Enabled = "remove_ads_offer_v2_enabled";
    public const string KeyRemoveAdsOfferCooldownSec = "remove_ads_offer_cooldown_sec";

    public const int DefaultStartDelaySec = 45;
    public const int DefaultIntervalSec = 45;
    public const string DefaultLevelSet = LevelSetSelector.NormalValue;
    public const bool DefaultInterNativeEnabled = true;
    public const bool DefaultRewardEndCardEnabled = true;
    public const int DefaultEndCardInterval = 2;
    public const bool DefaultRemoveAdsOfferV2Enabled = false;
    public const int DefaultRemoveAdsOfferCooldownSec = 300;

    public int StartDelaySec = DefaultStartDelaySec;
    public int InterstitialIntervalSec = DefaultIntervalSec;
    // "normal" | "tapjoy" (Remote level_set, đã chuẩn hoá).
    public string LevelSet = DefaultLevelSet;
    // false → không hiện Inter Native (cả fallback lẫn EndCard sau Max).
    public bool InterNativeEnabled = DefaultInterNativeEnabled;
    // false → không hiện Native EndCard sau Reward (độc lập với InterNativeEnabled).
    public bool RewardEndCardEnabled = DefaultRewardEndCardEnabled;
    // Cứ N lần xem Inter / Reward thì 1 lần có EndCard (1 = mọi lần).
    public int InterEndCardInterval = DefaultEndCardInterval;
    public int RewardEndCardInterval = DefaultEndCardInterval;
    // true → popup Remove Ads theo kịch bản mới (RemoveAdsOfferV2Rule), false → luật cũ AdsOfferRule.
    public bool RemoveAdsOfferV2Enabled = DefaultRemoveAdsOfferV2Enabled;
    // Kịch bản V2: khoảng cách tối thiểu (giây, giờ thật) giữa 2 lần hiện popup Remove Ads. 0 = không chặn.
    public int RemoveAdsOfferCooldownSec = DefaultRemoveAdsOfferCooldownSec;

    public static AdsSegmentConfig CreateDefault() => new AdsSegmentConfig();

    public static AdsSegmentConfig Parse(Func<string, string> getRaw)
    {
        return new AdsSegmentConfig
        {
            StartDelaySec = ParseInt(getRaw, KeyStartDelaySec, DefaultStartDelaySec, 0),
            InterstitialIntervalSec = ParseInt(getRaw, KeyIntervalSec, DefaultIntervalSec, 1),
            LevelSet = ParseLevelSet(getRaw, KeyLevelSet),
            InterNativeEnabled = ParseBool(getRaw, KeyInterNativeEnabled, DefaultInterNativeEnabled),
            RewardEndCardEnabled = ParseBool(getRaw, KeyRewardEndCardEnabled, DefaultRewardEndCardEnabled),
            InterEndCardInterval = ParseInt(getRaw, KeyInterEndCardInterval, DefaultEndCardInterval, 1),
            RewardEndCardInterval = ParseInt(getRaw, KeyRewardEndCardInterval, DefaultEndCardInterval, 1),
            RemoveAdsOfferV2Enabled = ParseBool(getRaw, KeyRemoveAdsOfferV2Enabled, DefaultRemoveAdsOfferV2Enabled),
            RemoveAdsOfferCooldownSec = ParseInt(getRaw, KeyRemoveAdsOfferCooldownSec, DefaultRemoveAdsOfferCooldownSec, 0),
        };
    }

    public static AdsSegmentConfig FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return CreateDefault();

        try
        {
            // Ghi đè lên mặc định: JSON cũ thiếu trường mới vẫn giữ giá trị mặc định.
            var config = CreateDefault();
            JsonUtility.FromJsonOverwrite(json, config);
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
            { KeyInterNativeEnabled, InterNativeEnabled },
            { KeyRewardEndCardEnabled, RewardEndCardEnabled },
            { KeyInterEndCardInterval, (long)InterEndCardInterval },
            { KeyRewardEndCardInterval, (long)RewardEndCardInterval },
            { KeyRemoveAdsOfferV2Enabled, RemoveAdsOfferV2Enabled },
            { KeyRemoveAdsOfferCooldownSec, (long)RemoveAdsOfferCooldownSec },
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

    private static bool ParseBool(Func<string, string> getRaw, string key, bool fallback)
    {
        string raw = getRaw?.Invoke(key);
        if (string.IsNullOrWhiteSpace(raw))
            return fallback;

        if (bool.TryParse(raw.Trim(), out bool value))
            return value;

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
