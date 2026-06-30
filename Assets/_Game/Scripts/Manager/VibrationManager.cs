using System;
using UnityEngine;
using HeroTower.Core;
using HeroTower.Events;

public class VibrationManager : MonoBehaviour
{
    [SerializeField, Min(0f)] private float lightCooldown = 0.1f;
    [SerializeField, Min(0f)] private float mediumCooldown = 0.12f;
    [SerializeField, Min(0f)] private float heavyCooldown = 0.18f;

    private float _nextAllowedTime;

    private void Start()
    {
        Vibration.Init();
    }

    private void OnEnable()
    {
        EventBus<VibrationRequestedEvent>.Subscribe(HandleVibrationRequested);
    }

    private void OnDisable()
    {
        EventBus<VibrationRequestedEvent>.Unsubscribe(HandleVibrationRequested);
    }

    private void HandleVibrationRequested(VibrationRequestedEvent evt)
    {
        Play(evt.Type);
    }

    public void Play(VibrationType type)
    {
        if (!CanVibrate()) return;
        
        _nextAllowedTime = Time.time + GetCooldown(type);

        Vibration.VibrateNope();
        
        GameLogger.Log("Vibration requested");
    }

    private bool CanVibrate()
    {
        var dataManager = DataManager.Instance;

        if (dataManager == null || dataManager.PlayerData == null) 
            return false;

        if (!dataManager.PlayerData.IsVibrateOn)
        {
            return false;
        }
        
        return Time.time >= _nextAllowedTime;
    }

    private float GetCooldown(VibrationType type)
    {
        return type switch
        {
            VibrationType.Light => lightCooldown,
            VibrationType.Medium => mediumCooldown,
            VibrationType.Heavy => heavyCooldown,
            _ => lightCooldown
        };
    }
}