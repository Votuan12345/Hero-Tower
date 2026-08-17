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

        if (ManagerAds.ins.IsInterstitialAdmobReady())
        {
            ManagerAds.ins.ShowInterstitialAdmob();
        }
        else if (ManagerAds.ins.CanShowInterstitialMax())
        {
            ManagerAds.ins.ShowInterstitialMax(placement);
        }
        else
        {
            return;
        }

        canShowAds = false;
        StartCooldown().Forget();
    }

    private async UniTaskVoid StartCooldown(bool isFirstOpenTime = false)
    {
        if (ManagerAds.ins == null) return;

        Stop();
        _cts = new CancellationTokenSource();

        float timer = isFirstOpenTime
            ? ManagerAds.ins.firstOpenTime
            : ManagerAds.ins.timeShowAds;

#if UNITY_EDITOR
        _debugTotalTime = timer;
        _debugTimeRemaining = timer;
        _debugProgress = 0f;
        _debugStatus = isFirstOpenTime ? "First Cooldown" : "Normal Cooldown";

        float startTime = Time.realtimeSinceStartup;
        UpdateDebugLoop(timer, startTime, _cts.Token).Forget();
#endif

        try
        {
            await UniTask.Delay(
                TimeSpan.FromSeconds(timer),
                ignoreTimeScale: isIgnoreTimeScale,
                cancellationToken: _cts.Token
            );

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

    private void Stop()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }

    private void OnDestroy() => Stop();

#if UNITY_EDITOR
    private async UniTaskVoid UpdateDebugLoop(
        float timer,
        float startTime,
        CancellationToken token)
    {
        try
        {
            while (true)
            {
                float elapsed = Time.realtimeSinceStartup - startTime;
                _debugTimeRemaining = Mathf.Max(0f, timer - elapsed);
                _debugProgress = Mathf.Clamp01(elapsed / timer);
                _debugStatus = $"Counting... {_debugTimeRemaining:F0}s / {timer:F0}s";

                UnityEditor.EditorUtility.SetDirty(this);

                if (_debugTimeRemaining <= 0f) break;

                await UniTask.Delay(
                    TimeSpan.FromSeconds(1f),
                    ignoreTimeScale: isIgnoreTimeScale,
                    cancellationToken: token
                );
            }
        }
        catch (OperationCanceledException) { }
    }
#endif
}