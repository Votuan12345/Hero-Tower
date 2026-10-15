using System;
using System.Collections.Generic;
using System.Threading;
using AppsFlyerSDK;
using Cysharp.Threading.Tasks;
using Firebase.Analytics;
using HeroTower.Camera;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Level;
using HeroTower.Map;
using HeroTower.Player;
using HeroTower.Shared;
using HeroTower.UI;
using UnityEngine;

public sealed class GameManager : Singleton<GameManager>
{
    [SerializeField] private bool enableLog = true;
    [SerializeField] private NodeEffectController nodeEffectController;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private LevelDatabaseSO levelDatabaseNormal;
    [SerializeField] private LevelDatabaseSO levelDatabaseTapJoy;
    [SerializeField] private PlayerController player;
    [SerializeField] private GameplayTutorialManager gameplayTutorialManager;
    [SerializeField] private BoosterTutorialManager boosterTutorialManager;
    [SerializeField] private TeleportTutorialManager teleportTutorialManager;
    [SerializeField] private WeaponTrapTutorialManager weaponTrapTutorialManager;
    [SerializeField] private LeverTutorialManager leverTutorialManager;
    [SerializeField] private Transform mapParent;
    [SerializeField] private Transform entityRoot;
    [SerializeField] private float winPopupDelay = 2.0f;
    [SerializeField] private int maxRevivesPerLevel = 10;
    [SerializeField] private LevelBackgroundController levelBackgroundController;
    [SerializeField] private LevelTimeUpCutsceneController timeUpCutscene = new();
    [SerializeField] private float offerPopupDelayAfterWinShown = 1.5f;

    [Header("Coin Reward Fly")]
    [SerializeField] private RewardCollector rewardCollector;
    [SerializeField] private RewardValue coinRewardPrefab;

    [Header("Key Reward Fly")]
    [SerializeField] private RewardValue keyRewardPrefab;

    [Header("Combat Feel")]
    [SerializeField] private CombatFeelPresetDatabaseSO playerAttackFeelDatabase;
    [SerializeField] private CombatFeelPresetDatabaseSO enemyAttackFeelDatabase;

    private int _reviveCount;
    private const int CoinEarned = 200;

    private LevelLoader _levelLoader;
    private LevelConfigSO _currentConfig;
    private int _currentLevelId;
    private int _currentConfigLevelId = -1;
    private int _enemyRemaining;
    private bool _pendingTreasure;
    private CancellationTokenSource _pendingPopupsAfterWinCts;
    private bool _levelCompleted;
    private bool _levelFailed;
    private CancellationTokenSource _gameStateFlowCts;

    private readonly RewardRoomKeyTracker _rewardRoomKeyTracker = new();
    private PhaseRunState _phaseRun;
    private bool _phaseGoalSequenceDone;
    private readonly LevelIntroFlow _levelIntro = new();
    private readonly LevelTransitionFlow _levelTransition = new();

    private const float FadeGoHomeDuration = 0.3f;
    private const float FadeGoHomeDelay = 0.12f;

    private const float FadeReviveDuration = 0.3f;
    private const float FadeReviveDelay = 0.18f;

    private UnityEngine.Camera _mainCamera;

    private enum LoseReason
    {
        EnemyOrTrap,
        Timeout
    }

    private LoseReason _currentLoseReason;
    private float _levelPlayStartTime = -1f;
    private bool _movementWasPausedForTimeout;
    private bool _missingTapJoyDbLogged;

    private const float TimeUpIdleFailsafeSeconds = 10f;
    private const float MinReviveCountdownSeconds = 30f;

    private enum LevelTransitionMode
    {
        LoadingScreen,
        QuickFade
    }

