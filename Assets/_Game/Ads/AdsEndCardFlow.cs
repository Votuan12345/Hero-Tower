using System;
using System.Collections;
using Firebase.Analytics;
using HeroTower.Level;
using UnityEngine;

public enum AdsEndCardType
{
    Inter,
    Reward,
}

public class AdsEndCardFlow
{
    public const float OpenTimeoutSec = 3f;

    private readonly MonoBehaviour _host;
    private readonly NativeInterstitialObject _interEndCard;
    private readonly NativeInterstitialObject _rewardEndCard;
    private readonly GameObject _blackScreen;
    private readonly Action _onFinished;

    private string _interAdUnitId;
    private string _rewardAdUnitId;
    private bool _objectsInitialized;
    private bool _waitingForLock;

    private AdsEndCardType? _armed;
    private bool _showing;
    private bool _opened;
    private int _sequenceId;
    private Coroutine _timeout;

    public bool IsArmed => _armed.HasValue;

    public AdsEndCardFlow(MonoBehaviour host, NativeInterstitialObject interEndCard, NativeInterstitialObject rewardEndCard,
        GameObject blackScreen, Action onFinished)
    {
        _host = host;
        _interEndCard = interEndCard;
        _rewardEndCard = rewardEndCard;
        _blackScreen = blackScreen;
        _onFinished = onFinished;
        SetBlackScreen(false);
    }

    public void Init(string interEndCardAdUnitId, string rewardEndCardAdUnitId)
    {
        _interAdUnitId = interEndCardAdUnitId;
        _rewardAdUnitId = rewardEndCardAdUnitId;

        var locked = LevelSetService.Locked;
        if (locked == LevelSet.TapJoy)
        {
            InitObjects("locked TapJoy at startup");
            return;
        }

        if (!locked.HasValue)
        {
            _waitingForLock = true;
            LevelSetService.OnLocked += OnLevelSetLocked;
        }
        Debug.Log($"[EndCard] Not loading ({(locked.HasValue ? "locked " + locked.Value : "unresolved, waiting for lock")})");
    }

    public void Dispose()
    {
        StopWaitingForLock();
        Cancel();
    }

    private void OnLevelSetLocked(LevelSet set)
    {
        StopWaitingForLock();
        if (_host == null)
            return;

        if (set == LevelSet.TapJoy)
            InitObjects("locked TapJoy");
    }

    private void StopWaitingForLock()
    {
        if (!_waitingForLock)
            return;

        _waitingForLock = false;
        LevelSetService.OnLocked -= OnLevelSetLocked;
    }

    private void InitObjects(string reason)
    {
        if (_objectsInitialized)
            return;

        _objectsInitialized = true;
        Debug.Log($"[EndCard] Init + load ({reason})");
        InitObject(_interEndCard, _interAdUnitId, "Inter");
        InitObject(_rewardEndCard, _rewardAdUnitId, "Reward");
    }

    public void ApplyConfig(string config)
    {
        _interEndCard?.ApplyConfig(config);
        _rewardEndCard?.ApplyConfig(config);
    }

    public bool Arm(AdsEndCardType type, bool removeAds)
    {
        Cancel();

        var allowed = AdsScenario.AllowsEndCard(AdsScenario.Current, AdsSegmentService.Current.AdsEnabled, removeAds);
        var endCard = Get(type);
        if (!allowed || !IsReady(endCard))
        {
            if (allowed)
            {
                if (_objectsInitialized)
                    endCard?.LoadAd();
                else
                    InitObjects("TapJoy scenario at Arm");
            }
            return false;
        }

        _armed = type;
        _sequenceId++;
        SetBlackScreen(true);
        Debug.Log($"[EndCard] Armed {type} (black screen ON)");
        return true;
    }

    public bool TryShowAfterMainAd(AdsEndCardType type)
    {
        if (_armed != type || _showing)
            return false;

        var endCard = Get(type);
        int id = _sequenceId;
        _opened = false;

        bool shown = IsReady(endCard) && endCard.ShowAd(
            type == AdsEndCardType.Inter ? "endcard_inter" : "endcard_reward",
            randomizeCloseButtonPosition: false,
            onAdOpened: () => OnOpened(id, type),
            onAdClosed: () => Finish(id, "closed"));

        if (!shown)
        {
            Debug.Log($"[EndCard] {type} not shown (not loaded / show failed)");
            Cancel();
            return false;
        }

        _showing = true;
        _timeout = _host.StartCoroutine(OpenTimeout(id));
        Debug.Log($"[EndCard] Showing {type}");
        return true;
    }

    public void Cancel()
    {
        StopTimeout();
        if (_armed.HasValue)
            Debug.Log($"[EndCard] Cancel {_armed.Value} (black screen OFF)");
        _armed = null;
        _showing = false;
        SetBlackScreen(false);
    }

    private void OnOpened(int id, AdsEndCardType type)
    {
        if (id != _sequenceId)
            return;

        _opened = true;
        StopTimeout();
        FirebaseAnalytics.LogEvent(type == AdsEndCardType.Inter ? "SHOW_ENDCARD_INTER" : "SHOW_ENDCARD_REWARD");
    }

    private void Finish(int id, string reason)
    {
        if (id != _sequenceId || !_showing)
            return;

        Debug.Log($"[EndCard] Finish {_armed} ({reason}, black screen OFF)");
        StopTimeout();
        _armed = null;
        _showing = false;
        SetBlackScreen(false);
        _onFinished?.Invoke();
    }

    private IEnumerator OpenTimeout(int id)
    {
        yield return new WaitForSecondsRealtime(OpenTimeoutSec);
        _timeout = null;
        if (!_opened)
            Finish(id, "open timeout");
    }

    private void StopTimeout()
    {
        if (_timeout != null && _host != null)
            _host.StopCoroutine(_timeout);
        _timeout = null;
    }

    private void SetBlackScreen(bool on)
    {
        if (_blackScreen != null && _blackScreen.activeSelf != on)
            _blackScreen.SetActive(on);
    }

    private NativeInterstitialObject Get(AdsEndCardType type)
    {
        return type == AdsEndCardType.Inter ? _interEndCard : _rewardEndCard;
    }

    private static bool IsReady(NativeInterstitialObject endCard)
    {
        return endCard != null && endCard.IsAdLoaded && !endCard.IsShowingAd;
    }

    private static void InitObject(NativeInterstitialObject endCard, string adUnitId, string label)
    {
        if (endCard == null)
        {
            Debug.LogWarning($"[EndCard] Native EndCard {label} object is not assigned.");
            return;
        }

        endCard.Init(adUnitId);
    }
}
