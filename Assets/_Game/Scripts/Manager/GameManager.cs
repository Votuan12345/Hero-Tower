using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Firebase.Analytics;
using HeroTower.Camera;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Level;
using HeroTower.Map;
using HeroTower.Pet;
using HeroTower.Player;
using HeroTower.Shared;
using UnityEngine;

public sealed class GameManager : Singleton<GameManager>
{
    [SerializeField] private bool enableLog = true;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private LevelDatabaseSO levelDatabaseNormal;
    [SerializeField] private LevelDatabaseSO levelDatabaseTapJoy;
    [SerializeField] private PlayerController player;
    [SerializeField] private GameplayTutorialManager gameplayTutorialManager;
    [SerializeField] private BoosterTutorialManager boosterTutorialManager;
    [SerializeField] private BoosterManager boosterManager;
    [SerializeField] private TeleportTutorialManager teleportTutorialManager;
    [SerializeField] private WeaponTrapTutorialManager weaponTrapTutorialManager;
    [SerializeField] private LeverTutorialManager leverTutorialManager;
    [SerializeField] private PhaseDoorTutorialManager phaseDoorTutorialManager;
    [SerializeField] private AmbushTutorialManager ambushTutorialManager;
    [SerializeField] private PetDatabaseSO petDatabase;
    [SerializeField] private HeroTower.Hero.HeroDatabaseSO heroDatabase;
    [SerializeField] private Transform mapParent;
    [SerializeField] private Transform entityRoot;
    [SerializeField] private float winPopupDelay = 2.0f;
    [SerializeField] private int maxRevivesPerLevel = 10;
    [SerializeField] private LevelBackgroundController levelBackgroundController;
    [SerializeField] private LevelTimeUpCutsceneController timeUpCutscene = new();
    [SerializeField] private PetTrialCutscene petTrialCutscene = new();

    private const int CoinEarned = 200;

    private LevelLoader _levelLoader;
    private LevelIntroTutorials _introTutorials;
    private LevelConfigSO _currentConfig;
    private int _currentLevelId;
    private int _currentConfigLevelId = -1;
    private readonly LevelRunState _run = new();
    private CancellationTokenSource _gameStateFlowCts;

    private readonly RewardRoomKeyTracker _rewardRoomKeyTracker = new();
    private PhaseRunState _phaseRun;
    private readonly LevelTimer _levelTimer = new();
    private readonly GameplayHudGate _hudGate = new();
    private IRewardFlyPresenter _rewardFlyPresenter;
    private IScreenFader _screenFader;
    private readonly LevelIntroFlow _levelIntro = new();
    private readonly LevelTransitionFlow _levelTransition = new();
    private readonly ReviveFlow _reviveFlow = new();
    private readonly LevelTimeUpFlow _timeUpFlow = new();
    private readonly PhaseExitRevealFlow _phaseExitReveal = new();

    private const float FadeGoHomeDuration = 0.3f;
    private const float FadeGoHomeDelay = 0.12f;

    private bool _missingTapJoyDbLogged;

    private const float MinReviveCountdownSeconds = 30f;

    private enum LevelTransitionMode
    {
        LoadingScreen,
        QuickFade
    }

    public int CurrentProgressLevelId => _currentLevelId;
    public LevelDatabaseSO LevelDatabase
    {
        get
        {
            if (LevelSetService.Active != LevelSet.TapJoy)
                return levelDatabaseNormal;

            if (levelDatabaseTapJoy != null)
                return levelDatabaseTapJoy;

            if (!_missingTapJoyDbLogged)
            {
                _missingTapJoyDbLogged = true;
                GameLogger.LogError("[GameManager] TapJoy LevelDatabase missing, using Normal.");
            }
            return levelDatabaseNormal;
        }
    }
    public CancellationToken CurrentFlowToken => _gameStateFlowCts?.Token ?? CancellationToken.None;
    public bool IsLevelActive => _currentConfig != null;
    public bool IsLevelEnded => _run.IsEnded;
    private bool IsPlaying => _currentConfig != null && !_run.IsEnded;
    public PhaseRunState PhaseRun => _phaseRun;
    public LevelTimer LevelTimer => _levelTimer;
    public GameplayHudGate HudGate => _hudGate;
    private int CurrentPhaseIndex => _phaseRun?.CurrentPhaseIndex ?? 0;
    public bool IsReviveInProgress => _reviveFlow.IsRunning;
    public bool IsPhaseExitRevealRunning => _phaseExitReveal.IsRunning;
    public LevelConfigSO CurrentConfig => _currentConfig;
    public PlayerController Player => player;

