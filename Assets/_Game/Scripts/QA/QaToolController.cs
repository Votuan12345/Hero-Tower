using HeroTower.Core;
using HeroTower.Events;
using UnityEngine;

public static class QaToolController
{
#if UNITY_IOS
    // Build iOS không chứa tool QA, chỉ giữ API đọc để các UI dùng chung vẫn compile.
    public static bool IsEnabled => false;

    public static bool IsForceUnlockAllActive => false;
#else
    private const string ForceUnlockAllPrefKey = "QA_ForceUnlockAll";

    private static bool _forceUnlockAll;

    static QaToolController()
    {
        _forceUnlockAll = PlayerPrefs.GetInt(ForceUnlockAllPrefKey, 0) == 1;
    }

#if UNITY_EDITOR
    // Editor: chạy thẳng scene không có ManagerAds vẫn dùng được QA tool.
    public static bool IsEnabled => (ManagerAds.ins != null && ManagerAds.ins.isMarketing) || ManagerAds.ins == null;
#else
    public static bool IsEnabled => ManagerAds.ins != null && ManagerAds.ins.isMarketing;
#endif

    public static bool IsForceUnlockAllActive => _forceUnlockAll && IsEnabled;

    public static void SetForceUnlockAll(bool active)
    {
        if (_forceUnlockAll == active) return;
        _forceUnlockAll = active;

        PlayerPrefs.SetInt(ForceUnlockAllPrefKey, active ? 1 : 0);
        PlayerPrefs.Save();

        EventBus<QaUnlockAllChangedEvent>.Raise(new QaUnlockAllChangedEvent { Active = active });
    }

    public static void AddCurrency(int delta) => DataManager.Instance?.AddCurrency(delta);

    public static void SetKeyCollected(int amount) => DataManager.Instance?.SetKeyCollectedDebug(amount);

    public static void GoToLevel(int levelId) => GameManager.Instance?.QaGoToLevel(levelId);
    public static void SkipLevel()
    {
        UIManager.Instance?.InGameUI?.ResetHiddenWhenLoadLevel();
        GameManager.Instance?.QaSkipLevel();
    }
    public static void RestartLevel() => GameManager.Instance?.RestartLevel();
#endif
}