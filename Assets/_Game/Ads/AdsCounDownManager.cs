using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Sirenix.OdinInspector;
using UnityEngine;

public class AdsCountDownManager : Singleton<AdsCountDownManager>
{
    [SerializeField] private bool isIgnoreTimeScale = false;
    [SerializeField] private bool hasFirstOpenTime = true;
    [ShowInInspector, ReadOnly]
    private bool canShowAds;
    private bool _isStarted = false;
    private CancellationTokenSource _cts;

    [ShowInInspector, ReadOnly]
    private float _remainingTime;

    [ShowInInspector, ReadOnly]
    private bool _hasWatchedRewarded;

    private float _rewardedCooldownBonusPending;
    private bool _isAdFlowActive;
    private bool _isInterFlow; // [RemoveAdsV2]

    private bool _cooldownIsFirst;
    private float _cooldownTotal;

    public bool HasWatchedRewarded => _hasWatchedRewarded;

#if UNITY_EDITOR
    [BoxGroup("Debug"), ShowInInspector, ReadOnly]
    private string _debugStatus = "Not Started";

    [BoxGroup("Debug"), ShowInInspector, ReadOnly]
    private float _debugTimeRemaining = 0f;

    [BoxGroup("Debug"), ShowInInspector, ReadOnly]
    private float _debugTotalTime = 0f;

    [BoxGroup("Debug"), ShowInInspector, ReadOnly]
    [ProgressBar(0, 1, 0.2f, 0.8f, 0.2f)]
    private float _debugProgress = 0f;

    [BoxGroup("Debug")]
    [Button("Force CanShowAds = true")]
    private void ForceCanShow()
    {
        Stop();
        canShowAds = true;
        _debugStatus = "Forced Ready";
        _debugTimeRemaining = 0f;
        _debugProgress = 1f;
    }

    [BoxGroup("Debug")]
    [Button("Restart Cooldown (First)")]
    private void RestartFirst()
    {
        canShowAds = false;
        StartCooldown(hasFirstOpenTime).Forget();
    }

    [BoxGroup("Debug")]
    [Button("Restart Cooldown (Normal)")]
    private void RestartNormal()
    {
        canShowAds = false;
        StartCooldown().Forget();
    }
#endif

    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable() => AdsSegmentService.ConfigChanged += HandleAdsConfigChanged;
    private void OnDisable() => AdsSegmentService.ConfigChanged -= HandleAdsConfigChanged;

    private void Start()
    {
        if (_isStarted) return;
        _isStarted = true;

        canShowAds = false;
        StartCooldown(hasFirstOpenTime).Forget();
    }

    public void ShowInterAds(string placement)
    {
        if (!canShowAds) return;
        if (ManagerAds.ins == null) return;
        if (ManagerAds.ins.isMarketing) return;

        if (DataManager.Instance?.IsAdsRemoved == true) return;

        if (ManagerAds.ins.CanShowInter())
        {
            NotifyInterstitialStarted();
            ManagerAds.ins.ShowInterside(placement);

            var shownCount = DataManager.Instance?.RegisterInterstitialShownToday() ?? 0;
            AdsOfferManager.Instance?.NotifyInterstitialShownCount(shownCount);

        }
    }