    public bool IsAnyIdleTutorialRunning =>
        (leverTutorialManager != null && leverTutorialManager.IsRunning)
        || (teleportTutorialManager != null && teleportTutorialManager.IsRunning)
        || (weaponTrapTutorialManager != null && weaponTrapTutorialManager.IsRunning);
    #region Unity Event

    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);
        GameLogger.EnableLogging = enableLog;
        _levelLoader = new LevelLoader(LevelDatabase, player, mapParent, entityRoot);
        timeUpCutscene.Initialize(cameraController, player);
        _introTutorials = new LevelIntroTutorials(
            gameplayTutorialManager,
            boosterTutorialManager,
            weaponTrapTutorialManager,
            teleportTutorialManager,
            leverTutorialManager);
        _levelIntro.Initialize(cameraController, player, _hudGate, _introTutorials);
        _levelTransition.Initialize(cameraController, player, _hudGate);
        _reviveFlow.Initialize(cameraController, player, _hudGate, timeUpCutscene);
        _timeUpFlow.Initialize(cameraController, player, _hudGate, _run, timeUpCutscene);
        petTrialCutscene.Initialize(cameraController, player, _hudGate);
        _phaseExitReveal.Initialize(player, _run, phaseDoorTutorialManager, petTrialCutscene);
        _levelTimer.Expired += HandleLevelTimeUp;
    }

    private void Update() => _levelTimer.Tick(Time.deltaTime);

    private void OnEnable()
    {
        EventBus<BossDefeatedEvent>.Subscribe(HandleBossDefeated);
        EventBus<ItemCollectedEvent>.Subscribe(HandleItemCollected);
        EventBus<LevelFailedEvent>.Subscribe(HandleLevelFailed);
        EventBus<CoinCollectedEvent>.Subscribe(HandleCoinCollected);
        EventBus<EntityDespawnRequestedEvent>.Subscribe(HandleEntityDespawnRequested);
        EventBus<PrincessRescuedEvent>.Subscribe(HandlePrincessSaved);
        EventBus<EndRoomRescuedEvent>.Subscribe(HandleEndRoomRescued);

        if (player != null)
        {
            player.MovementStarted += HandleMovementStarted;
            player.IdleStateEntered += HandleIdleStateEntered;
        }
    }

    private void OnDisable()
    {
        EventBus<BossDefeatedEvent>.Unsubscribe(HandleBossDefeated);
        EventBus<ItemCollectedEvent>.Unsubscribe(HandleItemCollected);
        EventBus<LevelFailedEvent>.Unsubscribe(HandleLevelFailed);
        EventBus<CoinCollectedEvent>.Unsubscribe(HandleCoinCollected);
        EventBus<EntityDespawnRequestedEvent>.Unsubscribe(HandleEntityDespawnRequested);
        EventBus<PrincessRescuedEvent>.Unsubscribe(HandlePrincessSaved);
        EventBus<EndRoomRescuedEvent>.Unsubscribe(HandleEndRoomRescued);

        if (player != null)
        {
            player.MovementStarted -= HandleMovementStarted;
            player.IdleStateEntered -= HandleIdleStateEntered;
        }

        _gameStateFlowCts?.Cancel();
        _gameStateFlowCts?.Dispose();
        _gameStateFlowCts = null;

        _levelIntro.Dispose();
    }

    #endregion

    private void Start()
    {
        if (ManagerAds.ins != null)
        {
            ManagerAds.ins.ShowBanner();
        }

#if UNITY_EDITOR
        // Test nhanh từ Level Authoring (chỉ Editor)
        if (EditorLevelTestSession.IsActive)
            LoadLevel(EditorLevelTestSession.Config.levelId, EditorLevelTestSession.PlayIntro);
#endif
    }

    public void LoadLevel(int levelId, bool playIntro = true)
    {
        LoadLevelFlowAsync(levelId, playIntro, LevelTransitionMode.LoadingScreen).Forget();
    }

    private async UniTaskVoid LoadLevelFlowAsync(int levelId, bool playIntro, LevelTransitionMode transitionMode)
    {
        _hudGate.ResetAll();
        var flowCts = RestartFlowCts();
        var flowToken = flowCts.Token;

        bool reuseMapInstance = transitionMode == LevelTransitionMode.QuickFade;

        try
        {
            if (transitionMode == LevelTransitionMode.LoadingScreen)
            {
                await _levelTransition.LoadWithLoadingScreenAsync(
                    levelId, playIntro, flowToken,
                    (id, token) => LoadLevelConfigAsync(id, reuseMapInstance, token),
                    FinishIntroPhaseAsync,
                    () => _levelIntro.PrepareCameraBeforeReveal(_currentConfig, playIntro));
            }
            else
            {
                await _levelTransition.LoadWithQuickFadeAsync(
                        levelId, playIntro, flowToken,
                        (id, token) => LoadLevelConfigAsync(id, reuseMapInstance, token),
                        FinishIntroPhaseAsync,
                        () => _levelIntro.PrepareCameraBeforeReveal(_currentConfig, playIntro));
            }
        }
        catch (System.OperationCanceledException)
        {
        }
        finally
        {
            if (_gameStateFlowCts == flowCts && flowToken.IsCancellationRequested)
                EventBus<LevelLoadCanceledEvent>.Raise(new LevelLoadCanceledEvent());
        }
    }

    private CancellationTokenSource RestartFlowCts()
    {
        _gameStateFlowCts?.Cancel();
        _gameStateFlowCts?.Dispose();
        _gameStateFlowCts = new CancellationTokenSource();
        return _gameStateFlowCts;
    }

    private async UniTask<bool> LoadLevelConfigAsync(int levelId, bool reuseMapInstance, CancellationToken flowToken)
    {
        await LoadLevelImmediateAsync(levelId, reuseMapInstance, flowToken);
        return _currentConfig != null;
    }

    private async UniTask FinishIntroPhaseAsync(bool playIntro, CancellationToken flowToken)
    {
        if (playIntro)
            await _levelIntro.PlayIntroAsync(_currentConfig, flowToken, StartLevelCountdown);
        else
            _levelIntro.EnableGameplayAfterLevelLoad(flowToken, StartLevelCountdown);
    }

    private async UniTask LoadLevelImmediateAsync(
        int levelId,
        bool reuseMapInstance,
        CancellationToken flowToken)
    {
#if UNITY_EDITOR
        // Test nhanh từ Level Authoring (chỉ Editor): mọi lần load trong phiên test đều ra level test, bỏ LevelDatabase.
        if (EditorLevelTestSession.IsActive)
        {
            await LoadEditorTestLevelAsync(reuseMapInstance, flowToken);
            return;
        }
#endif
        int progressLevelId = Mathf.Max(0, levelId);

        // Level checkpoint: a level set locked meanwhile becomes active here (not on restart / revive).
        LevelSetService.ApplyAtCheckpoint(progressLevelId);
        if (_levelLoader == null)
            _levelLoader = new LevelLoader(LevelDatabase, player, mapParent, entityRoot);
        _levelLoader.SetDatabase(LevelDatabase);

        int configLevelId = ResolveConfigLevelId(progressLevelId);
        if (configLevelId < 0)
            return;

        _rewardRoomKeyTracker.PrepareForLevel(progressLevelId);

        _currentLevelId = progressLevelId;
        _currentConfigLevelId = configLevelId;
        _currentConfig = null;

        await ApplyEquippedHeroAsync(flowToken);
        var config = await _levelLoader.LoadLevelAsync(configLevelId, reuseMapInstance, flowToken);
        await FinishLoadAsync(config, progressLevelId, flowToken);
    }

    // Trước khi spawn map: item trên map lấy hình theo hero, Player.Initialize reset đồ theo hero.
    private UniTask ApplyEquippedHeroAsync(CancellationToken flowToken)
    {
        if (heroDatabase == null || player == null) return UniTask.CompletedTask;

        var hero = heroDatabase.FindOrDefault(DataManager.Instance?.HeroCollection.EquippedHeroId);
        return player.ApplyHeroAsync(hero, heroDatabase.Default, flowToken);
    }

