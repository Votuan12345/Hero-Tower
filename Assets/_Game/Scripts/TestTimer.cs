#if UNITY_EDITOR
using UnityEditor;
#endif
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using System;

[ExecuteAlways]
public class TestTimer : MonoBehaviour
{
    [SerializeField] private TextMeshPro textMesh;

    private bool _isRunning;

    private DateTime _startDateTime;
    private DateTime _endDateTime;

    private CounterMode _counterMode;

    private int _lastDisplayValue = -1;

#if UNITY_EDITOR
    private void OnEnable()
    {
        EditorApplication.update += EditorUpdate;
    }

    private void OnDisable()
    {
        EditorApplication.update -= EditorUpdate;
    }

    private void EditorUpdate()
    {
        if (!Application.isPlaying)
            UpdateTimer();
    }
#endif

    private void Update()
    {
        if (Application.isPlaying)
            UpdateTimer();
    }

    [Button]
    private void StartTimer(
        float startTime,
        float endTime,
        CounterMode counterMode = CounterMode.CountDown)
    {
        if (_isRunning)
            return;

        _counterMode = counterMode;

        float duration = Mathf.Abs(endTime - startTime);

        _startDateTime = DateTime.Now;
        _endDateTime = _startDateTime.AddSeconds(duration);

        _lastDisplayValue = -1;
        _isRunning = true;

        UpdateTimer();
    }

    [Button]
    private void StopTimer()
    {
        _isRunning = false;
        _lastDisplayValue = -1;

        if (textMesh != null)
            textMesh.SetText("00:00:00");
    }

    private void UpdateTimer()
    {
        if (!_isRunning || textMesh == null)
            return;

        DateTime now = DateTime.Now;

        TimeSpan timeSpan;

        if (_counterMode == CounterMode.CountDown)
        {
            timeSpan = _endDateTime - now;

            if (timeSpan.TotalSeconds <= 0)
            {
                timeSpan = TimeSpan.Zero;
                _isRunning = false;
            }
        }
        else
        {
            timeSpan = now - _startDateTime;

            if (now >= _endDateTime)
            {
                timeSpan = _endDateTime - _startDateTime;
                _isRunning = false;
            }
        }

        UpdateText(timeSpan.TotalSeconds);
    }

    private void UpdateText(double totalSeconds)
    {
        int displayValue = Mathf.Max(
            0,
            Mathf.CeilToInt((float)totalSeconds)
        );

        if (_lastDisplayValue == displayValue)
            return;

        _lastDisplayValue = displayValue;

        int hours = displayValue / 3600;
        int minutes = (displayValue % 3600) / 60;
        int seconds = displayValue % 60;

        textMesh.SetText(
            $"{hours:00}:{minutes:00}:{seconds:00}"
        );
    }
}