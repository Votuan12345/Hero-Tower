using System;
using System.Collections.Generic;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Level;
using HeroTower.Relic;
using HeroTower.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : Singleton<UIManager>, ILevelLoadingPresenter, IRelicChoosePresenter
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

    [Header("QA Panel")]
    [SerializeField] private QaPanel qaPanel;
    [SerializeField] private Button qaReentryButton;

    [Header("Ads Offer")]
    [SerializeField] private RemoveAdsOfferPopup removeAdsOfferPopup;
    [SerializeField] private VideoMeterOfferPopup videoMeterOfferPopup;

    [Header("Shop")]
    [SerializeField] private ShopPopup shopPopup;
    [SerializeField] private CoinShopPopup coinShopPopup;
    [SerializeField] private PetSelectPopup petSelectPopup;
    [SerializeField] private HeroSelectPopup heroSelectPopup;

    [Header("Rate")]
    [SerializeField] private RatePopup ratePopup;

    [Header("Relic")]
    [SerializeField] private RelicChoosePopup relicChoosePopup;
    [SerializeField] private RelicBookPanel relicBookPanel;

    [Header("Multi-Phase")]
    [SerializeField] private PhaseStartBannerUI phaseStartBanner;
    [SerializeField] private BattleStartBannerUI battleStartBanner;

    public FadeUI FadeUI => fadeUI;
    public InGameUI InGameUI => gameplayUI;
    public GameObject LoadingLevel => loadingLevel;
    public CurrencyDisplay CurrencyDisplay => currencyDisplay;
    public KeyDisplay KeyDisplay => keyDisplay;
    public QaPanel QaPanel => qaPanel;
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

        GameManager.Instance?.SetScreenFader(fadeUI);
        GameManager.Instance?.HudGate.SetPresenter(gameplayUI);
        GameManager.Instance?.SetLevelLoadingPresenter(this);
        GameManager.Instance?.SetPhaseBannerPresenter(phaseStartBanner);
        GameManager.Instance?.SetBattleStartPresenter(battleStartBanner);
        RelicManager.Instance?.SetChoosePresenter(this);
    }

    void ILevelLoadingPresenter.ShowLoading(int levelId) => ShowLoadingLevel(levelId);
    void ILevelLoadingPresenter.HideLoading() => HideLoadingLevel();
    void ILevelLoadingPresenter.ShowGameplayScreen() => ShowGameplay(hideLoading: false);

    private void OnEnable()
    {
        EventBus<HomeEnteredEvent>.Subscribe(HandleHomeEntered);
        EventBus<LevelLoadCanceledEvent>.Subscribe(HandleLevelLoadCanceled);
        EventBus<RemoveAdsOfferRequestedEvent>.Subscribe(HandleRemoveAdsOfferRequested);
    }

    private void OnDisable()
    {
        EventBus<HomeEnteredEvent>.Unsubscribe(HandleHomeEntered);
        EventBus<LevelLoadCanceledEvent>.Unsubscribe(HandleLevelLoadCanceled);
        EventBus<RemoveAdsOfferRequestedEvent>.Unsubscribe(HandleRemoveAdsOfferRequested);
    }

    private void HandleHomeEntered(HomeEnteredEvent evt) => ShowHome();

    private void HandleLevelLoadCanceled(LevelLoadCanceledEvent evt) => HideLoadingLevel();

    // Đang mở rồi (vd. inter GoHome → popup, rồi vào Home) thì không mở chồng.
    private void HandleRemoveAdsOfferRequested(RemoveAdsOfferRequestedEvent evt)
    {
        if (removeAdsOfferPopup == null || removeAdsOfferPopup.IsShowing) return;
        ShowAdsOfferPopup(AdsOfferType.RemoveAds);
    }

    private void Start()
    {
        treasurePopup.Init();
        
        if(!popupUI.activeSelf) popupUI.SetActive(true);
        if(!tutorialPanel.gameObject.activeSelf) tutorialPanel.gameObject.SetActive(true);
        if(!currencyDisplay.gameObject.activeSelf) currencyDisplay.gameObject.SetActive(true);
        if(!rewardCollector.gameObject.activeSelf) rewardCollector.gameObject.SetActive(true);

        if (fadeUI.gameObject.activeSelf) fadeUI.gameObject.SetActive(false);
        HideLoadingLevel();
        
        ShowHome();

        if (qaReentryButton != null)
        {
            qaReentryButton.gameObject.SetActive(QaToolController.IsEnabled);
            qaReentryButton.onClick.AddListener(OnClickQaReentry);
        }

        HideQaPanel();
        ShowDisplayUIRoot();
    }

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


    public void ShowHome()
    {
        HideLoadingLevel();
        ShowDisplayUIRoot();

        ResetDisplay();
        gameplayUI?.RewardKeyDisplay?.ResetForReuse();

        homeUI.SetLevelTxt(DataManager.Instance.PlayerData.CurrentLevelId);
        homeUI.gameObject.SetActive(true);

        gameplayUI.ShowGameplayLayoutImmediate();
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
        gameplayUI.ShowGameplayLayoutImmediate();
        gameplayUI.gameObject.SetActive(true);
    }

    public void ShowWinPopup(WinData data, Action onClosed = null, Action onShown = null, Action onMultiplyClicked = null)
    {
        winPopup.Setup(data, () =>
        {
            onClosed?.Invoke();
        }, onMultiplyClicked);

        ResetDisplay();
        winPopup.Show(onShown);
    }

    public void ShowLosePopup(Action onRestart = null, Action onRevive = null, bool canRevive = true,
        bool showPrincess = false)
    {
        int index = AudioManager.Instance.PlaySFXStoppable(AudioManager.Instance.sfxDefeat);
        losePopup.Setup(onRestart, onRevive, canRevive, () =>
        {
            AudioManager.Instance.StopSfx(index);
            SetDisplayInGame();
        }, showPrincess);

        ResetDisplay();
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

    bool IRelicChoosePresenter.Show(IReadOnlyList<RelicCardData> cards, RerollOption reroll, int coinCost,
        Action<int> onPick, Action onReroll)
    {
        if (relicChoosePopup == null) return false;

        AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxPopup);
        relicChoosePopup.Setup(cards, reroll, coinCost, onPick, onReroll);
        relicChoosePopup.Show();
        return true;
    }

    void IRelicChoosePresenter.Refresh(IReadOnlyList<RelicCardData> cards, RerollOption reroll) =>
        relicChoosePopup?.Refresh(cards, reroll);

    void IRelicChoosePresenter.Hide()
    {
        if (relicChoosePopup == null) return;
        relicChoosePopup.Hide();
    }

    public void ShowRelicBook()
    {
        if (relicBookPanel == null) return;

        AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxPopup);
        relicBookPanel.Show();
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

    public void ShowQaPanel()
    {
        if(qaPanel == null) return;
        
        qaPanel.Show();
    }

    public void HideQaPanel()
    {
        if(qaPanel == null) return;
        
        qaPanel.Hide();
    }

    private void OnClickQaReentry() => ShowQaPanel();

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

    public void ShowShop(ShopTab tab)
    {
        if (shopPopup != null) shopPopup.ShowTab(tab);
    }

    public void ShowCoinShopPopup()
    {
        // Chỉ được gọi từ nút "+" trong màn chơi: không cho sang tab Pet vì pet chỉ áp dụng từ màn sau.
        if (shopPopup != null) shopPopup.ShowTab(ShopTab.Coins, allowTabSwitch: false);
        else coinShopPopup?.Show();
    }

    public void ShowPetSelectPopup()
    {
        if (shopPopup != null) shopPopup.ShowTab(ShopTab.Pet);
        else if (petSelectPopup != null) petSelectPopup.Show();
    }

    public void ShowHeroSelectPopup()
    {
        if (heroSelectPopup != null) heroSelectPopup.Show();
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