    private async UniTaskVoid StartCooldown(bool isFirstOpenTime = false)
    {
        if (ManagerAds.ins == null) return;

        Stop();
        _cts = new CancellationTokenSource();

        _remainingTime = GetCooldownSec(isFirstOpenTime);
        _cooldownIsFirst = isFirstOpenTime;
        _cooldownTotal = _remainingTime;

        canShowAds = false;

#if UNITY_EDITOR
        _debugTotalTime = _remainingTime;
        _debugTimeRemaining = _remainingTime;
        _debugProgress = 0f;
        _debugStatus = isFirstOpenTime
            ? "First Cooldown"
            : "Normal Cooldown";

        UpdateDebugLoop(_cts.Token).Forget();
#endif

        try
        {
            while (_remainingTime > 0f)
            {
                await UniTask.Yield(
                    PlayerLoopTiming.Update,
                    _cts.Token
                );

                float deltaTime = isIgnoreTimeScale
                    ? Time.unscaledDeltaTime
                    : Time.deltaTime;

                _remainingTime -= deltaTime;
            }

            _remainingTime = 0f;
            canShowAds = true;

#if UNITY_EDITOR
            _debugTimeRemaining = 0f;
            _debugProgress = 1f;
            _debugStatus = "Ready!";
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
        catch (OperationCanceledException)
        {
#if UNITY_EDITOR
            _debugStatus = "Cancelled";
#endif
        }
    }

    public bool ConsumeRewardedEndGameSkip()
    {
        if (ManagerAds.ins == null)
            return false;

        if (!ManagerAds.ins.InterSkipAfterRewardedAtEndGame)
            return false;

        if (!_hasWatchedRewarded)
            return false;

        _hasWatchedRewarded = false;
        return true;
    }

    public void AddInterstitialCooldown(float extraTime)
    {
        if (extraTime <= 0f)
            return;

        float maxCooldown = GetCooldownSec(isFirstOpenTime: false);

        if (_isAdFlowActive)
        {
            _rewardedCooldownBonusPending += extraTime;
            return;
        }

        if (canShowAds)
        {
            canShowAds = false;
            _remainingTime = Mathf.Min(extraTime, maxCooldown);
            _cooldownIsFirst = false;
            _cooldownTotal = maxCooldown;

            RestartCooldownLoop().Forget();
            return;
        }

        _remainingTime = Mathf.Min(_remainingTime + extraTime, maxCooldown);
        _cooldownTotal = maxCooldown;
        _cooldownIsFirst = false;

#if UNITY_EDITOR
        _debugTotalTime = maxCooldown;
        _debugTimeRemaining = _remainingTime;
        _debugProgress = maxCooldown > 0f ? 1f - (_remainingTime / maxCooldown) : 1f;
        _debugStatus = $"Cooldown +{extraTime:F0}s";
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    private async UniTaskVoid RestartCooldownLoop()
    {
        Stop();
        _cts = new CancellationTokenSource();

#if UNITY_EDITOR
        _debugTotalTime = _remainingTime;
        _debugTimeRemaining = _remainingTime;
        _debugProgress = 0f;
        _debugStatus = "Rewarded Cooldown";
#endif

        try
        {
            while (_remainingTime > 0f)
            {
                await UniTask.Yield(
                    PlayerLoopTiming.Update,
                    _cts.Token
                );

                float deltaTime = isIgnoreTimeScale
                    ? Time.unscaledDeltaTime
                    : Time.deltaTime;

                _remainingTime -= deltaTime;

#if UNITY_EDITOR
                _debugTimeRemaining = Mathf.Max(0f, _remainingTime);
                _debugProgress = 1f - (_remainingTime / _debugTotalTime);
#endif
            }

            _remainingTime = 0f;
            canShowAds = true;

#if UNITY_EDITOR
            _debugTimeRemaining = 0f;
            _debugProgress = 1f;
            _debugStatus = "Ready!";
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
        catch (OperationCanceledException)
        {
#if UNITY_EDITOR
            _debugStatus = "Cancelled";
#endif
        }
    }

    public void NotifyRewardedStarted()
    {
        NotifyAdStarted();
    }

    public void NotifyRewardedResult(bool success)
    {
        if (success)
        {
            _hasWatchedRewarded = true;

            if (ManagerAds.ins != null)
            {
                float bonus = Mathf.Max(0f, ManagerAds.ins.InterRewardedCooldownBonus);
                if (_isAdFlowActive)
                    _rewardedCooldownBonusPending += bonus;
                else
                    AddInterstitialCooldown(bonus);
            }
        }

        // Reward callback có thể tới trước khi đóng MAX, thậm chí trước endCard.
        // Chỉ NotifyAdFinished mới resume countdown sau khi cả flow kết thúc.
    }

    public void NotifyAdStarted()
    {
        _isAdFlowActive = true;
        _isInterFlow = false; // [RemoveAdsV2]
        canShowAds = false;
        Stop();

#if UNITY_EDITOR
        _debugStatus = "Ad Showing (timer paused)";
        _debugTimeRemaining = Mathf.Max(0f, _remainingTime);
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    public void NotifyInterstitialStarted()
    {
        // Showing an Inter is the only ad action that resets the cooldown.
        _remainingTime = GetCooldownSec(isFirstOpenTime: false);
        _rewardedCooldownBonusPending = 0f;
        _cooldownIsFirst = false;
        _cooldownTotal = _remainingTime;
        NotifyAdStarted();
        _isInterFlow = true; // [RemoveAdsV2]
    }

    public void NotifyAdFinished()
    {
        if (!_isAdFlowActive)
            return;

        _isAdFlowActive = false;

        if (_isInterFlow) // [RemoveAdsV2] inter (kể cả EndCard) đóng hẳn
        {
            _isInterFlow = false;
            AdsOfferManager.Instance?.NotifyInterstitialFinished();
        }

        // Resume the paused remaining time; reward bonus extends it, capped at the current Inter interval.
        float maxCooldown = GetCooldownSec(isFirstOpenTime: false);
        _remainingTime = Mathf.Min(
            Mathf.Max(0f, _remainingTime) + _rewardedCooldownBonusPending,
            maxCooldown);
        _rewardedCooldownBonusPending = 0f;
        _cooldownIsFirst = false;
        _cooldownTotal = maxCooldown;

        if (_remainingTime <= 0f)
        {
            canShowAds = true;
#if UNITY_EDITOR
            _debugTimeRemaining = 0f;
            _debugProgress = 1f;
            _debugStatus = "Ready!";
            UnityEditor.EditorUtility.SetDirty(this);
#endif
            return;
        }

        canShowAds = false;
        StartRemainingCooldown().Forget();
    }

    private async UniTaskVoid StartRemainingCooldown()
    {
        Stop();
        _cts = new CancellationTokenSource();

#if UNITY_EDITOR
        _debugTotalTime = _cooldownTotal;
        _debugTimeRemaining = _remainingTime;
        _debugProgress = 0f;
        _debugStatus = "Normal Cooldown";

        UpdateDebugLoop(_cts.Token).Forget();
#endif

        try
        {
            while (_remainingTime > 0f)
            {
                await UniTask.Yield(
                    PlayerLoopTiming.Update,
                    _cts.Token
                );

                float deltaTime = isIgnoreTimeScale
                    ? Time.unscaledDeltaTime
                    : Time.deltaTime;

                _remainingTime -= deltaTime;
            }

            _remainingTime = 0f;
            canShowAds = true;

#if UNITY_EDITOR
            _debugTimeRemaining = 0f;
            _debugProgress = 1f;
            _debugStatus = "Ready!";
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
        catch (OperationCanceledException)
        {
#if UNITY_EDITOR
            _debugStatus = "Cancelled";
#endif
        }
    }

    private static float GetCooldownSec(bool isFirstOpenTime)
    {
        return isFirstOpenTime
            ? AdsSegmentService.Current.StartDelaySec
            : AdsSegmentService.Current.InterstitialIntervalSec;
    }

    private void HandleAdsConfigChanged()
    {
        if (canShowAds || !_isStarted)
            return;

        float newTotal = GetCooldownSec(_cooldownIsFirst);
        _remainingTime = RecalcRemaining(_cooldownTotal, _remainingTime, newTotal);
        _cooldownTotal = newTotal;

#if UNITY_EDITOR
        _debugTotalTime = newTotal;
#endif
    }

    public static float RecalcRemaining(float oldTotal, float remaining, float newTotal)
    {
        float elapsed = Mathf.Max(0f, oldTotal - remaining);
        return Mathf.Max(0f, newTotal - elapsed);
    }

    private void Stop()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }

    private void OnDestroy() => Stop();

#if UNITY_EDITOR
    private async UniTaskVoid UpdateDebugLoop(CancellationToken token)
    {
        try
        {
            while (true)
            {
                _debugTimeRemaining = Mathf.Max(0f, _remainingTime);

                if (_debugTotalTime > 0f)
                {
                    _debugProgress = 1f -
                        (_debugTimeRemaining / _debugTotalTime);
                }

                _debugStatus =
                    _debugTimeRemaining > 0f
                        ? $"Counting... {_debugTimeRemaining:F0}s / {_debugTotalTime:F0}s"
                        : "Ready!";

                UnityEditor.EditorUtility.SetDirty(this);

                await UniTask.Delay(
                    TimeSpan.FromSeconds(1f),
                    ignoreTimeScale: isIgnoreTimeScale,
                    cancellationToken: token
                );
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
#endif
}