#if UNITY_EDITOR
    private async UniTask LoadEditorTestLevelAsync(bool reuseMapInstance, CancellationToken flowToken)
    {
        var testConfig = EditorLevelTestSession.Config;
        if (_levelLoader == null)
            _levelLoader = new LevelLoader(LevelDatabase, player, mapParent, entityRoot);

        _rewardRoomKeyTracker.PrepareForLevel(testConfig.levelId);
        _currentLevelId = testConfig.levelId;
        _currentConfigLevelId = testConfig.levelId;
        _currentConfig = null;

        await ApplyEquippedHeroAsync(flowToken);
        var config = await _levelLoader.LoadConfigAsync(testConfig, reuseMapInstance, PlayerSpawnMode.FreshRun, flowToken);
        await FinishLoadAsync(config, testConfig.levelId, flowToken);
    }
#endif

    private async UniTask FinishLoadAsync(LevelConfigSO config, int progressLevelId, CancellationToken flowToken)
    {
        if (config == null) return;

        if (boosterManager != null) boosterManager.SetLevelContext(config, progressLevelId);

        if (levelBackgroundController != null)
            await levelBackgroundController.EnsureBackgroundAsync(config.mapType, flowToken);

        StartLevel(config, progressLevelId);
    }

    public void StartLevel(LevelConfigSO config, int progressLevelId = -1)
    {
        if (progressLevelId >= 0)
        {
            _currentLevelId = progressLevelId;
        }
        else if (config != null)
        {
            _currentLevelId = config.levelId;
            _currentConfigLevelId = config.levelId;
        }

        _phaseRun = config != null ? new PhaseRunState(config) : null;
        _run.BeginRun(maxRevivesPerLevel, DataManager.Instance?.HasEnoughKeys() == true);
        BeginPetRun();

        if (!ApplyPhaseState(config))
        {
            GameLogger.LogError("[GameManager] StartLevel failed: config is null.");
            return;
        }

        EventBus<LevelStartedEvent>.Raise(new LevelStartedEvent
        {
            LevelId = _currentLevelId
        });

        FirebaseAnalytics.LogEvent("Level_start_" + (_currentLevelId + 1));
        LogLevelStartEvent();
        BeginLevelAttempt();

        RelicManager.Instance?.BeginRun(_currentLevelId, _currentConfig);
        RaisePhaseStarted();
    }

    private void StartPhase(LevelConfigSO config)
    {
        if (!ApplyPhaseState(config))
        {
            GameLogger.LogError("[GameManager] StartPhase failed: config is null.");
            return;
        }

        RelicManager.Instance?.EnterPhase(CurrentPhaseIndex, config);
        if (player.Pet != null) player.Pet.OnPhaseEntered();
        RaisePhaseStarted();
    }

    private void BeginPetRun()
    {
        if (player.Pet == null) return;

        var equippedId = DataManager.Instance?.PetCollection.EquippedPetId;
        var petData = petDatabase != null ? petDatabase.Find(equippedId) : null;
        if (petData == null && !string.IsNullOrEmpty(equippedId))
            GameLogger.LogWarning($"[GameManager] Pet '{equippedId}' không có trong PetDatabase → chơi không pet.");

        // Talent pet chạy cả ở level có tutorial; tutorial thiếu mục tiêu (vd. Reaper đã giết quái) thì tự bỏ qua.
        player.Pet.BeginRun(petData, true);
    }

    private bool ApplyPhaseState(LevelConfigSO config)
    {
        _currentConfig = config;
        _run.BeginPhase();
        PlayerPendingDamageQueue.Clear();
        player?.SetTimeUpLock(false);
        _hudGate.Unlock(HudLockReason.TimeUp);
        RefreshBoosterAvailability();

        if (_currentConfig == null)
            return false;

        _levelTimer.Stop();

        levelBackgroundController?.ApplyColorTheme(_currentConfig.mapType);
        return true;
    }

    // Raise sau cùng: subscriber thấy toàn hệ thống (GameManager + Relic) đã ở phase mới.
    private void RaisePhaseStarted()
    {
        EventBus<PhaseStartedEvent>.Raise(new PhaseStartedEvent
        {
            LevelId = _currentLevelId,
            PhaseIndex = CurrentPhaseIndex,
            PhaseCount = _phaseRun?.PhaseCount ?? 1,
            Config = _currentConfig
        });
    }

    public void NextLevel()
    {
        LoadLevel(_currentLevelId + 1);
    }

    public void RestartLevel()
    {
        EndLevelAttempt(LevelAttemptResult.Quit);
        player?.ForceStop();
        timeUpCutscene.Cleanup();
        // Đóng popup relic / trình tự relic ngay, không đợi BeginRun sau khi fade xong.
        RelicManager.Instance?.EndRun();
        LoadLevelFlowAsync(_currentLevelId, playIntro: false, LevelTransitionMode.QuickFade).Forget();
    }

    public void SkipIntro() => _levelIntro.SkipIntro(StartLevelCountdown);
    public void SkipLeverCameraFocus() => player?.SkipLeverCameraFocus();

    public void GoHome()
    {
        EndLevelAttempt(LevelAttemptResult.Quit);
        player?.ForceStop();
        timeUpCutscene.Cleanup();
        RelicManager.Instance?.EndRun();
        GoHomeFlowAsync().Forget();
    }

    private async UniTaskVoid GoHomeFlowAsync()
    {
        RestartFlowCts();

        try
        {
            _levelIntro.CancelIntro();
            _hudGate.ResetAll();
            cameraController?.SetInputEnabled(true);

            player?.LockInput(PlayerInputLock.LevelFlow);

            if (_screenFader != null)
                await _screenFader.FadeInAsync(FadeGoHomeDuration, 0f);

            _levelLoader?.UnloadCurrentLevel(clearThemedPools: true);
            _levelLoader?.ReleaseAddressableEntities();
            levelBackgroundController?.ReleaseAll();

            _currentConfig = null;
            _phaseRun = null;
            _run.Clear();

            _levelTimer.Stop();
            player?.SetTimeUpLock(false);
            EventBus<HomeEnteredEvent>.Raise(new HomeEnteredEvent());

            if (_screenFader != null)
                await _screenFader.FadeOutAsync(FadeGoHomeDuration, FadeGoHomeDelay);
        }
        catch (System.OperationCanceledException)
        {
        }
    }

    private void RaiseLevelWon()
    {
        EventBus<LevelWonEvent>.Raise(new LevelWonEvent
        {
            NextLevelId = _currentLevelId + 1,
            CoinEarned = CoinEarned,
            HasTreasure = _run.ConsumePendingTreasure(),
            IsRescueLevel = _phaseRun?.IsRescueLevel ?? false
        });
    }

    private void RaiseLevelLost() =>
        EventBus<LevelLostEvent>.Raise(new LevelLostEvent
        {
            CanRevive = _run.CanRevive,
            IsRescueLevel = _phaseRun?.IsRescueLevel ?? false
        });

    public void ShowAdsInter(string placement)
    {
        // Không bắn inter ở level 1 (inter đầu sau level 2).
        if (_currentLevelId < 1)
            return;

        var adsCountDown = AdsCountDownManager.Instance;

        if (adsCountDown != null &&
            adsCountDown.ConsumeRewardedEndGameSkip())
        {
            return;
        }

        adsCountDown?.ShowInterAds(placement);
    }

    public EnemyEntity SpawnRewardRoomAmbushEnemy(
        EnemyDataSO data,
        MapNode node,
        Vector3 spawnPos,
        bool faceRight,
        int effectivePower = -1)
    {
        return _levelLoader?.SpawnRuntimeEnemy(data, node, spawnPos, faceRight, effectivePower);
    }

    private void EnsureReviveCountdown()
    {
        if (_currentConfig == null || _currentConfig.timerSeconds <= 0f)
            return;

        // Xong goal phase (đang đi tới cửa thoát) → countdown đã dừng, revive không bật lại (M10).
        if (_phaseRun != null && _phaseRun.IsPhaseCompleted)
            return;

        _levelTimer.EnsureAtLeast(MinReviveCountdownSeconds);
    }

    public async UniTask GrantCoinRewardAsync(int amount, Vector3 worldPosition, CancellationToken ct)
    {
        if (amount <= 0) return;

        var dataManager = DataManager.Instance;
        int startValue = dataManager != null ? dataManager.PlayerData.Currency : 0;
        var fly = _rewardFlyPresenter?.PlayCoinFlyAsync(startValue, amount, worldPosition, ct);

        dataManager?.AddCurrency(amount);

        if (fly.HasValue)
            await fly.Value;
    }

    public async UniTask GrantKeyRewardAsync(int amount, Vector3 worldPosition, CancellationToken ct)
    {
        if (amount <= 0) return;

        var dataManager = DataManager.Instance;
        int startValue = dataManager != null ? dataManager.GetKeyCollected() : 0;
        var fly = _rewardFlyPresenter?.PlayKeyFlyAsync(startValue, amount, worldPosition, ct);

        dataManager?.AddKeyCollected(amount);
        CheckAllKeysCollected();

        if (fly.HasValue)
            await fly.Value;
    }

    public void SetScreenFader(IScreenFader fader)
    {
        _screenFader = fader;
        _levelTransition.SetScreenFader(fader);
    }

    public void SetLevelLoadingPresenter(ILevelLoadingPresenter presenter) =>
        _levelTransition.SetLoadingPresenter(presenter);

    public void SetPhaseBannerPresenter(IPhaseBannerPresenter presenter) =>
        _levelIntro.SetPhaseBannerPresenter(presenter);

    public void SetBattleStartPresenter(IBattleStartPresenter presenter) =>
        _levelIntro.SetBattleStartPresenter(presenter);

    public void Revive()
    {
        if (!_run.TryBeginRevive()) return;

        DataManager.Instance?.MarkLevelAttemptRevived();
        RelicManager.Instance?.NotifyRevived();
        EnsureReviveCountdown();
        _reviveFlow.RunAsync(
            _run.LoseReason,
            _run.ConsumeMovementPausedForTimeout(),
            _screenFader,
            CurrentFlowToken).Forget();
    }

    public void SetRewardFlyPresenter(IRewardFlyPresenter presenter) => _rewardFlyPresenter = presenter;

    public void ClearRewardFlyPresenter(IRewardFlyPresenter presenter)
    {
        if (_rewardFlyPresenter == presenter)
            _rewardFlyPresenter = null;
    }

    public bool TryClaimRewardRoomKey(string nodeId, int rewardIndex) =>
        _rewardRoomKeyTracker.TryClaim(_currentLevelId, CurrentPhaseIndex, nodeId, rewardIndex);

    public bool HasClaimedRewardRoomKey(string nodeId, int rewardIndex) =>
        _rewardRoomKeyTracker.HasClaimed(_currentLevelId, CurrentPhaseIndex, nodeId, rewardIndex);

    private void StartLevelCountdown()
    {
        if (_currentConfig == null)
            return;

        // Multi-Phase: duration tính từ phase 1, không reset mỗi phase.
        _run.MarkPlayStarted(Time.realtimeSinceStartup);
        _levelTimer.Start(_currentConfig.timerSeconds);
    }

    private void HandleBossDefeated(BossDefeatedEvent evt)
    {
        if (!IsPlaying) return;

        if (_currentConfig.levelType == LevelType.Boss)
        {
            TriggerLevelComplete(LevelResultType.BossDefeated);
            return;
        }
    }

    private void HandleItemCollected(ItemCollectedEvent evt)
    {
        if (!IsPlaying) return;
        if (evt.ItemType != ItemType.Key) return;

        DataManager.Instance?.AddKeyCollected(Mathf.Max(1, evt.Value));
        CheckAllKeysCollected(); 
    }

    private void CheckAllKeysCollected()
    {
        var dataManager = DataManager.Instance;
        if (dataManager?.HasEnoughKeys() != true)
            return;

        _run.MarkTreasurePending();
        EventBus<AllKeysCollectedEvent>.Raise(new AllKeysCollectedEvent
        {
            TotalCollected = dataManager.GetKeyCollected()
        });
    }

    private void HandleLevelFailed(LevelFailedEvent evt)
    {
        if (IsPlaying && player.Pet != null && player.Pet.TryConsumeDeathGuard())
        {
            PetReviveFlowAsync(CurrentFlowToken).Forget();
            return;
        }

        if (!_run.TryLose(LevelLoseReason.EnemyOrTrap)) return;

        _hudGate.Lock(HudLockReason.LevelEnd);
        _levelTimer.Pause();

        var loseToken = RestartFlowCts().Token;

        FirebaseAnalytics.LogEvent("Level_fail_" + (_currentLevelId + 1));
        LogLevelFailEvent();
        DataManager.Instance?.MarkLevelAttemptLost(LevelLoseReason.EnemyOrTrap);
        LoseFlowAsync(loseToken).Forget();
    }

    // Không tính là thua: không TryLose / analytics / ads / revive_count.
    private async UniTaskVoid PetReviveFlowAsync(CancellationToken token)
    {
        _hudGate.Lock(HudLockReason.LevelEnd);
        _levelTimer.Pause();

        try
        {
            // LevelFailedEvent được raise trước ChangeState(DeadState); player.Revive cần đã ở DeadState.
            await UniTask.WaitUntil(() => player.StateMachine.IsState<PlayerDeadState>(), cancellationToken: token);

            RelicManager.Instance?.NotifyRevived();
            await _reviveFlow.RunPetReviveAsync(player.Pet, token);
            token.ThrowIfCancellationRequested();
            EnsureReviveCountdown();
            _levelTimer.Resume();
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async UniTask LoseFlowAsync(CancellationToken token)
    {
        await UniTask.WaitForSeconds(1f, cancellationToken: token);

        ShowAdsInter("Lose_Level");
        RaiseLevelLost();
    }

    private void HandleCoinCollected(CoinCollectedEvent evt)
    {
        if (!IsPlaying) return;
        DataManager.Instance.AddCurrency(evt.Value);
    }

    private void HandlePrincessSaved(PrincessRescuedEvent evt)
    {
        if (!IsPlaying) return;
        _run.MarkPhaseGoalSequenceDone();
        TriggerLevelComplete(LevelResultType.PrincessRescued);
    }

    private void HandleEndRoomRescued(EndRoomRescuedEvent evt)
    {
        if (!IsPlaying) return;
        _run.MarkPhaseGoalSequenceDone();
        TriggerLevelComplete(LevelResultType.EndRoomRescued);
    }

    private void HandleEntityDespawnRequested(EntityDespawnRequestedEvent evt)
    {
        if (evt.Entity == null) return;
        _levelLoader?.DespawnEntity(evt.Entity);
    }

    private void HandleLevelTimeUp()
    {
        if (!IsPlaying) return;

        HandleLevelTimeUpFlowAsync(_gameStateFlowCts?.Token ?? CancellationToken.None).Forget();
    }

    private async UniTaskVoid HandleLevelTimeUpFlowAsync(CancellationToken token)
    {
        if (!await _timeUpFlow.RunAsync(_currentConfig, token))
            return;

        if (!_run.TryLose(LevelLoseReason.Timeout))
            return;

        RestartFlowCts();

        EventBus<LevelTimeExpiredEvent>.Raise(new LevelTimeExpiredEvent { LevelId = _currentLevelId });
        FirebaseAnalytics.LogEvent("Level_timeout_" + (_currentLevelId + 1));
        LogLevelFailEvent();
        DataManager.Instance?.MarkLevelAttemptLost(LevelLoseReason.Timeout);

        ShowAdsInter("Lose_Level");
        RaiseLevelLost();
    }

    private void HandleIdleStateEntered()
    {
        RefreshBoosterAvailability();
        PlayerPendingDamageQueue.ProcessPendingAsync(player);
    }

    public void CheckInteractableSwordBooster() => HandleIdleStateEntered();

    private void HandleMovementStarted() => _hudGate.SetBoosterAvailability(false, false);

    private void RefreshBoosterAvailability()
    {
        var swordAvailable = boosterManager != null
                             && boosterManager.HasAvailableDivineSwordTarget();

        _hudGate.SetBoosterAvailability(swordAvailable, true);
    }

    // ─── Phase Flow (Multi-Phase) ────────────────────────────────────────────
    // Không lưu tiến độ / không LevelCompleteEvent / không analytics. Outcome giữ Playing
    // vì player vẫn có thể chết trên đường tới cửa thoát.
    private void CompletePhase(LevelResultType resultType)
    {
        if (!_phaseRun.TryCompletePhase()) return;

        _levelTimer.Stop();

        EventBus<PhaseGoalCompletedEvent>.Raise(new PhaseGoalCompletedEvent
        {
            PhaseIndex = _phaseRun.CurrentPhaseIndex,
            ResultType = resultType
        });

        _phaseExitReveal.RunAsync(_currentLevelId, CurrentPhaseIndex, CurrentFlowToken).Forget();
    }

    // Gọi khi player chạm cửa thoát đã mở. false = không chuyển (caller tự trả player về Idle).
    public bool TryEnterNextPhase()
    {
        if (_phaseRun == null || !_phaseRun.TryBeginTransition())
            return false;

        EnterNextPhaseFlowAsync().Forget();
        return true;
    }

    private async UniTaskVoid EnterNextPhaseFlowAsync()
    {
        player?.LockInput(PlayerInputLock.LevelFlow);
        _hudGate.Lock(HudLockReason.LevelLoading);

        var flowCts = RestartFlowCts();
        var flowToken = flowCts.Token;

        var nextConfig = _phaseRun.NextConfig;

        try
        {
            await _levelTransition.LoadPhaseWithQuickFadeAsync(
                nextConfig, flowToken,
                LoadPhaseConfigAsync,
                FinishIntroPhaseAsync,
                () => _levelIntro.PrepareCameraBeforeReveal(_currentConfig, true));
        }
        catch (OperationCanceledException)
        {
            // Restart / Home huỷ giữa chừng: index chưa commit (spec §6.4).
            _phaseRun?.CancelTransition();
        }
        finally
        {
            if (_gameStateFlowCts == flowCts && flowToken.IsCancellationRequested)
                EventBus<LevelLoadCanceledEvent>.Raise(new LevelLoadCanceledEvent());
        }
    }

    private async UniTask<bool> LoadPhaseConfigAsync(LevelConfigSO nextConfig, CancellationToken flowToken)
    {
        if (_levelLoader == null || nextConfig == null)
        {
            _phaseRun?.CancelTransition();
            return false;
        }

        var loaded = await _levelLoader.LoadConfigAsync(nextConfig, reuseMapInstance: true, PlayerSpawnMode.KeepState, flowToken);
        if (loaded == null)
        {
            GameLogger.LogError($"[GameManager] Load phase '{nextConfig.name}' failed.");
            _phaseRun?.CancelTransition();
            return false;
        }

        if (levelBackgroundController != null)
            await levelBackgroundController.EnsureBackgroundAsync(loaded.mapType, flowToken);

        // Commit index CHỈ sau khi map phase mới load xong.
        _phaseRun.EnterNextPhase();
        StartPhase(loaded);
        return true;
    }

    // ─── Win Flow ────────────────────────────────────────────────────────────
    private void TriggerLevelComplete(LevelResultType resultType)
    {
        if (_run.IsEnded) return;

        // Multi-Phase: phase chưa phải cuối → hoàn thành phase thay vì Win.
        if (_phaseRun != null && !_phaseRun.IsLastPhase)
        {
            CompletePhase(resultType);
            return;
        }

        _run.TryWin();
        _hudGate.Lock(HudLockReason.LevelEnd);
        _levelTimer.Stop();
        SaveNextLevelProgress();

        EventBus<LevelCompleteEvent>.Raise(new LevelCompleteEvent
        {
            ResultType = resultType
        });

        var winToken = RestartFlowCts().Token;

        FirebaseAnalytics.LogEvent("Level_complete_" + (_currentLevelId + 1));
        LogLevelCompleteEvent();
        EndLevelAttempt(LevelAttemptResult.Win);
        WinFlowAsync(winToken).Forget();
    }

    private async UniTaskVoid WinFlowAsync(CancellationToken ct)
    {
        try
        {
            await UniTask.Yield(cancellationToken: ct);
            player.Win();

            if (cameraController != null)
            {
                cameraController.SetInputEnabled(false);
                cameraController.PlayWinZoomAsync(ct).SuppressCancellationThrow().Forget();
            }

            await UniTask.Delay(
                System.TimeSpan.FromSeconds(winPopupDelay),
                cancellationToken: ct);

            ShowAdsInter("Win_Level");
            RaiseLevelWon();
        }
        catch (System.OperationCanceledException)
        {
        }
    }

    public void LogRewardedAdCompleteForLevel(string placement)
    {
        if (_currentConfig == null) return;

        FirebaseAnalytics.LogEvent("rewarded_ad_complete",
            new Parameter("level_id", _currentLevelId + 1),
            new Parameter("placement", string.IsNullOrEmpty(placement) ? "unknown" : placement));
    }

    private void LogLevelStartEvent()
    {
        FirebaseAnalytics.LogEvent("level_start", new Parameter("level_id", _currentLevelId + 1));
    }

    private void LogLevelCompleteEvent()
    {
        FirebaseAnalytics.LogEvent("level_complete",
            new Parameter("level_id", _currentLevelId + 1),
            new Parameter("duration", GetLevelPlayDurationSec()));
    }

    private void LogLevelFailEvent()
    {
        FirebaseAnalytics.LogEvent("level_fail",
            new Parameter("level_id", _currentLevelId + 1),
            new Parameter("duration", GetLevelPlayDurationSec()));
    }

    private long GetLevelPlayDurationSec() => _run.GetPlayDurationSec(Time.realtimeSinceStartup);

    // Lượt chơi còn mở trong save = app bị kill giữa level → kết thúc (exit / lose) trước khi mở lượt mới.
    private void BeginLevelAttempt()
    {
        var data = DataManager.Instance;
        if (data == null) return;

        if (data.TryEndLevelAttempt(LevelAttemptResult.Exit, out var interrupted))
            LevelAnalytics.LogLevelEnd(interrupted, 0);

        LevelAnalytics.LogLevelStart(data.BeginLevelAttempt(_currentLevelId));
    }

    private void EndLevelAttempt(LevelAttemptResult resultIfNotLost)
    {
        var data = DataManager.Instance;
        if (data != null && data.TryEndLevelAttempt(resultIfNotLost, out var end))
            LevelAnalytics.LogLevelEnd(end, GetLevelPlayDurationSec());
    }

    private void SaveNextLevelProgress()
    {
        DataManager.Instance.SetCurrentLevel(_currentLevelId + 1);
    }

    private int ResolveConfigLevelId(int progressLevelId)
    {
        if (LevelDatabase == null)
        {
            GameLogger.LogError("[GameManager] Cannot resolve level config: LevelDatabaseSO is null.");
            return -1;
        }

        int configLevelId = LevelDatabase.ResolveConfigLevelId(progressLevelId);
        if (configLevelId < 0)
            return -1;

        if (configLevelId != progressLevelId)
        {
            GameLogger.Log(
                $"[GameManager] Progress level {progressLevelId + 1} uses config level {configLevelId + 1}.");
        }

        return configLevelId;
    }

    #region ─── QA / Marketing Debug ──────────────────────────────────────────────────
#if !UNITY_IOS
    public void QaGoToLevel(int levelId)
    {
        player?.ForceStop();
        timeUpCutscene.Cleanup();
        LoadLevel(Mathf.Max(0, levelId), playIntro: false);
    }

    public void QaSkipLevel()
    {
        if (_currentConfig == null) return;

        player?.ForceStop();
        timeUpCutscene.Cleanup();

        SaveNextLevelProgress();
        LoadLevel(_currentLevelId + 1, playIntro: false);
    }
#endif
    #endregion
}