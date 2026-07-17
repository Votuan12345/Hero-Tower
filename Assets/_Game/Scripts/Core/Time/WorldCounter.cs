using Cysharp.Threading.Tasks;
using Cysharp.Text;
using TMPro;
using UnityEngine;
using System;
using System.Threading;

public sealed class WorldCounter : IDisposable
{
    private readonly TMP_Text text;
    private readonly float tickInterval;
    private readonly TimeMode timeMode;

    private CancellationTokenSource cts;
    private bool isRunning;
    private bool isPaused;

    private float startValue;
    private float targetValue;
    private float currentValue;
    private float totalDuration;
    private float clockStart;
    private float pauseStartedAt;

    private CounterMode mode;
    private CounterUnit unit;
    private string prefix;
    private string suffix;

    private Action<float> onTick;
    private Action onCompleted;

    private int lastDisplayValue = int.MinValue;

    public bool IsRunning => isRunning;
    public bool IsPaused => isPaused;
    public float Value => currentValue;

    public WorldCounter(TMP_Text text, float tickInterval = 1f, TimeMode timeMode = TimeMode.Scaled)
    {
        this.text = text;
        this.tickInterval = Mathf.Max(0.02f, tickInterval);
        this.timeMode = timeMode;
    }

    private float Now => timeMode == TimeMode.Scaled ? Time.time : Time.unscaledTime;

    // =================================================
    // Start
    // =================================================
    public UniTask Start(
        float startValue,
        float targetValue,
        CounterMode mode,
        CounterUnit unit = CounterUnit.Number,
        string prefix = "",
        string suffix = "",
        Action<float> onTick = null,
        Action onCompleted = null
    )
    {
        Stop();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        bool directionMatchesMode = mode == CounterMode.CountDown
            ? startValue >= targetValue
            : startValue <= targetValue;
        if (!directionMatchesMode)
        {
            Debug.LogWarning(
                $"[WorldCounter] {mode} nhung startValue ({startValue}) va targetValue ({targetValue}) " +
                "sai chieu -> counter se ket thuc ngay lap tuc.");
        }
#endif

        this.startValue = startValue;
        this.targetValue = targetValue;
        this.currentValue = startValue;
        this.mode = mode;
        this.unit = unit;
        this.prefix = prefix ?? "";
        this.suffix = suffix ?? "";
        this.onTick = onTick;
        this.onCompleted = onCompleted;

        totalDuration = Mathf.Abs(targetValue - startValue);
        clockStart = Now;
        isPaused = false;

        lastDisplayValue = int.MinValue;

        cts = new CancellationTokenSource();
        isRunning = true;

        return Run(cts.Token);
    }

    public UniTask Restart()
    {
        return Start(startValue, targetValue, mode, unit, prefix, suffix, onTick, onCompleted);
    }

    // =================================================
    // Pause / Resume
    // =================================================
    public void Pause()
    {
        if (!isRunning || isPaused)
            return;

        isPaused = true;
        pauseStartedAt = Now;
    }

    public void Resume()
    {
        if (!isRunning || !isPaused)
            return;

        clockStart += Now - pauseStartedAt;
        isPaused = false;
    }

    // =================================================
    // Core Loop
    // =================================================
    private async UniTask Run(CancellationToken token)
    {
        UpdateText();

        while (!IsFinished())
        {
            bool canceled = await UniTask.Delay(
                TimeSpan.FromSeconds(tickInterval),
                cancellationToken: token
            ).SuppressCancellationThrow();

            if (canceled)
                return;

            if (isPaused)
            {
                bool pauseCanceled = await UniTask.WaitUntil(
                    () => !isPaused,
                    cancellationToken: token
                ).SuppressCancellationThrow();

                if (pauseCanceled)
                    return;
            }

            Tick();
            onTick?.Invoke(currentValue);
            UpdateText();
        }

        isRunning = false;
        onCompleted?.Invoke();
    }

    private void Tick()
    {
        float elapsed = Now - clockStart;

        if (elapsed >= totalDuration)
        {
            currentValue = targetValue;
            return;
        }

        currentValue = mode == CounterMode.CountDown
            ? startValue - elapsed
            : startValue + elapsed;
    }

    private bool IsFinished()
    {
        return mode == CounterMode.CountDown
            ? currentValue <= targetValue
            : currentValue >= targetValue;
    }

    // =================================================
    // Text
    // =================================================
    private void UpdateText()
    {
        if (text == null)
            return;

        int displayValue = unit == CounterUnit.Money
            ? Mathf.FloorToInt(currentValue)
            : Mathf.CeilToInt(currentValue);

        if (displayValue == lastDisplayValue)
            return;

        lastDisplayValue = displayValue;

        using (var sb = ZString.CreateStringBuilder())
        {
            sb.Append(prefix);

            switch (unit)
            {
                case CounterUnit.TimeMMSS:
                {
                    int minutes = displayValue / 60;
                    int seconds = displayValue % 60;
                    if (minutes < 10) sb.Append('0');
                    sb.Append(minutes);
                    sb.Append(':');
                    if (seconds < 10) sb.Append('0');
                    sb.Append(seconds);
                    break;
                }

                case CounterUnit.Money:
                {
                    if (displayValue < 0)
                        sb.Append('-');

                    long absValue = displayValue < 0 ? -(long)displayValue : displayValue;

                    int digitCount = 1;
                    for (long t = absValue; t >= 10; t /= 10)
                        digitCount++;

                    Span<int> digits = stackalloc int[digitCount];
                    long temp = absValue;
                    for (int i = digitCount - 1; i >= 0; i--)
                    {
                        digits[i] = (int)(temp % 10);
                        temp /= 10;
                    }

                    for (int i = 0; i < digitCount; i++)
                    {
                        if (i > 0 && (digitCount - i) % 3 == 0)
                            sb.Append(',');
                        sb.Append((char)('0' + digits[i]));
                    }
                    break;
                }

                case CounterUnit.Number:
                default:
                    sb.Append(displayValue);
                    break;
            }

            sb.Append(suffix);
            text.SetText(sb);
        }
    }


    // =================================================
    // Stop / Dispose
    // =================================================
    public void Stop()
    {
        if (cts != null)
        {
            cts.Cancel();
            cts.Dispose();
            cts = null;
        }

        isRunning = false;
        isPaused = false;
    }

    public void Dispose()
    {
        Stop();
        onTick = null;
        onCompleted = null;
    }
}

public enum CounterUnit
{
    Number,
    TimeMMSS,
    Money
}

public enum CounterMode
{
    CountDown,
    CountUp
}

public enum TimeMode
{
    Scaled,
    Unscaled
}