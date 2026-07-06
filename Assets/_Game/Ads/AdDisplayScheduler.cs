using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;

public class AdDisplayScheduler : MonoBehaviour
{
    [Header("Ad Settings")]
    [SerializeField] private float delayBeforeAd = 30f;
    [SerializeField] private bool autoStart = true;
    [SerializeField] private bool showDebugLogs = true;
    
    [Header("UI Elements")]
    private TMP_Text adShowTimerText;
    
    [Header("Events")]
    public Action OnAdScheduled;
    public Action OnAdDisplayed;
    public Action OnAdCancelled;
    
    private CancellationTokenSource _cancellationTokenSource;
    private bool _isScheduled = false;
    private bool _isDestroyed = false;

    private void Start()
    {
        // if (!CustomManagerAds.Ins.CanShowAds())
        // {
        //     // UIManager.Ins.GetUI<UIGamePlay>().AdShowTime.transform.parent.gameObject.SetActive(false);
        //     return;
        // }
        if (autoStart)
        {
            delayBeforeAd = ManagerAds.ins.timeShowAds;
            DOVirtual.DelayedCall(60, () => ScheduleAdDisplay());
            // ScheduleAdDisplay();
        }

        // adShowTimerText = UIManager.Ins.GetUI<UIGamePlay>().AdShowTime;
    }
    private void OnDestroy()
    {
        _isDestroyed = true;
        CancelScheduledAd();
    }
    
    public void ScheduleAdDisplay(float delaySeconds = -1)
    {
        if (_isScheduled)
        {
            LogDebug("Quảng cáo đã được lên lịch. Hủy lịch cũ và tạo lịch mới.");
            CancelScheduledAd();
        }
        
        float actualDelay = delaySeconds > 0f ? delaySeconds : delayBeforeAd;
        _cancellationTokenSource = new CancellationTokenSource();
        _isScheduled = true;
        OnAdScheduled?.Invoke();
        LogDebug($"Đã lên lịch hiển thị quảng cáo sau {actualDelay} giây");
        
        StartAdCountdown(actualDelay, _cancellationTokenSource.Token).Forget();
    }
    
    public void CancelScheduledAd()
    {
        if (_cancellationTokenSource != null && !_cancellationTokenSource.IsCancellationRequested)
        {
            _cancellationTokenSource.Cancel();
            _cancellationTokenSource.Dispose();
            _cancellationTokenSource = null;
        }
        
        if (_isScheduled)
        {
            _isScheduled = false;
            OnAdCancelled?.Invoke();
            LogDebug("Đã hủy lịch hiển thị quảng cáo");
        }
    }
    
    [ContextMenu("ShowAdImmediately")]
    public void ShowAdImmediately()
    {
        CancelScheduledAd();
        ShowAd();
    }
    
    public bool IsAdScheduled => _isScheduled;

    public void SetDefaultDelay(float seconds)
    {
        delayBeforeAd = Mathf.Max(0f, seconds);
        LogDebug($"Đã cập nhật thời gian delay mặc định: {delayBeforeAd} giây");
    }
    
    private async UniTaskVoid StartAdCountdown(float delaySeconds, CancellationToken cancellationToken)
    {
        float remaining = delaySeconds;
        try
        {
            while (remaining > 0f)
            {
                if (_isDestroyed || cancellationToken.IsCancellationRequested)
                    return;
                if (Mathf.Approximately(Time.timeScale, 0f))
                {
                    await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
                    continue;
                }
                if (adShowTimerText != null)
                {
                    int totalSeconds = Mathf.CeilToInt(remaining);
                    int minutes = totalSeconds / 60;
                    int seconds = totalSeconds % 60;
                    adShowTimerText.text ="AD IN: " + string.Format("{0:00}:{1:00}", minutes, seconds);
                }

                await UniTask.DelayFrame(1, cancellationToken: cancellationToken);
                remaining -= Time.deltaTime;
            }

            if (adShowTimerText != null)
                adShowTimerText.text = string.Empty;

            ShowAd();
        }
        catch (OperationCanceledException)
        {
            LogDebug("Đếm thời gian hiển thị quảng cáo đã bị hủy");
            if (adShowTimerText != null)
                adShowTimerText.text = string.Empty;
        }
        catch (Exception ex)
        {
            Debug.LogError($"Lỗi trong quá trình đếm thời gian hiển thị quảng cáo: {ex.Message}");
        }
        finally
        {
            _isScheduled = false;
        }
    }
    
    protected virtual void ShowAd()
    {
        LogDebug("🎯 Hiển thị quảng cáo!");
        // if(CustomManagerAds.Ins.IsInterCooldownOver() && !UIManager.Ins.IsOpened<UIRevive>())
        //     UIManager.Ins.OpenUI<UIShowAds>();
        OnAdDisplayed?.Invoke();
        _isScheduled = false;
        ScheduleAdDisplay();
    }

    private void LogDebug(string message)
    {
        if (showDebugLogs)
        {
            Debug.Log($"[AdDisplayScheduler] {message}");
        }
    }
}
