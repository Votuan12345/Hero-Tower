using System;
using System.Collections.Generic;
using DG.Tweening;
using HeroTower.Booster;
using HeroTower.Core;
using HeroTower.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Cysharp.Threading.Tasks;
using HeroTower.Shared;
using Cysharp.Text;

namespace HeroTower.UI
{
    public class InGameUI : MonoBehaviour
    {
        [SerializeField] private Button homeButton;
        [SerializeField] private Button replayButton;
        [SerializeField] private Button skipIntroButton;
        [SerializeField] private KeyDisplay rewardKeyDisplay;
        [SerializeField] private Button skipLeverFocusButton;
        [SerializeField] private BoosterBar boosterBar;

        [Header("Relic")]
        [SerializeField] private RelicTabButton relicTabButton;
        [SerializeField] private CurrentRelicsPanel currentRelicsPanel;
        [SerializeField] private RelicIconFlyView relicIconFlyView;
        [Tooltip("Đặt dưới InGameUI để bị khoá chung với Home/Replay khi Win/Lose.")]
        [SerializeField] private Button relicBookButton;
        
        [Header("Objective")]
        [SerializeField] private RectTransform objectiveRoot;
        [SerializeField] private List<LevelObjectiveView> objectiveViews = new();

        [Header("Countdown")]
        [SerializeField] private TextMeshProUGUI levelText; 
        [SerializeField] private TextMeshProUGUI countdownText;
        [SerializeField] private GameObject countdownRoot;
        [SerializeField] private float countdownTickInterval = 1f;

        [Header("Enter Tween")] [SerializeField]
        private CanvasGroup interactionCanvasGroup;

        [SerializeField] private float sideButtonOffset = 160f;
        [SerializeField] private float buttonEnterDuration = 0.32f;
        [SerializeField] private float objectViewDuration = 0.3f;
        [SerializeField] private float boosterEnterDelay = 0.08f;
        [SerializeField] private float themeProgressEnterDelay = 0.04f;
        [SerializeField] private float buttonEnterDelay = 0.04f;
        [SerializeField] private Ease buttonEnterEase = Ease.OutSine;
        [SerializeField] private Ease objectViewEase = Ease.OutSine;
        
        [SerializeField] private Color countdownNormalColor = Color.white;
        [SerializeField] private Color countdownWarningColor = Color.red;
        [SerializeField] private float countdownBlinkDuration = 0.3f;
        [SerializeField] private int countdownWarningThreshold = 10;

        [Header("Marketing Hidden")]
        [SerializeField] private Button hiddenUIButton;
        [SerializeField] private List<GameObject> cleanModeHideRoots = new();

        private RectTransform _homeButtonRect;
        private RectTransform _replayButtonRect;
        private Vector2 _homeButtonPosition;
        private Vector2 _replayButtonPosition;
        private Sequence _enterSequence;
        private bool _layoutCached;
        private WorldCounter _levelCountdown;
        private Tween _countdownBlinkTween;
        private bool _countdownBlinking;
        private Vector3 _objectiveRootBaseScale;
        private bool _isHiddenUI = false;

        private void Awake()
        {
            CacheLayout();
        }

        private void OnEnable()
        {
            EventBus<LevelStartedEvent>.Subscribe(OnLevelStarted);
            EventBus<PhaseStartedEvent>.Subscribe(OnPhaseStarted);
            EventBus<RelicSystemStateChangedEvent>.Subscribe(OnRelicSystemStateChanged);

            SetRelicBookButtonVisible(RelicManager.Instance != null && RelicManager.Instance.IsSystemEnabled);
        }

        private void OnDisable()
        {
            EventBus<LevelStartedEvent>.Unsubscribe(OnLevelStarted);
            EventBus<PhaseStartedEvent>.Unsubscribe(OnPhaseStarted);
            EventBus<RelicSystemStateChangedEvent>.Unsubscribe(OnRelicSystemStateChanged);
            StopCountdown();
            StopCountdownBlink();
        }

