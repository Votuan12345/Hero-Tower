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

    public static bool SkipAppOpenOnFirstOpen(AdsScenarioType type)
    {
        return type == AdsScenarioType.Normal;
    }

    public static bool AllowsInterOnHomeReplay(AdsScenarioType type)
    {
        return type == AdsScenarioType.Normal;
    }

    public static bool AllowsBackupInter(AdsScenarioType type, bool remoteBackupEnabled)
    {
        return type == AdsScenarioType.TapJoy && remoteBackupEnabled;
    }

    public static bool AllowsInterAtLevel(AdsScenarioType type, int progressLevelId)
    {
        return type == AdsScenarioType.TapJoy || progressLevelId >= 1;
    }

    public static float InterRewardedCooldownBonus(AdsScenarioType type, float remoteBonus)
    {
        return type == AdsScenarioType.Normal ? remoteBonus : 0f;
    }

    public static bool AllowsEndCard(AdsScenarioType type, bool adsEnabled, bool removeAds)
    {
        return type == AdsScenarioType.TapJoy && adsEnabled && !removeAds;
    }
}
