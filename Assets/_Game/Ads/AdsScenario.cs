using HeroTower.Level;

public enum AdsScenarioType
{
    Normal,
    TapJoy,
}

/// <summary>
/// Kịch bản ads theo bộ level đang dùng (Unresolved = Normal tạm thời).
/// Công tắc / thời gian vẫn lấy từ Remote Config (AdsSegmentConfig); ở đây chỉ các điểm khác nhau.
/// </summary>
public static class AdsScenario
{
    public static AdsScenarioType Current => From(LevelSetService.Active);

    public static AdsScenarioType From(LevelSet set)
    {
        return set == LevelSet.TapJoy ? AdsScenarioType.TapJoy : AdsScenarioType.Normal;
    }

    // Normal: AOA không hiện ở lần mở game đầu tiên. TapJoy: hiện.
    public static bool SkipAppOpenOnFirstOpen(AdsScenarioType type)
    {
        return type == AdsScenarioType.Normal;
    }

    // Normal: thêm inter khi bấm Home / Replay trong level. TapJoy: chỉ end level win/lose.
    public static bool AllowsInterOnHomeReplay(AdsScenarioType type)
    {
        return type == AdsScenarioType.Normal;
    }

    // Backup inter (chọn node) chỉ có ở TapJoy; ads_backup_inter_enabled chỉ có tác dụng cho TapJoy.
    public static bool AllowsBackupInter(AdsScenarioType type, bool remoteBackupEnabled)
    {
        return type == AdsScenarioType.TapJoy && remoteBackupEnabled;
    }

    // Normal: inter đầu tiên sau level 2 (không bắn trong / sau level 1). TapJoy: từ level 1.
    public static bool AllowsInterAtLevel(AdsScenarioType type, int progressLevelId)
    {
        return type == AdsScenarioType.TapJoy || progressLevelId >= 1;
    }

    // [EndCard] Native EndCard (sau Inter / Reward) chỉ có ở TapJoy; theo ads_enabled (không có key riêng), không show cho user đã mua Remove Ads.
    public static bool AllowsEndCard(AdsScenarioType type, bool adsEnabled, bool removeAds)
    {
        return type == AdsScenarioType.TapJoy && adsEnabled && !removeAds;
    }
}