        private void Start()
        {
            if (homeButton != null)
                homeButton.onClick.AddListener(OnClickHome);

            if (replayButton != null)
                replayButton.onClick.AddListener(OnClickReplay);

            if (skipIntroButton != null)
            {
                skipIntroButton.onClick.AddListener(OnClickSkipIntro);
            }

            if (hiddenUIButton != null)
            {
                hiddenUIButton.gameObject.SetActive(QaToolController.IsEnabled);
                hiddenUIButton.onClick.AddListener(OnClickHiddenUI);
            }

            if (skipLeverFocusButton != null)
            {
                skipLeverFocusButton.gameObject.SetActive(false);
                skipLeverFocusButton.onClick.AddListener(OnClickSkipLeverFocus);
            }

            if (relicBookButton != null)
                relicBookButton.onClick.AddListener(OnClickRelicBook);
        }

        // GD: level dưới 2 phase không có relic → ẩn nút Book.
        private void OnRelicSystemStateChanged(RelicSystemStateChangedEvent evt) => SetRelicBookButtonVisible(evt.Enabled);

        private void SetRelicBookButtonVisible(bool visible)
        {
            if (relicBookButton != null)
                relicBookButton.gameObject.SetActive(visible);
        }

        // Không mở khi popup chọn relic đang hiện (tránh chồng popup).
        private void OnClickRelicBook()
        {
            var relics = RelicManager.Instance;
            if (relics == null || !relics.IsSystemEnabled || relics.IsPopupOpen) return;

            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            UIManager.Instance?.ShowRelicBook();
        }

        private void OnClickHome()
        {
            GameManager.Instance.ShowAdsInter("GoHome_Level");
            GameManager.Instance.GoHome();
        }

        private void OnClickReplay()
        {
            GameManager.Instance.ShowAdsInter("Replay_Level");
            GameManager.Instance.RestartLevel();
        }

        private void OnClickSkipIntro()
        {
            GameManager.Instance.SkipIntro();
        }

        private void OnClickSkipLeverFocus() 
        {
            GameManager.Instance.SkipLeverCameraFocus();
        }

        private void OnClickHiddenUI()
        {
            _isHiddenUI = !_isHiddenUI;
            SetMarketingCleanMode(_isHiddenUI);
        }

        public void ResetHiddenWhenLoadLevel()
        {
            _isHiddenUI = false; 
            SetMarketingCleanMode(_isHiddenUI);
        }

        public void SetMarketingCleanMode(bool hidden)
        {
            foreach (var go in cleanModeHideRoots)
            {
                if (go != null) go.SetActive(!hidden);
            }

            EventBus<MarketingCleanModeChangedEvent>.Raise(new MarketingCleanModeChangedEvent { Hidden = hidden });
        }

        public Tween SetIntroMode(bool active, bool playEnterTween = false, bool enableHudInputOnComplete = true)
        {
            if (active)
            {
                KillEnterTween();
                SetHudInputEnabled(true);
                SetGameplayControlsImmediate(false);

                if (skipIntroButton != null)
                    skipIntroButton.gameObject.SetActive(true);

                return null;
            }

            if (skipIntroButton != null)
                skipIntroButton.gameObject.SetActive(false);

            if (playEnterTween)
            {
                return PlayEnterTween(enableHudInputOnComplete);
            }
            else
            {
                KillEnterTween();
                SetHudInputEnabled(enableHudInputOnComplete);
                SetGameplayControlsImmediate(true);
                return null;
            }
        }

        public void SetIntroFadeMode()
        {
            KillEnterTween();
            SetHudInputEnabled(false);
            SetGameplayControlsImmediate(false);

            if (skipIntroButton != null)
                skipIntroButton.gameObject.SetActive(false);
        }

