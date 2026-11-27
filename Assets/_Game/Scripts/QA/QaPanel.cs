using HeroTower.Core;
using HeroTower.Events;
using HeroTower.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QaPanel : PopupUI
{
    [Header("Currency")]
    [SerializeField] private TMP_InputField currencyAmountInput;
    [SerializeField] private Button addCurrencyButton;
    [SerializeField] private Button subtractCurrencyButton;

    [Header("Unlock")]
    [SerializeField] private Toggle unlockAllToggle;

    [Header("Keys")]
    [SerializeField] private Button setKey0Button;
    [SerializeField] private Button setKey1Button;
    [SerializeField] private Button setKey2Button;
    [SerializeField] private Button setKey3Button;

    [Header("Pet")]
    [SerializeField] private HeroTower.Pet.PetDatabaseSO petDatabase;
    [SerializeField] private Button unlockAllPetsButton;
    [SerializeField] private Button resetPetsButton;

    [Header("Hero")]
    [SerializeField] private HeroTower.Hero.HeroDatabaseSO heroDatabase;
    [SerializeField] private Button unlockAllHeroesButton;
    [SerializeField] private Button resetHeroesButton;

    [Header("Level - Home Mode")]
    [SerializeField] private GameObject homeLevelControlsRoot;
    [SerializeField] private TMP_InputField homeLevelInput;
    [SerializeField] private Button homeGoToLevelButton;
    [SerializeField] private Button homeSkipLevelButton;
    [SerializeField] private Button homeTurnBackLevelButton;
    [SerializeField] private HomePanel homePanelRef;

    [Header("Level - Game Mode")]
    [SerializeField] private GameObject gameLevelControlsRoot;
    [SerializeField] private TMP_InputField gameLevelInput;
    [SerializeField] private Button gameGoToLevelButton;
    [SerializeField] private Button gameSkipLevelButton;
    [SerializeField] private Button gameRestartLevelButton;

#if UNITY_IOS
    private void OnEnable() => gameObject.SetActive(false);
#else
    protected override void Awake()
    {
        base.Awake();

        addCurrencyButton?.onClick.AddListener(OnClickAddCurrency);
        subtractCurrencyButton?.onClick.AddListener(OnClickSubtractCurrency);
        unlockAllToggle?.onValueChanged.AddListener(OnUnlockAllToggleChanged);

        setKey0Button?.onClick.AddListener(() => QaToolController.SetKeyCollected(0));
        setKey1Button?.onClick.AddListener(() => QaToolController.SetKeyCollected(1));
        setKey2Button?.onClick.AddListener(() => QaToolController.SetKeyCollected(2));
        setKey3Button?.onClick.AddListener(() => QaToolController.SetKeyCollected(3));

        homeGoToLevelButton?.onClick.AddListener(OnClickHomeGoToLevel);
        homeSkipLevelButton?.onClick.AddListener(OnClickHomeSkipLevel);
        homeTurnBackLevelButton?.onClick.AddListener(OnClickHomeTurnBackLevel);

        gameGoToLevelButton?.onClick.AddListener(OnClickGameGoToLevel);
        gameSkipLevelButton?.onClick.AddListener(OnClickGameSkipLevel);
        gameRestartLevelButton?.onClick.AddListener(OnClickGameRestartLevel);

        if (unlockAllPetsButton != null) unlockAllPetsButton.onClick.AddListener(OnClickUnlockAllPets);
        if (resetPetsButton != null) resetPetsButton.onClick.AddListener(() => DataManager.Instance?.ResetPetsDebug());
        if (unlockAllHeroesButton != null) unlockAllHeroesButton.onClick.AddListener(OnClickUnlockAllHeroes);
        if (resetHeroesButton != null) resetHeroesButton.onClick.AddListener(() => DataManager.Instance?.ResetHeroesDebug());
    }

    private void OnClickUnlockAllHeroes()
    {
        if (heroDatabase == null || DataManager.Instance == null) return;

        foreach (var hero in heroDatabase.Heroes)
            if (hero != null && hero != heroDatabase.Default) DataManager.Instance.UnlockHero(hero.heroId);
    }

    private void OnClickUnlockAllPets()
    {
        if (petDatabase == null || DataManager.Instance == null) return;

        foreach (var pet in petDatabase.Pets)
            if (pet != null) DataManager.Instance.UnlockPet(pet.petId);
    }

    private void OnEnable()
    {
        if (!QaToolController.IsEnabled)
        {
            gameObject.SetActive(false);
            return;
        }

        unlockAllToggle?.SetIsOnWithoutNotify(QaToolController.IsForceUnlockAllActive);

        RefreshLevelModeControls();
        RefreshHomeLevelInputValue();
    }

    private void RefreshLevelModeControls()
    {
        bool isLevelActive = GameManager.Instance != null && GameManager.Instance.IsLevelActive;

        if (homeLevelControlsRoot != null) homeLevelControlsRoot.SetActive(!isLevelActive);
        if (gameLevelControlsRoot != null) gameLevelControlsRoot.SetActive(isLevelActive);
    }

    private void RefreshHomeLevelInputValue()
    {
        if (homeLevelInput == null || DataManager.Instance == null) return;
        homeLevelInput.SetTextWithoutNotify((DataManager.Instance.PlayerData.CurrentLevelId + 1).ToString());
    }

    private void OnClickAddCurrency() => ApplyCurrencyDelta(1);
    private void OnClickSubtractCurrency() => ApplyCurrencyDelta(-1);

    private void ApplyCurrencyDelta(int sign)
    {
        if (currencyAmountInput == null || !int.TryParse(currencyAmountInput.text, out var amount))
            return;

        QaToolController.AddCurrency(sign * Mathf.Abs(amount));
    }

    private void OnUnlockAllToggleChanged(bool isOn) => QaToolController.SetForceUnlockAll(isOn);

    private void OnClickHomeGoToLevel()
    {
        if (TryParseLevelInput(homeLevelInput, out var levelId))
            ApplyHomeLevelChange(levelId);
    }

    private void OnClickHomeSkipLevel()
        => ApplyHomeLevelChange((DataManager.Instance?.PlayerData.CurrentLevelId ?? 0) + 1);

    private void OnClickHomeTurnBackLevel()
        => ApplyHomeLevelChange(Mathf.Max(0, (DataManager.Instance?.PlayerData.CurrentLevelId ?? 0) - 1));

    private void ApplyHomeLevelChange(int levelId)
    {
        levelId = Mathf.Max(0, levelId);
        DataManager.Instance?.SetCurrentLevel(levelId);
        homePanelRef?.SetLevelTxt(levelId);
        RefreshHomeLevelInputValue();

        EventBus<QaChangeLevelEvent>.Raise(new QaChangeLevelEvent
        {
            LevelId = levelId
        });
    }

    private void OnClickGameGoToLevel()
    {
        if (TryParseLevelInput(gameLevelInput, out var levelId))
            QaToolController.GoToLevel(levelId);
    }

    private void OnClickGameSkipLevel() => QaToolController.SkipLevel();
    private void OnClickGameRestartLevel() => QaToolController.RestartLevel();

    private static bool TryParseLevelInput(TMP_InputField input, out int levelId)
    {
        levelId = 0;
        if (input == null || !int.TryParse(input.text, out var displayLevel))
            return false;

        levelId = Mathf.Max(0, displayLevel - 1);
        return true;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        addCurrencyButton?.onClick.RemoveListener(OnClickAddCurrency);
        subtractCurrencyButton?.onClick.RemoveListener(OnClickSubtractCurrency);
        unlockAllToggle?.onValueChanged.RemoveListener(OnUnlockAllToggleChanged);

        homeGoToLevelButton?.onClick.RemoveListener(OnClickHomeGoToLevel);
        homeSkipLevelButton?.onClick.RemoveListener(OnClickHomeSkipLevel);
        homeTurnBackLevelButton?.onClick.RemoveListener(OnClickHomeTurnBackLevel);

        gameGoToLevelButton?.onClick.RemoveListener(OnClickGameGoToLevel);
        gameSkipLevelButton?.onClick.RemoveListener(OnClickGameSkipLevel);
        gameRestartLevelButton?.onClick.RemoveListener(OnClickGameRestartLevel);
    }
#endif
}