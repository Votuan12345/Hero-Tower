using System;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class SettingPopup : PopupUI
{
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider soundSlider;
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
        ConfigureSlider(soundSlider);
        ConfigureSlider(musicSlider);

        if (soundSlider != null) soundSlider.onValueChanged.AddListener(OnSoundChanged);
        if (musicSlider != null) musicSlider.onValueChanged.AddListener(OnMusicChanged);
        if (vibrateButton != null) vibrateButton.OnValueChanged += OnVibrateChanged;
    }

    private static void ConfigureSlider(Slider slider)
    {
        if (slider == null) return;

        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
    }

    private void UnregisterEvents()
    {
        if (soundSlider != null) soundSlider.onValueChanged.RemoveListener(OnSoundChanged);
        if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(OnMusicChanged);
        if (vibrateButton != null) vibrateButton.OnValueChanged -= OnVibrateChanged;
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
        
        if (soundSlider != null) soundSlider.SetValueWithoutNotify(PlayerData.SoundVolume);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(PlayerData.MusicVolume);
        if (vibrateButton != null) vibrateButton.SetStateWithoutNotify(PlayerData.IsVibrateOn);
        
        base.Show(callback);
    }

    #region Callbacks

    private void OnSoundChanged(float volume)
    {
        AudioManager.Instance.SetSound(volume);
        DataManager.Instance.SavePlayerData();
    }

    private void OnMusicChanged(float volume)
    {
        AudioManager.Instance.SetMusic(volume);
        DataManager.Instance.SavePlayerData();
    }

    private void OnVibrateChanged(bool isOn)
    {
        ButtonSfx();
        PlayerData.IsVibrateOn = isOn;
        DataManager.Instance.SavePlayerData();
        //GameManager.Instance.VibrationManager.VibateChanged(isOn);
    }

    #endregion
}