        public Tween PlayEnterTween(bool enableHudInputOnComplete = true)
        {
            CacheLayout();
            KillEnterTween();
            SetHudInputEnabled(false);

            if (skipIntroButton != null)
                skipIntroButton.gameObject.SetActive(false);

            PrepareButtonForEnter(homeButton, _homeButtonRect, _homeButtonPosition, -1f);
            PrepareButtonForEnter(replayButton, _replayButtonRect, _replayButtonPosition, 1f);
            boosterBar?.PrepareEnterTweenHidden();
            PrepareObjectViewForEnter();
            
            _enterSequence = DOTween.Sequence()
                .SetUpdate(true)
                .SetLink(gameObject);
            AddButtonEnterTween(_enterSequence, _homeButtonRect, _homeButtonPosition, buttonEnterDelay);
            AddButtonEnterTween(_enterSequence, _replayButtonRect, _replayButtonPosition, buttonEnterDelay);
            AddObjectViewEnterTween(_enterSequence, objectiveRoot, _objectiveRootBaseScale, themeProgressEnterDelay);
            
            var boosterTween = boosterBar?.PlayEnterTween();
            if (boosterTween != null)
                _enterSequence.Insert(boosterEnterDelay, boosterTween);

            _enterSequence.OnComplete(() =>
            {
                SetGameplayControlsImmediate(true);
                if (enableHudInputOnComplete)
                    SetHudInputEnabled(true);
            });

            return _enterSequence;
        }

        public void SetInteractableSwordBooster(bool interactable)
        {
            var swordBoosterSlot = GetBoosterSlot(DivineSwordDataSO.ID);

            if (swordBoosterSlot != null)
            {
                swordBoosterSlot.SetExternalInteractable(interactable);
            }
        }
        
        public void SetInteractableGodBlessingBooster(bool interactable)
        {
            var godBlessingBoosterSlot = GetBoosterSlot(GodBlessingDataSO.ID);

            if (godBlessingBoosterSlot != null)
            {
                godBlessingBoosterSlot.SetExternalInteractable(interactable);
            }
        }

        public BoosterSlot GetBoosterSlot(string boosterId) => boosterBar != null
            ? boosterBar.GetSlot(boosterId)
            : null;

        public void SetGameplayHudInputEnabled(bool interactable)
        {
            SetHudInputEnabled(interactable);
        }

        public void SetLeverCameraSkipVisible(bool visible) 
        {
            if (skipLeverFocusButton != null)
                skipLeverFocusButton.gameObject.SetActive(visible);
        }

        public KeyDisplay RewardKeyDisplay => rewardKeyDisplay;
        public RelicTabButton RelicTabButton => relicTabButton;
        public CurrentRelicsPanel CurrentRelicsPanel => currentRelicsPanel;
        public RelicIconFlyView RelicIconFlyView => relicIconFlyView;

        private void OnLevelStarted(LevelStartedEvent evt) => UpdateLevelTxt(evt.LevelId);

        // Objective theo levelType của map phase hiện tại (phase 1 = config database như trước).
        private void OnPhaseStarted(PhaseStartedEvent evt)
        {
            if (evt.Config != null)
                UpdateObjective(evt.Config.levelType, evt.LevelId);
            else
                UpdateObjective(evt.LevelId);
        }
        
        private void CacheLayout()
        {
            if (_layoutCached) return;

            if (interactionCanvasGroup == null)
                interactionCanvasGroup = GetComponent<CanvasGroup>();

            if (interactionCanvasGroup == null)
                interactionCanvasGroup = gameObject.AddComponent<CanvasGroup>();

            _homeButtonRect = homeButton != null ? homeButton.GetComponent<RectTransform>() : null;
            _replayButtonRect = replayButton != null ? replayButton.GetComponent<RectTransform>() : null;

            if (_homeButtonRect != null)
                _homeButtonPosition = _homeButtonRect.anchoredPosition;

            if (_replayButtonRect != null)
                _replayButtonPosition = _replayButtonRect.anchoredPosition;

            if (objectiveRoot != null)
            {
                _objectiveRootBaseScale = objectiveRoot.localScale;
            }
            _layoutCached = true;
        }

