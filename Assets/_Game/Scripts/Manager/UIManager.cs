using System;
using HeroTower.Core;
using HeroTower.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
    [SerializeField] private GameObject disPlayUIRoot;
    [SerializeField] private CurrencyDisplay currencyDisplay;
    [SerializeField] private KeyDisplay keyDisplay;
    [SerializeField] private RewardCollector rewardCollector;
    [SerializeField] private ThemeProgressBar loadingThemeProgressBar;
    [SerializeField] private TextMeshProUGUI loadingLevelTxt;

    [Header("Hack Panel")]
    [SerializeField] private HackPanel hackPanel;
    [SerializeField] private Button hackReentryButton;

    [Header("Ads Offer")]
    [SerializeField] private RemoveAdsOfferPopup removeAdsOfferPopup;
    [SerializeField] private VideoMeterOfferPopup videoMeterOfferPopup;

    [Header("Rate")]
    [SerializeField] private RatePopup ratePopup;

    public FadeUI FadeUI => fadeUI;
    public InGameUI InGameUI => gameplayUI;
    public GameObject LoadingLevel => loadingLevel;
    public CurrencyDisplay CurrencyDisplay => currencyDisplay;
    public KeyDisplay KeyDisplay => keyDisplay;
    public HackPanel HackPanel => hackPanel;
    public RewardCollector RewardCollector => rewardCollector;

    private Vector2 _currencyRectPosition;
    private RectTransform _currencyRect;
    [SerializeField] private Vector2 currencyGameplayPosition;

    protected override void Awake()
    {
        base.Awake();
        
        DontDestroyOnLoad(gameObject);

        _currencyRect = currencyDisplay.GetComponent<RectTransform>();
        _currencyRectPosition = _currencyRect.anchoredPosition;
    }

    private void Start()
    {
        // Init
        treasurePopup.Init();
        
        if(!popupUI.activeSelf) popupUI.SetActive(true);
        if(!tutorialPanel.gameObject.activeSelf) tutorialPanel.gameObject.SetActive(true);
        if(!currencyDisplay.gameObject.activeSelf) currencyDisplay.gameObject.SetActive(true);
        if(!rewardCollector.gameObject.activeSelf) rewardCollector.gameObject.SetActive(true);

        if (fadeUI.gameObject.activeSelf) fadeUI.gameObject.SetActive(false);
        HideLoadingLevel();
        
        // Show
        ShowHome();

        // Hack
        if (hackReentryButton != null)
        {
            hackReentryButton.gameObject.SetActive(HackDebugController.IsEnabled);
            hackReentryButton.onClick.AddListener(OnClickHackReentry);
        }

        HideHackPanel();
        ShowDisplayUIRoot();
    }

    // 
    private void SetDisplayInGame()
    {
        if (_currencyRect != null)
        {
            _currencyRect.anchoredPosition = currencyGameplayPosition;
        }

        if(keyDisplay != null && keyDisplay.gameObject.activeSelf)
        {
            keyDisplay.gameObject.SetActive(false);
        }
    }

    private void ResetDisplay()
    {
        if (_currencyRect != null)
        {
            _currencyRect.anchoredPosition = _currencyRectPosition;
        }

        if (keyDisplay != null && !keyDisplay.gameObject.activeSelf)
        {
            keyDisplay.gameObject.SetActive(true);
        }
    }


    // ─── Canvas control ──────────────────────────────────────────────────────
    public void ShowHome()
    {
        HideLoadingLevel();
        ShowDisplayUIRoot();

        ResetDisplay();
        gameplayUI?.RewardKeyDisplay?.ResetForReuse();

        homeUI.SetLevelTxt(DataManager.Instance.PlayerData.CurrentLevelId);
        homeUI.gameObject.SetActive(true);

        gameplayUI.SetIntroMode(false);
        gameplayUI.gameObject.SetActive(false);
    }

    public void ShowGameplay(bool hideLoading = true)
    {
        if (hideLoading)
            HideLoadingLevel();

        ShowDisplayUIRoot();

        SetDisplayInGame();
        gameplayUI?.RewardKeyDisplay?.ResetForReuse();

        homeUI.gameObject.SetActive(false);
        gameplayUI.SetIntroMode(false);
        gameplayUI.gameObject.SetActive(true);
    }

    // ─── Popups ──────────────────────────────────────────────────────────────
    public void ShowWinPopup(WinData data, Action onClosed = null, Action onShown = null, Action onMultiplyClicked = null)
    {
        winPopup.Setup(data, () =>
        {
            onClosed?.Invoke();
        }, onMultiplyClicked);

        ResetDisplay();
        winPopup.Show(onShown);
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

        ResetDisplay();
        treasurePopup.Show();
    }

    public void ShowSettingPopup()
    {
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxPopup);
        settingPopup.Show();
    }

    public void ShowLoadingLevel(int levelId)
    {
        if (loadingLevel == null) return;

        loadingLevel.SetActive(true);
        if(loadingLevelTxt != null)
            loadingLevelTxt.SetText("Level " + (levelId+1));

        if (loadingThemeProgressBar != null)
        {
            loadingThemeProgressBar.Refresh(levelId);
            loadingThemeProgressBar.EnterProgressTween();
        }
    }

    public void HideLoadingLevel()
    {
        if(loadingLevel == null) return;
        
        loadingLevel.SetActive(false);
    }

    public void ShowDisplayUIRoot()
    {
        if(disPlayUIRoot == null || disPlayUIRoot.activeSelf) return;
        
        disPlayUIRoot.SetActive(true);
    }

    public void HideDisplayUIRoot()
    {
        if(disPlayUIRoot == null || !disPlayUIRoot.activeSelf) return;
        
        disPlayUIRoot.SetActive(false);
    }

    public void ShowHackPanel()
    {
        if(hackPanel == null) return;
        
        hackPanel.Show();
    }

    public void HideHackPanel()
    {
        if(hackPanel == null) return;
        
        hackPanel.Hide();
    }

    private void OnClickHackReentry() => ShowHackPanel();

    public void ShowAdsOfferPopup(AdsOfferType type, Action onClosed = null)
    {
        switch (type)
        {
            case AdsOfferType.RemoveAds:
                removeAdsOfferPopup?.Setup(onClosed);
                removeAdsOfferPopup?.Show();
                break;
            case AdsOfferType.VideoMeter:
                videoMeterOfferPopup?.Setup(onClosed);
                videoMeterOfferPopup?.Show();
                break;
        }
    }

    public bool ShowRatePopup(int level, Action onClosed = null)
    {
        if (ratePopup == null) return false;

        AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxPopup);
        ratePopup.Setup(level, onClosed);
        ratePopup.Show();
        return true;
    }
}