    public NodeEffectController NodeEffectController => nodeEffectController;
    public bool CanRevive => _reviveCount < maxRevivesPerLevel;
    public int CurrentProgressLevelId => _currentLevelId;
    public int CurrentConfigLevelId => _currentConfigLevelId;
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
    public CameraController CameraController => cameraController;
    public CancellationToken CurrentFlowToken => _gameStateFlowCts?.Token ?? CancellationToken.None;
    public GameplayTutorialManager GameplayTutorialManager => gameplayTutorialManager;
    public BoosterTutorialManager BoosterTutorialManager => boosterTutorialManager;
    public LeverTutorialManager LeverTutorialManager => leverTutorialManager;
    public TeleportTutorialManager TeleportTutorialManager => teleportTutorialManager;
    public WeaponTrapTutorialManager WeaponTrapTutorialManager => weaponTrapTutorialManager;
    public CombatFeelPresetDatabaseSO PlayerAttackFeelDatabase => playerAttackFeelDatabase;
    public CombatFeelPresetDatabaseSO EnemyAttackFeelDatabase => enemyAttackFeelDatabase;
    public bool IsLevelActive => _currentConfig != null;
    public bool IsLevelEnded => _levelCompleted || _levelFailed;
    public PhaseRunState PhaseRun => _phaseRun;
    private int CurrentPhaseIndex => _phaseRun?.CurrentPhaseIndex ?? 0;
    public bool IsReviveInProgress { get; private set; }
    public bool IsPhaseExitRevealRunning { get; private set; }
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
        _levelIntro.Initialize(cameraController, player);
        _levelTransition.Initialize(cameraController, player);
        _mainCamera = UnityEngine.Camera.main;
    }

    private void OnEnable()
    {
        EventBus<EnemyDefeatedEvent>.Subscribe(HandleEnemyDefeated);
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
        EventBus<EnemyDefeatedEvent>.Unsubscribe(HandleEnemyDefeated);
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
        CancelPendingPopupsAfterWin();

        _levelIntro.Dispose();
    }

    #endregion

    private void Start()
    {
        if (ManagerAds.ins != null)
        {
            ManagerAds.ins.ShowBanner();
        }
    }

    public void LoadLevel(int levelId, bool playIntro = true)
    {
        LoadLevelFlowAsync(levelId, playIntro, LevelTransitionMode.LoadingScreen).Forget();
    }

    private async UniTaskVoid LoadLevelFlowAsync(int levelId, bool playIntro, LevelTransitionMode transitionMode)
    {
        _gameStateFlowCts?.Cancel();
        _gameStateFlowCts?.Dispose();
        var flowCts = new CancellationTokenSource();
        _gameStateFlowCts = flowCts;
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
                UIManager.Instance?.HideLoadingLevel();
        }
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

        var config = await _levelLoader.LoadLevelAsync(configLevelId, reuseMapInstance, flowToken);
        if (config == null) return;

        BoosterManager.Instance?.SetLevelContext(config, progressLevelId);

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

        // ─── Run (1 lần mỗi lượt chơi level) ───
        _phaseRun = config != null ? new PhaseRunState(config) : null;
        _pendingTreasure = DataManager.Instance?.HasEnoughKeys() == true;
        _reviveCount = 0;
        _levelPlayStartTime = -1f;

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

        RelicManager.Instance?.BeginRun(_currentLevelId, _currentConfig);
        RaisePhaseStarted();
    }

    // Phase 2/3 (Multi-Phase): reset state theo map, giữ state theo run.
    private void StartPhase(LevelConfigSO config)
    {
        if (!ApplyPhaseState(config))
        {
            GameLogger.LogError("[GameManager] StartPhase failed: config is null.");
            return;
        }

        RelicManager.Instance?.EnterPhase(CurrentPhaseIndex, config);
        RaisePhaseStarted();
    }

    private bool ApplyPhaseState(LevelConfigSO config)
    {
        _currentConfig = config;
        _enemyRemaining = CountEnemyTargets(config);
        _levelCompleted = false;
        _levelFailed = false;
        _phaseGoalSequenceDone = false;
        _movementWasPausedForTimeout = false;
        _currentLoseReason = LoseReason.EnemyOrTrap;
        PlayerPendingDamageQueue.Clear();
        player?.SetTimeUpLock(false);
        UIManager.Instance?.InGameUI?.SetBoosterBarInteractable(true);

        RefreshSwordBoosterInteractable();
        RefreshGodBlessingBooster();

        if (_currentConfig == null)
            return false;

        UIManager.Instance?.InGameUI?.StopCountdown();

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
        player?.ForceStop();
        timeUpCutscene.Cleanup();
        RelicManager.Instance?.EndRun();
        GoHomeFlowAsync().Forget();
    }

    private async UniTaskVoid GoHomeFlowAsync()
    {
        _gameStateFlowCts?.Cancel();
        _gameStateFlowCts?.Dispose();
        _gameStateFlowCts = new CancellationTokenSource();

        try
        {
            _levelIntro.CancelIntro();
            UIManager.Instance?.InGameUI?.SetIntroMode(false);
            cameraController?.SetInputEnabled(true);

            player?.SetInputEnabled(false);

            if (UIManager.Instance?.FadeUI != null)
                await UIManager.Instance.FadeUI.FadeInAsync(duration: FadeGoHomeDuration);

            _levelLoader?.UnloadCurrentLevel(clearThemedPools: true);
            _levelLoader?.ReleaseAddressableEntities();
            levelBackgroundController?.ReleaseAll();

            _currentConfig = null;
            _phaseRun = null;
            _enemyRemaining = 0;
            _pendingTreasure = false;
            _levelCompleted = false;
            _levelFailed = false;
            _reviveCount = 0;

            UIManager.Instance?.InGameUI?.StopCountdown();
            player?.SetTimeUpLock(false);
            UIManager.Instance?.InGameUI?.SetBoosterBarInteractable(true);
            UIManager.Instance?.ShowHome();

            if (UIManager.Instance?.FadeUI != null)
                await UIManager.Instance.FadeUI.FadeOutAsync(duration: FadeGoHomeDuration, delay: FadeGoHomeDelay);
        }
        catch (System.OperationCanceledException)
        {
        }
    }

    public void OnRevive()
    {
        _levelFailed = false;
        // TODO: Respawn player
    }

    public MapType GetMapType(int level)
    {
        if (LevelDatabase == null) return default(MapType);

        var levelConfig = LevelDatabase.GetConfigForProgressLevel(level);

        if (levelConfig == null) return default(MapType);
        return levelConfig.mapType;
    }

    public void ShowWinPopup()
    {
        var nextLevel = _currentLevelId + 1;

        UIManager.Instance?.ShowWinPopup(
            new WinData
            {
                LevelId = nextLevel,
                CoinEarned = CoinEarned
            },
            onClosed: HandleWinPopupClosed,
            onShown: HandleWinPopupShown,
            onMultiplyClicked: CancelPendingPopupsAfterWin
        );
    }

    public void ShowLosePopup()
    {
        bool canRevive = _reviveCount < maxRevivesPerLevel;

        Action onRevive = _currentLoseReason == LoseReason.Timeout
            ? ExecuteReviveFromTimeoutAsync
            : ExecuteReviveAsync;

        UIManager.Instance?.ShowLosePopup(
            onRestart: RestartLevel,
            onRevive: onRevive,
            canRevive: canRevive
        );
    }

    public void ShowAdsInter(string placement)
    {
        // Kịch bản Normal: không bắn inter ở level 1 (inter đầu sau level 2). TapJoy: từ level 1.
        if (!AdsScenario.AllowsInterAtLevel(AdsScenario.Current, _currentLevelId))
            return;

        var adsCountDown = AdsCountDownManager.Instance;

        if (adsCountDown != null &&
            adsCountDown.ConsumeRewardedEndGameSkip())
        {
            return;
        }

        adsCountDown?.ShowInterAds(placement);
    }

    // Backup inter: chỉ kịch bản TapJoy khi remote ads_backup_inter_enabled = true (Normal không có Backup).
    // Bắn thêm khi chạm node hợp lệ (inter win/lose vẫn giữ), dùng chung thời gian chờ với inter end level.
    // Bỏ qua node có item phải xem Reward ads (node đó tự mở RV).
    public void ShowBackupAdsInter(MapNode node)
    {
        var scenario = AdsScenario.Current;
        if (!AdsScenario.AllowsBackupInter(scenario, AdsSegmentService.IsBackupInterEnabled)) return;
        if (!AdsScenario.AllowsInterAtLevel(scenario, _currentLevelId)) return;
        if (node == null || HasRewardedAdItem(node)) return;

        AdsCountDownManager.Instance?.ShowInterAds("Backup_NodeTap");
    }

    private static bool HasRewardedAdItem(MapNode node)
    {
        var entities = node.Entities;
        for (int i = 0; i < entities.Count; i++)
        {
            if (entities[i] is ItemEntity item && item.IsActive && item.RequireRewardedAd)
                return true;
        }

        return false;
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

    private async void ExecuteReviveAsync()
    {
        if (_reviveCount >= maxRevivesPerLevel) return;

        _reviveCount++;
        _levelFailed = false;
        IsReviveInProgress = true;
        RelicManager.Instance?.NotifyRevived();

        try
        {
            EnsureReviveCountdown();

            var deadState = player.StateMachine.DeadState;
            int revivePower = deadState.RevivePower;
            var hasPendingMovement = player.PendingMoveDestination != null;

            player.Revive(revivePower);
            player.SetInputEnabled(false);
            player.ShowRevivePowerVFX();

            UIManager.Instance.InGameUI.SetGameplayHudInputEnabled(true);

            await UIManager.Instance.FadeUI.FadeOutAsync(duration: FadeReviveDuration, delay: FadeReviveDelay);

            await UniTask.Delay(System.TimeSpan.FromSeconds(0.25f), cancellationToken: _gameStateFlowCts?.Token ?? CancellationToken.None);

            player.ReleaseRangeAttackHold();

            if (hasPendingMovement)
                player.ResumePendingMovement();
            else
                player.ResolveCurrentNode();
        }
        finally
        {
            IsReviveInProgress = false;
        }
    }

    private async void ExecuteReviveFromTimeoutAsync()
    {
        if (_reviveCount >= maxRevivesPerLevel) return;

        _reviveCount++;
        _levelFailed = false;
        IsReviveInProgress = true;
        RelicManager.Instance?.NotifyRevived();

        try
        {
            timeUpCutscene.Cleanup();
            cameraController?.SnapToFollowTarget();
            cameraController?.SetInputEnabled(true);

            player?.SetTimeUpLock(false);
            UIManager.Instance.InGameUI?.SetBoosterBarInteractable(true);
            UIManager.Instance.InGameUI?.SetGameplayHudInputEnabled(true);
            EnsureReviveCountdown();

            await UIManager.Instance.FadeUI.FadeOutAsync(duration: FadeReviveDuration, delay: FadeReviveDelay);

            if (_movementWasPausedForTimeout)
            {
                _movementWasPausedForTimeout = false;
                player?.PlayMoveVisualOnly();
                player?.ResumeMovementInPlace();
            }
        }
        finally
        {
            IsReviveInProgress = false;
        }
    }

    private void EnsureReviveCountdown()
    {
        if (_currentConfig == null || _currentConfig.timerSeconds <= 0f)
            return;

        // Xong goal phase (đang đi tới cửa thoát) → countdown đã dừng, revive không bật lại (M10).
        if (_phaseRun != null && _phaseRun.IsPhaseCompleted)
            return;

        UIManager.Instance.InGameUI?.EnsureCountdownAtLeast(MinReviveCountdownSeconds, HandleLevelTimeUp);
    }

    private async UniTaskVoid ContinueMovementAfterReviveAsync(MapNode destination)
    {
        try
        {
            await player.MoveToNodeCenterAsync(destination, _gameStateFlowCts?.Token ?? CancellationToken.None);
            player.ResolveCurrentNode();
        }
        catch (OperationCanceledException)
        {
        }
    }

    public void ShowTreasurePopup()
    {
        var unlockedItems = GetUnlockedItemsAtLevel(_currentLevelId);
        UIManager.Instance?.ShowTreasurePopup(
            onClosed: NextLevel
        );
    }

    public void PlayShake(CameraShakeType shakeType) => cameraController?.PlayShake(shakeType);

    public void SnapCameraToPlayer() => cameraController?.SnapToFollowTarget();

    public async UniTask PlayCoinRewardFlyAsync(int amount, Vector3 worldSpawnPosition, CancellationToken ct)
    {
        if (amount <= 0) return;

        var currencyDisplay = UIManager.Instance?.CurrencyDisplay;
        if (rewardCollector == null || coinRewardPrefab == null || currencyDisplay == null)
        {
            DataManager.Instance?.AddCurrency(amount);
            return;
        }

        currencyDisplay.BeginManualUpdate();

        var startValue = DataManager.Instance?.PlayerData.Currency ?? 0;
        DataManager.Instance?.AddCurrency(amount);

        var runningTotal = startValue;

        void OnCoinLanded(int value)
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxCoinFly);
            runningTotal += value;
            currencyDisplay.ApplyManualValue(runningTotal);
        }

        rewardCollector.OnRewardCollected += OnCoinLanded;

        try
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxCoinAppear);

            var uiPosition = WorldToUiPosition(worldSpawnPosition);
            await rewardCollector.CollectRewards(currencyDisplay.CoinFlyTarget, amount, coinRewardPrefab, uiPosition, ct);
        }
        finally
        {
            rewardCollector.OnRewardCollected -= OnCoinLanded;
            currencyDisplay.EndManualUpdate();
        }
    }

    public async UniTask PlayKeyRewardFlyAsync(int amount, Vector3 worldSpawnPosition, CancellationToken ct)
    {
        if (amount <= 0) return;

        var keyDisplay = UIManager.Instance?.InGameUI?.RewardKeyDisplay;
        if (rewardCollector == null || keyRewardPrefab == null || keyDisplay == null)
        {
            DataManager.Instance?.AddKeyCollected(amount);
            CheckAllKeysCollected();
            return;
        }

        var startValue = DataManager.Instance?.GetKeyCollected() ?? 0;

        keyDisplay.BeginManualUpdate(); 
        keyDisplay.ApplyManualValue(startValue);

        DataManager.Instance?.AddKeyCollected(amount);
        CheckAllKeysCollected();

        var runningTotal = startValue;

        void OnKeyLanded(int value)
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxCoinFly); 
            runningTotal += value;
            keyDisplay.ApplyManualValue(runningTotal);
        }

        rewardCollector.OnRewardCollected += OnKeyLanded;

        try
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxCoinAppear); 

            var uiPosition = WorldToUiPosition(worldSpawnPosition);
            var showTask = keyDisplay.ShowAsync(ct);
            var flyTask = rewardCollector.CollectRewards(keyDisplay.KeyFlyTarget, amount, keyRewardPrefab, uiPosition, ct);

            await UniTask.WhenAll(showTask, flyTask);
        }
        finally
        {
            rewardCollector.OnRewardCollected -= OnKeyLanded;
            keyDisplay.EndManualUpdate();
        }

        keyDisplay.HideAfterDelayAsync(ct).Forget();
    }

    private Vector3 WorldToUiPosition(Vector3 worldPosition)
    {
        if (_mainCamera == null)
            _mainCamera = UnityEngine.Camera.main;

        return _mainCamera != null ? _mainCamera.WorldToScreenPoint(worldPosition) : worldPosition;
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
        if (_levelPlayStartTime < 0f)
            _levelPlayStartTime = Time.realtimeSinceStartup;
        UIManager.Instance?.InGameUI?.StartCountdown(_currentConfig.timerSeconds, HandleLevelTimeUp);
    }

    private void HandleEnemyDefeated(EnemyDefeatedEvent evt)
    {
        if (_currentConfig == null || _levelCompleted || _levelFailed) return;
        _enemyRemaining = Mathf.Max(0, _enemyRemaining - 1);
    }

    private void HandleBossDefeated(BossDefeatedEvent evt)
    {
        if (_currentConfig == null || _levelCompleted || _levelFailed) return;

        _enemyRemaining = Mathf.Max(0, _enemyRemaining - 1);

        if (_currentConfig.levelType == LevelType.Boss)
        {
            TriggerLevelComplete(LevelResultType.BossDefeated);
            return;
        }
    }

    private void HandleItemCollected(ItemCollectedEvent evt)
    {
        if (_currentConfig == null || _levelCompleted || _levelFailed) return;
        if (evt.ItemType != ItemType.Key) return;

        DataManager.Instance?.AddKeyCollected(Mathf.Max(1, evt.Value));
        CheckAllKeysCollected(); 
    }

    private void CheckAllKeysCollected()
    {
        var dataManager = DataManager.Instance;
        if (dataManager?.HasEnoughKeys() != true)
            return;

        _pendingTreasure = true;
        EventBus<AllKeysCollectedEvent>.Raise(new AllKeysCollectedEvent
        {
            TotalCollected = dataManager.GetKeyCollected()
        });
    }

    private void HandleLevelFailed(LevelFailedEvent evt)
    {
        if (_levelCompleted || _levelFailed) return;

        UIManager.Instance?.InGameUI?.SetGameplayHudInputEnabled(false);

        _levelFailed = true;

        _currentLoseReason = LoseReason.EnemyOrTrap;
        UIManager.Instance?.InGameUI?.PauseCountdown();

        _gameStateFlowCts?.Cancel();
        _gameStateFlowCts?.Dispose();
        _gameStateFlowCts = new CancellationTokenSource();

        FirebaseAnalytics.LogEvent("Level_fail_" + (_currentLevelId + 1));
        LogLevelFailEvent();
        LoseFlowAsync(_gameStateFlowCts.Token).Forget();
    }

    private async UniTask LoseFlowAsync(CancellationToken token)
    {
        await UniTask.WaitForSeconds(1f, cancellationToken: token);

        ShowAdsInter("Lose_Level");
        ShowLosePopup();
    }

    private void HandleCoinCollected(CoinCollectedEvent evt)
    {
        if (_currentConfig == null || _levelCompleted || _levelFailed) return;
        DataManager.Instance.AddCurrency(evt.Value);
    }

    private void HandlePrincessSaved(PrincessRescuedEvent evt)
    {
        if (_currentConfig == null || _levelCompleted || _levelFailed) return;
        _phaseGoalSequenceDone = true;
        TriggerLevelComplete(LevelResultType.PrincessRescued);
    }

    private void HandleEndRoomRescued(EndRoomRescuedEvent evt)
    {
        if (_currentConfig == null || _levelCompleted || _levelFailed) return;
        _phaseGoalSequenceDone = true;
        TriggerLevelComplete(LevelResultType.EndRoomRescued);
    }

    private void HandleEntityDespawnRequested(EntityDespawnRequestedEvent evt)
    {
        if (evt.Entity == null) return;
        _levelLoader?.DespawnEntity(evt.Entity);
    }

    private void HandleLevelTimeUp()
    {
        if (_currentConfig == null || _levelCompleted || _levelFailed) return;

        HandleLevelTimeUpFlowAsync(_gameStateFlowCts?.Token ?? CancellationToken.None).Forget();
    }

    private async UniTaskVoid HandleLevelTimeUpFlowAsync(CancellationToken token)
    {
        try
        {
            player?.SetTimeUpLock(true);
            cameraController?.SetInputEnabled(false);
            UIManager.Instance?.InGameUI?.SetBoosterBarInteractable(false);

            _movementWasPausedForTimeout = player != null && player.IsMovingAlongPath;

            if (_movementWasPausedForTimeout)
            {
                player?.PauseMovementInPlace();
            }
            else
            {
                var idleTask = UniTask.WaitUntil(
                    () => player == null || player.StateMachine.IsState<PlayerIdleState>(),
                    cancellationToken: token);
                var failsafeTask = UniTask.Delay(
                    TimeSpan.FromSeconds(TimeUpIdleFailsafeSeconds),
                    cancellationToken: token);

                await UniTask.WhenAny(idleTask, failsafeTask);
            }

            if (_levelCompleted || _levelFailed
                || (player != null && player.StateMachine.IsState<PlayerDeadState>()))
            {
                player?.SetTimeUpLock(false);
                cameraController?.SetInputEnabled(true);
                UIManager.Instance?.InGameUI?.SetBoosterBarInteractable(true);
                return;
            }

            player?.PlayIdleVisualOnly();

            await timeUpCutscene.PlayAsync(_currentConfig, token);
            await UniTask.Delay(System.TimeSpan.FromSeconds(0.8f), cancellationToken: token);

            _currentLoseReason = LoseReason.Timeout;
            _levelFailed = true;

            _gameStateFlowCts?.Cancel();
            _gameStateFlowCts?.Dispose();
            _gameStateFlowCts = new CancellationTokenSource();

            EventBus<LevelTimeExpiredEvent>.Raise(new LevelTimeExpiredEvent { LevelId = _currentLevelId });
            FirebaseAnalytics.LogEvent("Level_timeout_" + (_currentLevelId + 1));
            LogLevelFailEvent();

            ShowAdsInter("Lose_Level");
            ShowLosePopup();
        }
        catch (OperationCanceledException)
        {
            timeUpCutscene.Cleanup();
            player?.SetTimeUpLock(false);
            UIManager.Instance?.InGameUI?.SetBoosterBarInteractable(true);
            cameraController?.SetInputEnabled(true);
        }
    }

    private void HandleIdleStateEntered()
    {
        RefreshSwordBoosterInteractable();
        RefreshGodBlessingBooster();
        PlayerPendingDamageQueue.ProcessPendingAsync(player);
    }

    public void CheckInteractableSwordBooster() => HandleIdleStateEntered();

    private void HandleMovementStarted()
    {
        var ingameUI = UIManager.Instance.InGameUI;

        ingameUI.SetInteractableSwordBooster(false);
        ingameUI.SetInteractableGodBlessingBooster(false);
    }

    private void RefreshSwordBoosterInteractable()
    {
        var interactable = BoosterManager.Instance != null
                           && BoosterManager.Instance.HasAvailableDivineSwordTarget();

        UIManager.Instance?.InGameUI?.SetInteractableSwordBooster(interactable);
    }

    private void RefreshGodBlessingBooster()
    {
        UIManager.Instance?.InGameUI?.SetInteractableGodBlessingBooster(true);
    }

    // ─── Phase Flow (Multi-Phase) ────────────────────────────────────────────
    // Không lưu tiến độ / không LevelCompleteEvent / không analytics. _levelCompleted giữ false
    // vì player vẫn có thể chết trên đường tới cửa thoát.
    private void CompletePhase(LevelResultType resultType)
    {
        if (!_phaseRun.TryCompletePhase()) return;

        UIManager.Instance?.InGameUI?.StopCountdown();

        EventBus<PhaseGoalCompletedEvent>.Raise(new PhaseGoalCompletedEvent
        {
            PhaseIndex = _phaseRun.CurrentPhaseIndex,
            ResultType = resultType
        });

        PhaseExitRevealFlowAsync(CurrentFlowToken).Forget();
    }

    private async UniTaskVoid PhaseExitRevealFlowAsync(CancellationToken ct)
    {
        IsPhaseExitRevealRunning = true;

        try
        {
            await UniTask.Yield(ct);

            // Boss: event raise giữa PlayerAttackState → chờ về Idle.
            // Princess / End Room: state không tự về Idle → dùng cờ do handler đặt.
            var goalDone = UniTask.WaitUntil(
                () => _phaseGoalSequenceDone
                      || player == null
                      || player.StateMachine.IsState<PlayerIdleState>(),
                cancellationToken: ct);
            var failsafe = UniTask.Delay(TimeSpan.FromSeconds(TimeUpIdleFailsafeSeconds), cancellationToken: ct);
            await UniTask.WhenAny(goalDone, failsafe);

            if (player == null || player.StateMachine.IsState<PlayerDeadState>())
                return;

            var door = FindPhaseExitDoor();
            if (door == null)
                GameLogger.LogError($"[GameManager] Phase {CurrentPhaseIndex + 1}: không tìm thấy cửa thoát phase (DoorDataSO.isPhaseExit).");
            else
                await player.RevealPhaseExitAsync(door, ct);

            ct.ThrowIfCancellationRequested();

            player.ResumeAfterPhaseGoal();
            UIManager.Instance?.InGameUI?.SetGameplayHudInputEnabled(true);
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            IsPhaseExitRevealRunning = false;
        }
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
        player?.SetInputEnabled(false);
        UIManager.Instance?.InGameUI?.SetGameplayHudInputEnabled(false);

        ShowAdsInter("Phase_Exit");

        _gameStateFlowCts?.Cancel();
        _gameStateFlowCts?.Dispose();
        var flowCts = new CancellationTokenSource();
        _gameStateFlowCts = flowCts;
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
                UIManager.Instance?.HideLoadingLevel();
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

    private static DoorEntity FindPhaseExitDoor()
    {
        var map = MapController.Current;
        if (map == null) return null;

        foreach (var node in map.GetAllNodes())
        {
            if (node == null) continue;

            foreach (var entity in node.BaseEntities)
            {
                if (entity is DoorEntity { IsPhaseExit: true } door)
                    return door;
            }
        }

        return null;
    }

    // ─── Win Flow ────────────────────────────────────────────────────────────
    private void TriggerLevelComplete(LevelResultType resultType)
    {
        if (_levelCompleted || _levelFailed) return;

        // Multi-Phase: phase chưa phải cuối → hoàn thành phase thay vì Win.
        if (_phaseRun != null && !_phaseRun.IsLastPhase)
        {
            CompletePhase(resultType);
            return;
        }

        UIManager.Instance.InGameUI.SetGameplayHudInputEnabled(false);

        _levelCompleted = true;
        UIManager.Instance?.InGameUI?.StopCountdown();
        SaveNextLevelProgress();

        EventBus<LevelCompleteEvent>.Raise(new LevelCompleteEvent
        {
            ResultType = resultType
        });

        _gameStateFlowCts?.Cancel();
        _gameStateFlowCts?.Dispose();
        _gameStateFlowCts = new CancellationTokenSource();

        FirebaseAnalytics.LogEvent("Level_complete_" + (_currentLevelId + 1));
        LogLevelCompleteEvent();
        LogAppsFlyerLevelAchieved(_currentLevelId + 1);
        WinFlowAsync(_gameStateFlowCts.Token).Forget();
    }

    private async UniTaskVoid WinFlowAsync(CancellationToken ct)
    {
        try
        {
            await UniTask.Yield(cancellationToken: ct);
            player.Win();

            await UniTask.Delay(
                System.TimeSpan.FromSeconds(winPopupDelay),
                cancellationToken: ct);

            ShowAdsInter("Win_Level");
            ShowWinPopup();
        }
        catch (System.OperationCanceledException)
        {
        }
    }

    private void HandleWinPopupClosed()
    {
        CancelPendingPopupsAfterWin();

        if (_pendingTreasure)
        {
            _pendingTreasure = false;
            ShowTreasurePopup();
            return;
        }

        NextLevel();
    }

    private void HandleWinPopupShown()
    {
        CancelPendingPopupsAfterWin();
        _pendingPopupsAfterWinCts = CancellationTokenSource.CreateLinkedTokenSource(CurrentFlowToken);
        ShowPendingOfferAfterWinAsync(_pendingPopupsAfterWinCts.Token).Forget();
    }

    // Hủy offer/Rate đang chờ delay khi Win popup đóng hoặc user bấm x2 Ads,
    // tránh popup bật lên đè Treasure / level mới. Popup bị hủy chưa bị tính là đã hiện
    // nên sẽ tự dời sang end level kế tiếp.
    private void CancelPendingPopupsAfterWin()
    {
        if (_pendingPopupsAfterWinCts == null) return;

        _pendingPopupsAfterWinCts.Cancel();
        _pendingPopupsAfterWinCts.Dispose();
        _pendingPopupsAfterWinCts = null;
    }

    // Ads offer và Rate cùng hiện đè lên Win popup nên chỉ hiện 1 cái: offer ưu tiên,
    // Rate bị chen ngang thì vẫn còn "đến hạn" và tự dời sang end level kế tiếp.
    private async UniTaskVoid ShowPendingOfferAfterWinAsync(CancellationToken token)
    {
        int completedLevel = _currentLevelId + 1;
        bool hasPendingOffer = AdsOfferManager.Instance != null && AdsOfferManager.Instance.HasPendingOffer;

        if (!hasPendingOffer && !IsRatePopupDue(completedLevel))
            return;

        try
        {
            await UniTask.Delay(TimeSpan.FromSeconds(offerPopupDelayAfterWinShown), ignoreTimeScale: true, cancellationToken: token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (AdsOfferManager.Instance != null && AdsOfferManager.Instance.TryConsumePendingOffer(out var offerType))
        {
            UIManager.Instance?.ShowAdsOfferPopup(offerType);
            return;
        }

        if (IsRatePopupDue(completedLevel) && UIManager.Instance != null &&
            UIManager.Instance.ShowRatePopup(completedLevel))
        {
            DataManager.Instance?.MarkRatePopupShown(completedLevel);
        }
    }

    private static bool IsRatePopupDue(int completedLevel)
    {
        var playerData = DataManager.Instance?.PlayerData;
        if (playerData == null) return false;

        return RatePopupRule.IsDue(completedLevel, playerData.LastRatePopupShownLevel, playerData.HasRatedApp);
    }

    public void LogRewardedAdCompleteForLevel(string placement)
    {
        if (_currentConfig == null) return;

        FirebaseAnalytics.LogEvent("rewarded_ad_complete",
            new Parameter("level_id", _currentLevelId + 1),
            new Parameter("level_type", LevelSetSelector.ToStoredValue(LevelSetService.Active)), // normal | tapjoy
            new Parameter("placement", string.IsNullOrEmpty(placement) ? "unknown" : placement));
    }

    private void LogLevelStartEvent()
    {
        if (LevelSetService.Active == LevelSet.TapJoy)
            FirebaseAnalytics.LogEvent("level_tj_start", new Parameter("level_id", _currentLevelId + 1));
        else
            FirebaseAnalytics.LogEvent("level_start", new Parameter("level_id", _currentLevelId + 1));
    }

    private void LogLevelCompleteEvent()
    {
        string name = LevelSetService.Active == LevelSet.TapJoy ? "level_tj_complete" : "level_complete";
        FirebaseAnalytics.LogEvent(name,
            new Parameter("level_id", _currentLevelId + 1),
            new Parameter("duration", GetLevelPlayDurationSec()));
    }

    private void LogLevelFailEvent()
    {
        string name = LevelSetService.Active == LevelSet.TapJoy ? "level_tj_fail" : "level_fail";
        FirebaseAnalytics.LogEvent(name,
            new Parameter("level_id", _currentLevelId + 1),
            new Parameter("duration", GetLevelPlayDurationSec()));
    }

    private long GetLevelPlayDurationSec()
    {
        if (_levelPlayStartTime < 0f) return 0;
        return Mathf.RoundToInt(Time.realtimeSinceStartup - _levelPlayStartTime);
    }

    private static void LogAppsFlyerLevelAchieved(int level)
    {
        AppsFlyer.sendEvent("af_level_achieved", new Dictionary<string, string>
        {
            { AFInAppEvents.LEVEL, level.ToString() }
        });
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

    private static int CountEnemyTargets(LevelConfigSO config)
    {
        if (config == null) return 0;
        var count = 0;
        foreach (var spawnConfig in config.spawnConfigs)
        {
            foreach (var entry in spawnConfig.entities)
                if (entry?.data is EnemyDataSO)
                {
                    count++;
                }
                else if (entry?.data is RewardRoomDataSO rewardRoom && rewardRoom.HasAmbushEnemy)
                {
                    count++;
                }
        }

        return count;
    }

    private static List<ItemDataSO>
        GetUnlockedItemsAtLevel(int levelId)
    {
        var result = new List<ItemDataSO>();
        var db = DataManager.Instance?.ItemUnlockDatabase;
        if (db == null) return result;

        foreach (var entry in db.GetAll())
        {
            if (entry?.item != null && entry.unlockAtLevel == levelId)
                result.Add(entry.item);
        }

        return result;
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
        UIManager.Instance?.InGameUI?.ResetHiddenWhenLoadLevel();
        LoadLevel(_currentLevelId + 1, playIntro: false);
    }
#endif
    #endregion
}