        private void SetGameplayControlsImmediate(bool visible)
        {
            CacheLayout();
            SetButtonImmediate(homeButton, _homeButtonRect, _homeButtonPosition, visible);
            SetButtonImmediate(replayButton, _replayButtonRect, _replayButtonPosition, visible);
            SetObjectViewImmediate(objectiveRoot, _objectiveRootBaseScale, visible);
            
            if (visible)
            {
                boosterBar?.ShowImmediate();
            }
            else
            {
                boosterBar?.PrepareEnterTweenHidden();
            }
        }

        private void SetHudInputEnabled(bool interactable)
        {
            CacheLayout();
            interactionCanvasGroup.interactable = interactable;
            interactionCanvasGroup.blocksRaycasts = interactable;
        }

        private void PrepareButtonForEnter(
            Button button,
            RectTransform rect,
            Vector2 basePosition,
            float direction)
        {
            if (button == null || rect == null) return;

            button.gameObject.SetActive(true);
            rect.DOKill();
            rect.anchoredPosition = basePosition + Vector2.right * sideButtonOffset * direction;
        }

        private void PrepareObjectViewForEnter()
        {
            if(objectiveRoot == null) return;
            
            objectiveRoot.DOKill();
            var hiddenScale = _objectiveRootBaseScale;
            hiddenScale.x *= 0.01f;
            
            objectiveRoot.localScale = hiddenScale;
            objectiveRoot.gameObject.SetActive(false);
        }

        private void AddButtonEnterTween(
            Sequence sequence,
            RectTransform rect,
            Vector2 basePosition,
            float delay)
        {
            if (sequence == null || rect == null) return;

            sequence.Insert(delay, rect
                .DOAnchorPos(basePosition, buttonEnterDuration)
                .SetEase(buttonEnterEase)
                .SetUpdate(true));
        }

        private static void SetButtonImmediate(
            Button button,
            RectTransform rect,
            Vector2 basePosition,
            bool visible)
        {
            if (button == null || rect == null) return;

            rect.DOKill();
            button.gameObject.SetActive(visible);
            rect.anchoredPosition = basePosition;
        }

        private void AddObjectViewEnterTween(Sequence sequence, RectTransform rect, Vector3 baseScale, float delay)
        {
            if (sequence == null || rect == null) return;

            rect.gameObject.SetActive(true);
           
            sequence.Insert(delay, rect
                .DOScale(baseScale, objectViewDuration)
                .SetEase(objectViewEase)
                .SetUpdate(true));
        }
        
        private void UpdateObjective(int levelId)
        {
            var database = GameManager.Instance.LevelDatabase;
            if (database == null)
                return;

            if (!database.TryGetThemeProgress(levelId, out var progressInfo))
                return;

            if (progressInfo.CurrentConfig != null)
                UpdateObjective(progressInfo.CurrentConfig.levelType, levelId);
        }
        
        private void UpdateLevelTxt(int levelId)
        {
            if (levelText == null) return;

            levelText.SetText(ZString.Concat("Level ", levelId + 1));
        }

        private void UpdateObjective(LevelType levelType, int levelId)
        {
            if (objectiveViews == null)
                return;

            foreach (var view in objectiveViews)
            {
                if (view == null) continue;
                if(view.LevelType == levelType)
                {
                    view.SetVisible(true);
                    view.SetContentTxt(ZString.Concat("Level ", levelId + 1, ": ", view.ContentLevel));
                }
                else 
                {
                    view.SetVisible(false);
                }
            }    
        }
        
        private void SetObjectViewImmediate(RectTransform rect, Vector3 baseScale, bool visible)
        {
            if (rect == null) return;

            rect.DOKill();
            rect.gameObject.SetActive(visible);
            rect.localScale = visible ? baseScale : Vector3.zero;
        }

        private void KillEnterTween()
        {
            _enterSequence?.Kill();
            _enterSequence = null;
        }

        #region Timer

