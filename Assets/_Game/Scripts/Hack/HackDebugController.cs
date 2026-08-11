using HeroTower.Core;
using HeroTower.Events;
using UnityEngine;

public static class HackDebugController
{
    private const string ForceUnlockAllPrefKey = "Hack_ForceUnlockAll";

    private static bool _forceUnlockAll;

    static HackDebugController()
    {
        _forceUnlockAll = PlayerPrefs.GetInt(ForceUnlockAllPrefKey, 0) == 1;
    }

    public static bool IsEnabled => ManagerAds.ins != null && ManagerAds.ins.isMarketing;

    public static bool IsForceUnlockAllActive => _forceUnlockAll && IsEnabled;

    public static void SetForceUnlockAll(bool active)
    {
        if (_forceUnlockAll == active) return;
        _forceUnlockAll = active;

        PlayerPrefs.SetInt(ForceUnlockAllPrefKey, active ? 1 : 0);
        PlayerPrefs.Save();

        EventBus<HackUnlockAllChangedEvent>.Raise(new HackUnlockAllChangedEvent { Active = active });
    }

    public static void AddCurrency(int delta) => DataManager.Instance?.AddCurrency(delta);

    public static void SetKeyCollected(int amount) => DataManager.Instance?.SetKeyCollectedDebug(amount);

    public static void GoToLevel(int levelId) => GameManager.Instance?.HackGoToLevel(levelId);
    public static void SkipLevel() => GameManager.Instance?.HackSkipLevel();
    public static void RestartLevel() => GameManager.Instance?.RestartLevel();
}