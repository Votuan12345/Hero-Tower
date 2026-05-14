using System;
using HeroTower.Core;
using UnityEngine;
using UnityEngine.UI;

public class LosePopup : PopupUI
{
    [Header("Buttons")]
    [SerializeField] private Button restartButton;
    [SerializeField] private Button reviveButton; 

    private Action _onRestart;
    private Action _onRevive;

    private new void Start()
    {
        base.Start();
        restartButton.onClick.AddListener(OnClickRestart);
        reviveButton.onClick.AddListener(OnClickRevive);
    }

    public void Setup(Action onRestart = null, Action onRevive = null)
    {
        _onRestart = onRestart;
        _onRevive  = onRevive;
    }

    private void OnClickRestart()
    {
        if (!canClick) return;
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
        Hide(() => _onRestart?.Invoke());
    }

    private void OnClickRevive()
    {
        if (!canClick) return;
        // TODO: Show Reward Ads → onRevive nếu ads xong
        GameLogger.Log("[LosePopup] Revive Ads — stub");
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        restartButton.onClick.RemoveListener(OnClickRestart);
        reviveButton.onClick.RemoveListener(OnClickRevive);
    }
}