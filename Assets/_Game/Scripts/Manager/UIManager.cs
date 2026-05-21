using System;
using HeroTower.Core;
using HeroTower.UI;
using UnityEngine;

public class UIManager : Singleton<UIManager>
{
    [Header("Canvases")]
    [SerializeField] private HomePanel homeUI;
    [SerializeField] private InGameUI gameplayUI;

    [Header("Panels")]
    [SerializeField] private HomePanel homePanel;

    [Header("Popups")]
    [SerializeField] private WinPopup winPopup;
    [SerializeField] private LosePopup losePopup;
    [SerializeField] private TreasurePopup treasurePopup;
    [SerializeField] private SettingPopup settingPopup;
    
    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        // Init
        treasurePopup.Init();
        
        // Show
        ShowHome();
    }

    // ─── Canvas control ──────────────────────────────────────────────────────
    public void ShowHome()
    {
        homeUI.gameObject.SetActive(true);
        gameplayUI.gameObject.SetActive(false);
    }

    public void ShowGameplay()
    {
        homeUI.gameObject.SetActive(false);
        gameplayUI.gameObject.SetActive(true);
    }

    // ─── Popups ──────────────────────────────────────────────────────────────
    public void ShowWinPopup(WinData data, Action onClosed = null)
    {
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxVictory);
        winPopup.Setup(data, onClosed);
        winPopup.Show();
    }

    public void ShowLosePopup(Action onRestart = null, Action onRevive = null)
    {
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxDefeat);
        losePopup.Setup(onRestart, onRevive);
        losePopup.Show();
    }

    public void ShowTreasurePopup(Action onClosed = null)
    {
        if (treasurePopup == null) return;
        
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxPopup);
        treasurePopup.Setup(onClosed);
        treasurePopup.Show();
    }

    public void ShowSettingPopup()
    {
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxPopup);
        settingPopup.Show();
    }
}