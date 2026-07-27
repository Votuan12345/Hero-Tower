using System;
using HeroTower.Core;
using HeroTower.UI;
using UnityEngine;

public class UIManager : Singleton<UIManager>
{
    [Header("Canvases")]
    [SerializeField] private HomePanel homeUI;
    [SerializeField] private InGameUI gameplayUI;
    [SerializeField] private GameObject popupUI;
    [SerializeField] private RectTransform tutorialPanel;
    
    [Header("Popups")]
    [SerializeField] private WinPopup winPopup;
    [SerializeField] private LosePopup losePopup;
    [SerializeField] private TreasurePopup treasurePopup;
    [SerializeField] private SettingPopup settingPopup;
    [SerializeField] private FadeUI fadeUI;
    [SerializeField] private GameObject loadingLevel;
    [SerializeField] private CurrencyDisplay currencyDisplay;
    [SerializeField] private KeyDisplay keyDisplay;
    
    public FadeUI FadeUI => fadeUI;
    public InGameUI InGameUI => gameplayUI;
    public GameObject LoadingLevel => loadingLevel;
    public CurrencyDisplay CurrencyDisplay => currencyDisplay;
    public KeyDisplay KeyDisplay => keyDisplay;
    
    private Vector2 _currencyRectPosition;
    
    protected override void Awake()
    {
        base.Awake();
        
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        // Init
        treasurePopup.Init();
        
        if(!popupUI.activeSelf) popupUI.SetActive(true);
        if(!tutorialPanel.gameObject.activeSelf) tutorialPanel.gameObject.SetActive(true);
        if(!currencyDisplay.gameObject.activeSelf) currencyDisplay.gameObject.SetActive(true);
        
        if(fadeUI.gameObject.activeSelf) fadeUI.gameObject.SetActive(false);
        HideLoadingLevel();
        
        // Show
        ShowHome();
    }

    // ─── Canvas control ──────────────────────────────────────────────────────
    public void ShowHome()
    {
        HideLoadingLevel();
        homeUI.SetLevelTxt(DataManager.Instance.PlayerData.CurrentLevelId);
        homeUI.gameObject.SetActive(true);
        gameplayUI.SetIntroMode(false);
        gameplayUI.gameObject.SetActive(false);
    }

    public void ShowGameplay(bool hideLoading = true)
    {
        if (hideLoading)
            HideLoadingLevel();

        homeUI.gameObject.SetActive(false);
        gameplayUI.SetIntroMode(false);
        gameplayUI.gameObject.SetActive(true);
    }

    // ─── Popups ──────────────────────────────────────────────────────────────
    public void ShowWinPopup(WinData data, Action onClosed = null)
    {
        winPopup.Setup(data, () =>
        {
            onClosed?.Invoke();
        });
        winPopup.Show();
    }

    public void ShowLosePopup(Action onRestart = null, Action onRevive = null, bool canRevive = true)
    {
        int index = AudioManager.Instance.PlaySFXStoppable(AudioManager.Instance.sfxDefeat);
        losePopup.Setup(onRestart, onRevive, canRevive, () =>
        {
            AudioManager.Instance.StopSfx(index);
        });
        losePopup.Show();
    }

    public void ShowTreasurePopup(Action onClosed = null)
    {
        if (treasurePopup == null) return;
        
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxPopup);
        treasurePopup.Setup(() =>
        {
            onClosed?.Invoke();
        });
        treasurePopup.Show();
    }

    public void ShowSettingPopup()
    {
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxPopup);
        settingPopup.Show();
    }

    public void ShowLoadingLevel()
    {
        if(loadingLevel == null) return;
        
        loadingLevel.SetActive(true);
    }

    public void HideLoadingLevel()
    {
        if(loadingLevel == null) return;
        
        loadingLevel.SetActive(false);
    }
}
