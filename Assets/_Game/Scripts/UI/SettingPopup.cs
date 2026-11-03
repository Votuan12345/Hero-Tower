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
    [SerializeField] private Button restorePurchaseButton;

    private PlayerData PlayerData => DataManager.Instance.PlayerData;

    // Restore Purchases chỉ cần cho iOS (Apple bắt buộc); bật thêm trong Editor để test.
#if UNITY_EDITOR || UNITY_IOS
    private const bool ShowRestorePurchaseButton = true;
#else
    private const bool ShowRestorePurchaseButton = false;
#endif

    protected void Start()
    {
        RegisterEvents();

        versionTxt.SetText("Version " + Application.version);

        if (restorePurchaseButton != null)
            restorePurchaseButton.gameObject.SetActive(ShowRestorePurchaseButton);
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
        if (restorePurchaseButton != null) restorePurchaseButton.onClick.AddListener(OnClickRestorePurchase);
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
        if (restorePurchaseButton != null) restorePurchaseButton.onClick.RemoveListener(OnClickRestorePurchase);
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
    }

    private void OnMusicChanged(float volume)
    {
        AudioManager.Instance.SetMusic(volume);
    }

    private void OnVibrateChanged(bool isOn)
    {
        AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxButton);
        DataManager.Instance?.SetVibrate(isOn);
    }

    private void OnClickRestorePurchase()
    {
        AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxButton);

        IAPManager.Instance.RestorePurchases();
    }

    #endregion
}
