using System;
using System.Collections.Generic;
using System.Threading;
using DG.Tweening;
using HeroTower.Booster;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Level;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Cysharp.Threading.Tasks;
using HeroTower.Shared;
using Cysharp.Text;

namespace HeroTower.UI
{
    public class InGameUI : MonoBehaviour, IGameplayHudPresenter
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
        
        [Header("Objective")]
        [SerializeField] private RectTransform objectiveRoot;
        [SerializeField] private List<LevelObjectiveView> objectiveViews = new();

        [Header("Countdown")]
        [SerializeField] private TextMeshProUGUI levelText; 
        [SerializeField] private TextMeshProUGUI countdownText;
        [SerializeField] private GameObject countdownRoot;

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
        private Tween _countdownBlinkTween;
        private bool _countdownBlinking;
        private Vector3 _objectiveRootBaseScale;
        private bool _isHiddenUI = false;
        private GameplayHudState _hudState = GameplayHudState.AllOpen;

        private void Awake()
        {
            CacheLayout();
        }

        private void OnEnable()
        {
            EventBus<LevelStartedEvent>.Subscribe(OnLevelStarted);
            EventBus<PhaseStartedEvent>.Subscribe(OnPhaseStarted);
            EventBus<LevelTimerChangedEvent>.Subscribe(OnLevelTimerChanged);

            var timer = GameManager.Instance != null ? GameManager.Instance.LevelTimer : null;
            if (timer != null)
                RenderTimer(timer.Remaining, timer.State);

            if (GameManager.Instance != null)
                ApplyHudState(GameManager.Instance.HudGate.State);

            EventBus<GameplayHudStateChangedEvent>.Subscribe(OnHudStateChanged);
            EventBus<LeverCameraFocusChangedEvent>.Subscribe(OnLeverCameraFocusChanged);
            if (boosterBar != null)
                boosterBar.SlotsRebuilt += ApplyBoosterState;
        }

        private void OnDisable()
        {
            EventBus<LevelStartedEvent>.Unsubscribe(OnLevelStarted);
            EventBus<PhaseStartedEvent>.Unsubscribe(OnPhaseStarted);
            EventBus<LevelTimerChangedEvent>.Unsubscribe(OnLevelTimerChanged);
            EventBus<GameplayHudStateChangedEvent>.Unsubscribe(OnHudStateChanged);
            EventBus<LeverCameraFocusChangedEvent>.Unsubscribe(OnLeverCameraFocusChanged);
            if (boosterBar != null)
                boosterBar.SlotsRebuilt -= ApplyBoosterState;
            StopCountdownBlink();
        }

        private void OnHudStateChanged(GameplayHudStateChangedEvent evt) => ApplyHudState(evt.State);

        private void OnLeverCameraFocusChanged(LeverCameraFocusChangedEvent evt)
        {
            if (skipLeverFocusButton != null)
                skipLeverFocusButton.gameObject.SetActive(evt.Active);
        }

        private void ApplyHudState(GameplayHudState state)
        {
            _hudState = state;
            RefreshHudInput();
            currentRelicsPanel?.SetTabInteractable(state.RelicTabInteractable);
            ApplyBoosterState();
        }

        private void ApplyBoosterState()
        {
            boosterBar?.SetAllInteractable(_hudState.BoosterBarEnabled);
            GetBoosterSlot(DivineSwordDataSO.ID)?.SetExternalInteractable(_hudState.BoosterBarEnabled && _hudState.SwordAvailable);
            GetBoosterSlot(GodBlessingDataSO.ID)?.SetExternalInteractable(_hudState.BoosterBarEnabled && _hudState.GodBlessingAvailable);
        }

        private void RefreshHudInput() => SetHudInputEnabled(_hudState.HudInputEnabled && _enterSequence == null);

        void IGameplayHudPresenter.ShowHiddenLayout()
        {
            KillEnterTween();
            SetGameplayControlsImmediate(false);

            if (skipIntroButton != null)
                skipIntroButton.gameObject.SetActive(false);
        }

        void IGameplayHudPresenter.ShowIntroLayout()
        {
            KillEnterTween();
            SetGameplayControlsImmediate(false);

            if (skipIntroButton != null)
                skipIntroButton.gameObject.SetActive(true);
        }

        async UniTask IGameplayHudPresenter.ShowGameplayLayoutAsync(bool animate, CancellationToken token)
        {
            if (!animate)
            {
                ShowGameplayLayoutImmediate();
                return;
            }

            var tween = PlayGameplayEnterTween();
            await tween.ToUniTask(TweenCancelBehaviour.CancelAwait, cancellationToken: token);
        }

        public void ShowGameplayLayoutImmediate()
        {
            if (skipIntroButton != null)
                skipIntroButton.gameObject.SetActive(false);

            KillEnterTween();
            SetGameplayControlsImmediate(true);
        }

        private Tween PlayGameplayEnterTween()
        {
            CacheLayout();
            KillEnterTween();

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
                _enterSequence = null;
                SetGameplayControlsImmediate(true);
                RefreshHudInput();
            });

            RefreshHudInput();
            return _enterSequence;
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
        }

        private void OnClickHome()
        {
            // Inter khi về Home (đủ countdown, chặn level 1).
            GameManager.Instance.ShowAdsInter("GoHome_Level");
            GameManager.Instance.GoHome();
        }

        private void OnClickReplay()
        {
            // Inter khi chơi lại (đủ countdown, chặn level 1).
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

        public BoosterSlot GetBoosterSlot(string boosterId) => boosterBar != null
            ? boosterBar.GetSlot(boosterId)
            : null;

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
            if (_enterSequence == null)
                return;

            _enterSequence.Kill();
            _enterSequence = null;

            if (_layoutCached)
                RefreshHudInput();
        }

        #region Timer

        private void OnLevelTimerChanged(LevelTimerChangedEvent evt) => RenderTimer(evt.Remaining, evt.State);

        private void RenderTimer(float remaining, LevelTimerState state)
        {
            if (state == LevelTimerState.Stopped)
            {
                StopCountdownBlink();
                if (countdownRoot != null)
                    countdownRoot.SetActive(false);
                return;
            }

            if (countdownRoot != null)
                countdownRoot.SetActive(true);

            int seconds = Mathf.CeilToInt(remaining);
            SetCountdownText(seconds);
            HandleCountdownTick(seconds);

            if (state == LevelTimerState.Paused)
                _countdownBlinkTween?.Pause();
            else
                _countdownBlinkTween?.Play();
        }

        private void SetCountdownText(int totalSeconds)
        {
            if (countdownText == null) return;

            using var sb = ZString.CreateStringBuilder();
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            if (minutes < 10) sb.Append('0');
            sb.Append(minutes);
            sb.Append(':');
            if (seconds < 10) sb.Append('0');
            sb.Append(seconds);
            countdownText.SetText(sb);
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
        
        #endregion
        
        private void OnDestroy()
        {
            KillEnterTween();
            KillCountdownBlinkTween();
            
            if (homeButton != null)
                homeButton.onClick.RemoveListener(OnClickHome);

            if (replayButton != null)
                replayButton.onClick.RemoveListener(OnClickReplay);

            if (skipIntroButton != null)
                skipIntroButton.onClick.RemoveListener(OnClickSkipIntro);

            if (skipLeverFocusButton != null)
                skipLeverFocusButton.onClick.RemoveListener(OnClickSkipLeverFocus);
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