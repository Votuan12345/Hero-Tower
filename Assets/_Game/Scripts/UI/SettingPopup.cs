using System;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class SettingPopup : PopupUI
{
    [SerializeField] private SettingsButton musicButton;
    [SerializeField] private SettingsButton soundButton;
    [SerializeField] private SettingsButton vibrateButton;
    [SerializeField] private TextMeshProUGUI versionTxt;

    private PlayerData PlayerData => DataManager.Instance.PlayerData;

    protected override void Start()
    {
        base.Start();
        
        RegisterEvents();

        versionTxt.SetText("Version " + Application.version);
        exitButton.onClick.AddListener(OnClickExit);
    }
    
    protected override void OnDestroy()
    {
        base.OnDestroy();
        UnregisterEvents();
    }

    private void RegisterEvents()
    {
        soundButton.OnValueChanged += OnSoundChanged;
        musicButton.OnValueChanged += OnMusicChanged;
        vibrateButton.OnValueChanged += OnVibrateChanged;
    }

    private void UnregisterEvents()
    {
        soundButton.OnValueChanged -= OnSoundChanged;
        musicButton.OnValueChanged -= OnMusicChanged;
        vibrateButton.OnValueChanged -= OnVibrateChanged;
    }

    private void OnClickExit()
    {
        ButtonSfx();
        Hide();
    }

    private void ButtonSfx()
    {
        AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxButton);
    }

    public override void Show(Action callback = null)
    {
        AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxPopup);
        
        soundButton.SetState(PlayerData.IsSoundOn);
        musicButton.SetState(PlayerData.IsMusicOn);
        vibrateButton.SetState(PlayerData.IsVibrateOn);
        
        base.Show(callback);
    }

    #region Callbacks

    private void OnSoundChanged(bool isOn)
    {
        ButtonSfx();
        AudioManager.Instance.SetSound(isOn);
    }

    private void OnMusicChanged(bool isOn)
    {
        ButtonSfx();
        AudioManager.Instance.SetMusic(isOn);
    }

    private void OnVibrateChanged(bool isOn)
    {
        ButtonSfx();
        //GameManager.Instance.VibrationManager.VibateChanged(isOn);
    }

    #endregion
}