        public void StartCountdown(float seconds, Action onCompleted)
        {
            StopCountdown();

            if (seconds <= 0f)
                return;

            if (countdownRoot != null)
                countdownRoot.SetActive(true);

            _levelCountdown ??= new WorldCounter(countdownText, countdownTickInterval, TimeMode.Scaled);
            _levelCountdown.Start(
                startValue: seconds,
                targetValue: 0f,
                mode: CounterMode.CountDown,
                unit: CounterUnit.TimeMMSS,
                onTick: HandleCountdownTick,
                onCompleted: onCompleted
            ).Forget();
            
            HandleCountdownTick(seconds);
        }

        public void StopCountdown()
        {
            _levelCountdown?.Stop();
            StopCountdownBlink();
            
            if (countdownRoot != null)
                countdownRoot.SetActive(false);
        }

        public bool IsCountdownPaused => _levelCountdown != null && _levelCountdown.IsPaused;

        public void PauseCountdown()
        {
            _levelCountdown?.Pause();
            _countdownBlinkTween?.Pause();
        }

        public void ResumeCountdown()
        {
            _levelCountdown?.Resume();
            _countdownBlinkTween?.Play();
        }
        
        private void HandleCountdownTick(float value)
        {
            bool shouldBlink = value > 0f && value <= countdownWarningThreshold;
            if (shouldBlink == _countdownBlinking)
                return;

            _countdownBlinking = shouldBlink;

            if (shouldBlink)
                StartCountdownBlink();
            else
                StopCountdownBlink();
        }
        
        private void StartCountdownBlink()
        {
            KillCountdownBlinkTween();

            if (countdownText == null) return;

            countdownText.color = countdownNormalColor;
            _countdownBlinkTween = countdownText
                .DOColor(countdownWarningColor, countdownBlinkDuration)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine)
                .SetLink(countdownText.gameObject);
        }

        private void StopCountdownBlink()
        {
            KillCountdownBlinkTween();
            _countdownBlinking = false;

            if (countdownText != null)
                countdownText.color = countdownNormalColor;
        }

        private void KillCountdownBlinkTween()
        {
            _countdownBlinkTween?.Kill();
            _countdownBlinkTween = null;
        }
        
        public void SetBoosterBarInteractable(bool interactable) => boosterBar?.SetAllInteractable(interactable);

        public void EnsureCountdownAtLeast(float minSeconds, Action onCompleted)
        {
            bool needsFreshStart = _levelCountdown == null
                                   || !_levelCountdown.IsRunning
                                   || _levelCountdown.Value < minSeconds;

            if (needsFreshStart)
            {
                StartCountdown(minSeconds, onCompleted);
                return;
            }

            _levelCountdown.Resume();
        }
        
        #endregion
        
        private void OnDestroy()
        {
            KillEnterTween();
            KillCountdownBlinkTween();
            _levelCountdown?.Dispose();
            
            if (homeButton != null)
                homeButton.onClick.RemoveListener(OnClickHome);

            if (replayButton != null)
                replayButton.onClick.RemoveListener(OnClickReplay);

            if (skipIntroButton != null)
                skipIntroButton.onClick.RemoveListener(OnClickSkipIntro);

            if (skipLeverFocusButton != null)
                skipLeverFocusButton.onClick.RemoveListener(OnClickSkipLeverFocus);

            if (relicBookButton != null)
                relicBookButton.onClick.RemoveListener(OnClickRelicBook);
        }
        
        [Serializable]
        private sealed class LevelObjectiveView
        {
            [SerializeField] private LevelType levelType;
            [SerializeField] private GameObject root;
            [SerializeField] private string contentLevel;
            [SerializeField] private TextMeshProUGUI contentTxt;

            public LevelType LevelType => levelType;
            public string ContentLevel => contentLevel;

            public void SetVisible(bool visible)
            {
                if (root != null)
                    root.SetActive(visible);
            }

            public void SetContentTxt(string text)
            {
                if (contentTxt != null)
                    contentTxt.SetText(text);
            }
        }
    }
    
}