using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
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
    [SerializeField] private LevelDatabaseSO levelDatabase;
    [SerializeField] private PlayerController player;
    [SerializeField] private Transform mapParent;
    [SerializeField] private Transform entityRoot;
    [SerializeField] private float winPopupDelay = 2.0f;
    [SerializeField] private int maxRevivesPerLevel = 10;
    [SerializeField] private MapTypeVisualConfigSO themeVisualConfig;
    [SerializeField] private LevelBackgroundController levelBackgroundController;
    [SerializeField] private LevelTimeUpCutsceneController timeUpCutscene = new();
    
    private int _reviveCount;
    private const int CoinEarned = 200;

    private LevelLoader _levelLoader;
    private LevelConfigSO _currentConfig;
    private int _currentLevelId;
    private int _currentConfigLevelId = -1;
    private int _enemyRemaining;
    private bool _pendingTreasure;
    private bool _levelCompleted;
    private bool _levelFailed;
    private CancellationTokenSource _gameStateFlowCts;
    private CancellationTokenSource _introCts;
    private bool _introRunning;
    private bool _introCompletionHandled;
    private bool _introduced;
    private readonly RewardRoomKeyTracker _rewardRoomKeyTracker = new();
    
    private const float LoadingFadeDuration = 0.15f;
    private const float QuickFadeDuration = 0.12f;
    private const float MinLoadingVisibleTime = 1f;
    private const float MinQuickFadeVisibleTime = 0.15f;

    private const float FadeGoHomeDuration = 0.3f;
    private const float FadeGoHomeDelay = 0.12f;

    private const float FadeReviveDuration = 0.3f;
    private const float FadeReviveDelay = 0.18f;

    private enum LoseReason
    {
        EnemyOrTrap,
        Timeout
    }

    private LoseReason _currentLoseReason;
    private bool _movementWasPausedForTimeout;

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
    public LevelDatabaseSO LevelDatabase => levelDatabase;
    public CameraController CameraController => cameraController;
    
    #region Unity Event

    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);
        GameLogger.EnableLogging = enableLog;
        _levelLoader = new LevelLoader(levelDatabase, player, mapParent, entityRoot);
        timeUpCutscene.Initialize(cameraController, player);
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
            player.MovementCompleted += HandleMovementCompleted;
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
            player.MovementCompleted -= HandleMovementCompleted;
        }

        _gameStateFlowCts?.Cancel();
        _gameStateFlowCts?.Dispose();
        _gameStateFlowCts = null;

        _introCts?.Cancel();
        _introCts?.Dispose();
        _introCts = null;
    }

    #endregion

    // ─── Level Loading ──────────────────────────────────────────────────────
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

        try
        {
            if (transitionMode == LevelTransitionMode.LoadingScreen)
                await LoadLevelWithLoadingScreenAsync(levelId, playIntro, flowToken);
            else
                await LoadLevelWithQuickFadeAsync(levelId, playIntro, flowToken);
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

    private async UniTask LoadLevelWithLoadingScreenAsync(int levelId, bool playIntro, CancellationToken flowToken)
    {
        PrepareLevelTransition();

        var ui = UIManager.Instance;
        var fadeUI = ui?.FadeUI;

        if (fadeUI != null)
            await fadeUI.FadeInAsync(duration: LoadingFadeDuration);

        flowToken.ThrowIfCancellationRequested();

        ShowGameplayForLevelLoad();
        ui?.ShowLoadingLevel();

        if (fadeUI != null)
            await fadeUI.FadeOutAsync(duration: LoadingFadeDuration);

        flowToken.ThrowIfCancellationRequested();

        float loadStartTime = Time.realtimeSinceStartup;
        await LoadLevelImmediateAsync(levelId, reuseMapInstance: false, flowToken);
        float loadElapsedTime = Time.realtimeSinceStartup - loadStartTime;

        GameLogger.Log("Await Addressable: " + loadElapsedTime);

        float fadeDelay = Mathf.Max(0f, MinLoadingVisibleTime - loadElapsedTime);
        await DelayRealtimeIfNeeded(fadeDelay, flowToken);

        if (fadeUI != null)
            await fadeUI.FadeInAsync(duration: LoadingFadeDuration);

        flowToken.ThrowIfCancellationRequested();

        ui?.HideLoadingLevel();
        await FinishLevelTransitionAsync(playIntro, fadeUI, LoadingFadeDuration, flowToken);
    }

    private async UniTask LoadLevelWithQuickFadeAsync(int levelId, bool playIntro, CancellationToken flowToken)
    {
        PrepareLevelTransition();

        var ui = UIManager.Instance;
        var fadeUI = ui?.FadeUI;
        ui?.HideLoadingLevel();

        if (fadeUI != null)
            await fadeUI.FadeInAsync(duration: QuickFadeDuration);

        flowToken.ThrowIfCancellationRequested();

        ShowGameplayForLevelLoad();

        float loadStartTime = Time.realtimeSinceStartup;
        await LoadLevelImmediateAsync(levelId, reuseMapInstance: true, flowToken);
        float loadElapsedTime = Time.realtimeSinceStartup - loadStartTime;

        GameLogger.Log("Reload Level: " + loadElapsedTime);

        float fadeDelay = Mathf.Max(0f, MinQuickFadeVisibleTime - loadElapsedTime);
        await DelayRealtimeIfNeeded(fadeDelay, flowToken);

        await FinishLevelTransitionAsync(playIntro, fadeUI, QuickFadeDuration, flowToken);
    }

    private void PrepareLevelTransition()
    {
        player?.SetInputEnabled(false);
        cameraController?.SetInputEnabled(false);
        UIManager.Instance?.InGameUI?.SetIntroFadeMode();
    }

    private void ShowGameplayForLevelLoad()
    {
        UIManager.Instance?.ShowGameplay(hideLoading: false);
        UIManager.Instance?.InGameUI?.SetIntroFadeMode();
    }

    private async UniTask FinishLevelTransitionAsync(
        bool playIntro,
        FadeUI fadeUI,
        float fadeDuration,
        CancellationToken flowToken)
    {
        if (_currentConfig == null)
        {
            player?.SetInputEnabled(true);
            cameraController?.SetInputEnabled(true);

            if (fadeUI != null)
                await fadeUI.FadeOutAsync(duration: fadeDuration);

            return;
        }

        cameraController.ResetCamera();

        if (fadeUI != null)
            await fadeUI.FadeOutAsync(duration: fadeDuration);

        flowToken.ThrowIfCancellationRequested();

        if (playIntro)
            await PlayLevelIntroAsync(flowToken);
        else
            EnableGameplayAfterLevelLoad(flowToken);
    }

    private static async UniTask DelayRealtimeIfNeeded(float delay, CancellationToken token)
    {
        if (delay <= 0f) return;

        await UniTask.Delay(
            TimeSpan.FromSeconds(delay),
            ignoreTimeScale: true,
            cancellationToken: token);
    }

    private async UniTask LoadLevelImmediateAsync(
        int levelId,
        bool reuseMapInstance,
        CancellationToken flowToken)
    {
        int progressLevelId = Mathf.Max(0, levelId);
        int configLevelId = ResolveConfigLevelId(progressLevelId);
        if (configLevelId < 0)
            return;

        _rewardRoomKeyTracker.PrepareForLevel(progressLevelId);

        _currentLevelId = progressLevelId;
        _currentConfigLevelId = configLevelId;
        _currentConfig = null;

        if (_levelLoader == null)
            _levelLoader = new LevelLoader(levelDatabase, player, mapParent, entityRoot);

        var config = await _levelLoader.LoadLevelAsync(configLevelId, reuseMapInstance, flowToken);
        if (config == null) return;

        BoosterManager.Instance?.SetLevelContext(config, progressLevelId);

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

        _currentConfig = config;
        _enemyRemaining = CountEnemyTargets(config);
        _pendingTreasure = DataManager.Instance?.HasEnoughKeys() == true;
        _levelCompleted = false;
        _levelFailed = false;
        _reviveCount = 0;
        _movementWasPausedForTimeout = false;
        _currentLoseReason = LoseReason.EnemyOrTrap;
        player?.SetTimeUpLock(false);
        UIManager.Instance?.InGameUI?.SetBoosterBarInteractable(true);

        if (_currentConfig == null)
        {
            Debug.LogError("[GameManager] StartLevel failed: config is null.");
            return;
        }

        UIManager.Instance?.InGameUI?.StopCountdown();

        levelBackgroundController?.ApplyColorTheme(GetColorTheme(_currentConfig.mapType));

        EventBus<LevelStartedEvent>.Raise(new LevelStartedEvent
        {
            LevelId = _currentLevelId
        });

        FirebaseAnalytics.LogEvent("Level_start_" + (_currentLevelId + 1));
        RefreshSwordBoosterInteractable();
    }

    // ─── Level Flow ──────────────────────────────────────────────────────────
    public void NextLevel()
    {
        LoadLevel(_currentLevelId + 1);
    }

    public void RestartLevel()
    {
        player?.ForceStop();
        timeUpCutscene.Cleanup();
        LoadLevelFlowAsync(_currentLevelId, playIntro: false, LevelTransitionMode.QuickFade).Forget();
    }

    public void SkipIntro()
    {
        if (!_introRunning) return;

        _introCts?.Cancel();
        cameraController?.SnapToFollowTarget();
        CompleteIntroForGameplay(playEnterTween: true);
    }

    public void GoHome()
    {
        player?.ForceStop();
        timeUpCutscene.Cleanup();
        GoHomeFlowAsync().Forget();
    }

    private async UniTaskVoid GoHomeFlowAsync()
    {
        _gameStateFlowCts?.Cancel();
        _gameStateFlowCts?.Dispose();
        _gameStateFlowCts = new CancellationTokenSource();

        try
        {
            _introCts?.Cancel();
            UIManager.Instance?.InGameUI?.SetIntroMode(false);
            cameraController?.SetInputEnabled(true);

            player?.SetInputEnabled(false);

            if (UIManager.Instance?.FadeUI != null)
                await UIManager.Instance.FadeUI.FadeInAsync(duration: FadeGoHomeDuration);

            _levelLoader?.UnloadCurrentLevel(clearThemedPools: true);
            _levelLoader?.ReleaseAddressableEntities();

            _currentConfig = null;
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

    // Public API
    public Color GetColorTheme(MapType mapType)
    {
        if (themeVisualConfig == null)
        {
            Debug.LogError("[GameManager] GetColorTheme failed: config is null.");
            return Color.white;
        }

        return themeVisualConfig.GetBackgroundColor(mapType);
    }

    public MapType GetMapType(int level)
    {
        var levelConfig = levelDatabase.GetConfigForProgressLevel(level);

        if (levelConfig == null) return default(MapType);
        return levelConfig.mapType;
    }

    // ─── Popups — delegate sang UIManager ────────────────────────────────────
    public void ShowWinPopup()
    {
        var nextLevel = _currentLevelId + 1;

        UIManager.Instance?.ShowWinPopup(
            new WinData
            {
                LevelId = nextLevel,
                CoinEarned = CoinEarned
            },
            onClosed: HandleWinPopupClosed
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
        if (_currentLevelId > 0 && AdsCountDownManager.Instance != null)
            AdsCountDownManager.Instance.ShowInterAds(placement);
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

        EnsureReviveCountdown();
        
        var deadState = player.StateMachine.DeadState;
        int revivePower = deadState.RevivePower;

        player.Revive(revivePower);
        player.SetInputEnabled(false);
        player.ShowRevivePowerVFX();
        
        UIManager.Instance.InGameUI.SetGameplayHudInputEnabled(true);
        
        await UIManager.Instance.FadeUI.FadeOutAsync(duration: FadeReviveDuration, delay: FadeReviveDelay);

        await UniTask.Delay(System.TimeSpan.FromSeconds(0.25f));
        
        player.ResolveCurrentNode();
    }

    private async void ExecuteReviveFromTimeoutAsync()
    {
        if (_reviveCount >= maxRevivesPerLevel) return;

        _reviveCount++;
        _levelFailed = false;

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

    private void EnsureReviveCountdown()
    {
        if (_currentConfig == null || _currentConfig.timerSeconds <= 0f)
            return; 

        UIManager.Instance.InGameUI?.EnsureCountdownAtLeast(MinReviveCountdownSeconds, HandleLevelTimeUp);
    }
    
    public void ShowTreasurePopup()
    {
        var unlockedItems = GetUnlockedItemsAtLevel(_currentLevelId);
        UIManager.Instance?.ShowTreasurePopup(
            onClosed: NextLevel
        );
    }

    public void PlayShake(float force = 1f) => cameraController?.PlayShake(force);
    public void SnapCameraToPlayer() => cameraController?.SnapToFollowTarget();

    public bool TryClaimRewardRoomKey(string nodeId, int rewardIndex) =>
        _rewardRoomKeyTracker.TryClaim(_currentLevelId, nodeId, rewardIndex);

    public bool HasClaimedRewardRoomKey(string nodeId, int rewardIndex) =>
        _rewardRoomKeyTracker.HasClaimed(_currentLevelId, nodeId, rewardIndex);

    private async UniTask PlayLevelIntroAsync(CancellationToken flowToken)
    {
        _introCts?.Cancel();
        _introCts?.Dispose();
        _introCts = CancellationTokenSource.CreateLinkedTokenSource(flowToken);
        var introToken = _introCts.Token;

        UIManager.Instance?.InGameUI?.SetIntroMode(true);

        _introRunning = true;
        _introCompletionHandled = false;
        player?.SetInputEnabled(false);
        cameraController?.SetInputEnabled(false);

        try
        {
            var targets = BuildIntroTargetNodes();
            if (cameraController != null && targets.Count > 0)
            {
                await PlayIntroSegmentsAsync(targets, introToken);
                await cameraController.PlayIntroReturnToFollowTargetAsync(introToken);
            }
            else
            {
                cameraController?.SnapToFollowTarget();
            }
        }
        catch (System.OperationCanceledException) when (!flowToken.IsCancellationRequested)
        {
            cameraController?.SnapToFollowTarget();
        }
        finally
        {
            _introCts?.Dispose();
            _introCts = null;

            if (flowToken.IsCancellationRequested)
            {
                cameraController?.SnapToFollowTarget();
                _introRunning = false;
                _introCompletionHandled = true;
            }
            else
            {
                CompleteIntroForGameplay(playEnterTween: true);
            }
        }
    }

    private void EnableGameplayAfterLevelLoad(CancellationToken flowToken)
    {
        if (flowToken.IsCancellationRequested) return;

        _introCompletionHandled = false;
        CompleteIntroForGameplay(playEnterTween: true);
    }

    private void CompleteIntroForGameplay(bool playEnterTween)
    {
        if (_introCompletionHandled)
            return;

        _introCompletionHandled = true;
        _introRunning = false;

        var gameplayTutorialManager = FindObjectOfType<GameplayTutorialManager>();
        var boosterTutorialManager = FindObjectOfType<BoosterTutorialManager>();
        var hasGameplayTutorial = gameplayTutorialManager != null
                                  && gameplayTutorialManager.HasPendingTutorial(_currentLevelId);
        var hasBoosterTutorial = boosterTutorialManager != null
                                 && boosterTutorialManager.HasPendingUnlockTutorial(_currentLevelId);

        if (hasGameplayTutorial || hasBoosterTutorial)
        {
            CompleteIntroWithTutorialsAsync(
                playEnterTween,
                gameplayTutorialManager,
                boosterTutorialManager).Forget();
            return;
        }

        EnableGameplayInputAfterIntro(playEnterTween);
    }

    private async UniTaskVoid CompleteIntroWithTutorialsAsync(
        bool playEnterTween,
        GameplayTutorialManager gameplayTutorialManager,
        BoosterTutorialManager boosterTutorialManager)
    {
        var token = _gameStateFlowCts?.Token ?? CancellationToken.None;
        var inGameUI = UIManager.Instance?.InGameUI;

        player?.SetInputEnabled(false);
        cameraController?.SetInputEnabled(false);

        try
        {
            var enterTween = inGameUI?.SetIntroMode(
                false,
                playEnterTween,
                enableHudInputOnComplete: false);

            if (enterTween != null)
            {
                await enterTween.ToUniTask(
                    TweenCancelBehaviour.CancelAwait,
                    cancellationToken: token);
            }

            if (gameplayTutorialManager != null
                && gameplayTutorialManager.HasPendingTutorial(_currentLevelId))
            {
                await gameplayTutorialManager.TryPlayTutorialAsync(_currentLevelId, token);
            }

            if (boosterTutorialManager != null
                && boosterTutorialManager.HasPendingUnlockTutorial(_currentLevelId))
            {
                // SoftMask filters the tutorial click area, so HUD raycasts must stay on for the highlighted booster.
                inGameUI?.SetGameplayHudInputEnabled(true);
                await boosterTutorialManager.TryPlayUnlockTutorialAsync(_currentLevelId, token);
            }

            inGameUI?.SetGameplayHudInputEnabled(true);
            RefreshSwordBoosterInteractable();
            cameraController?.SetInputEnabled(true);
            EnablePlayerInputIfIdle();
            StartLevelCountdown();
        }
        catch (System.OperationCanceledException)
        {
        }
    }

    private void EnableGameplayInputAfterIntro(bool playEnterTween)
    {
        var enterTween = UIManager.Instance?.InGameUI?.SetIntroMode(false, playEnterTween);
        RefreshSwordBoosterInteractable();
        cameraController?.SetInputEnabled(true);
        player?.SetInputEnabled(true);

        StartLevelCountdownAfterTweenAsync(enterTween).Forget();
    }

    private async UniTaskVoid StartLevelCountdownAfterTweenAsync(Tween enterTween)
    {
        var token = _gameStateFlowCts?.Token ?? CancellationToken.None;

        try
        {
            if (enterTween != null)
                await enterTween.ToUniTask(TweenCancelBehaviour.CancelAwait, cancellationToken: token);

            StartLevelCountdown();
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void StartLevelCountdown()
    {
        if (_currentConfig == null)
            return;

        UIManager.Instance?.InGameUI?.StartCountdown(_currentConfig.timerSeconds, HandleLevelTimeUp);
    }


    private void EnablePlayerInputIfIdle()
    {
        if (player == null)
            return;

        if (player.StateMachine == null || player.StateMachine.IsState<PlayerIdleState>())
            player.SetInputEnabled(true);
    }

    private async UniTask PlayIntroSegmentsAsync(IReadOnlyList<MapNode> targets, CancellationToken token)
    {
        if (cameraController == null || targets == null || targets.Count == 0)
            return;

        var segment = new List<Transform>();
        foreach (var node in targets)
        {
            if (node == null) continue;

            segment.Add(node.transform);
            if (!node.IsBoss)
                continue;

            await cameraController.PlayIntroPathAsync(segment, token);
            segment.Clear();

            await PlayPreviewBossRoarAsync(node, token);
        }

        if (segment.Count > 0)
            await cameraController.PlayIntroPathAsync(segment, token);
    }

    private async UniTask PlayPreviewBossRoarAsync(MapNode node, CancellationToken token)
    {
        if (node == null || !node.IsBoss)
            return;

        try
        {
            foreach (var entity in node.BaseEntities)
            {
                if (entity is BossEntity boss)
                {
                    await boss.PlayRoarAsync(token);
                    return;
                }
            }
        }
        catch (System.OperationCanceledException) when (token.IsCancellationRequested)
        {
            foreach (var entity in node.BaseEntities)
            {
                if (entity is BossEntity boss)
                {
                    boss.PlayIdle();
                }
            }
            throw;
        }
    }

    private List<MapNode> BuildIntroTargetNodes()
    {
        var targets = new List<MapNode>();
        if (_currentConfig == null || MapController.Current == null)
            return targets;

        var targetNode = FindIntroObjectiveNode();
        if (targetNode == null)
            return targets;

        var startNode = player != null ? player.CurrentNode : null;
        if (startNode == targetNode)
            return targets;

        targets.Add(targetNode);
        return targets;
    }

    private MapNode FindIntroObjectiveNode()
    {
        if (_currentConfig == null || MapController.Current == null)
            return null;

        var targetType = _currentConfig.levelType switch
        {
            LevelType.Normal => EntityType.EndRoom,
            LevelType.SaveTheGirl => EntityType.Princess,
            LevelType.Boss => EntityType.Boss,
            _ => EntityType.EndRoom
        };

        foreach (var node in MapController.Current.GetAllNodes())
        {
            if (node == null) continue;

            foreach (var entity in node.Entities)
            {
                if (entity != null && entity.EntityType == targetType)
                    return node;
            }
        }

        return null;
    }
    
    // ─── Event Handlers ──────────────────────────────────────────────────────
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

        var dataManager = DataManager.Instance;
        dataManager?.AddKeyCollected(Mathf.Max(1, evt.Value));

        if (dataManager?.HasEnoughKeys() == true)
        {
            _pendingTreasure = true;
            EventBus<AllKeysCollectedEvent>.Raise(new AllKeysCollectedEvent
            {
                TotalCollected = dataManager.GetKeyCollected()
            });
        }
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
        TriggerLevelComplete(LevelResultType.PrincessRescued);
    }

    private void HandleEndRoomRescued(EndRoomRescuedEvent evt)
    {
        if (_currentConfig == null || _levelCompleted || _levelFailed) return;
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

            if (_levelCompleted || _levelFailed)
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

    private void HandleMovementCompleted()
    {
        RefreshSwordBoosterInteractable();
    }

    public void CheckInteractableSwordBooster() => HandleMovementCompleted();

    private void HandleMovementStarted()
    {
        UIManager.Instance?.InGameUI?.SetInteractableSwordBooster(false);
    }

    private void RefreshSwordBoosterInteractable()
    {
        var interactable = BoosterManager.Instance != null
                           && BoosterManager.Instance.HasAvailableDivineSwordTarget();

        UIManager.Instance?.InGameUI?.SetInteractableSwordBooster(interactable);
    }

    // ─── Win Flow ────────────────────────────────────────────────────────────
    private void TriggerLevelComplete(LevelResultType resultType)
    {
        if (_levelCompleted || _levelFailed) return;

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
        if (_pendingTreasure)
        {
            _pendingTreasure = false;
            ShowTreasurePopup();
            return;
        }

        NextLevel();
    }
    
    // ─── Helpers ─────────────────────────────────────────────────────────────
    private void SaveNextLevelProgress()
    {
        DataManager.Instance.SetCurrentLevel(_currentLevelId + 1);
    }

    private int ResolveConfigLevelId(int progressLevelId)
    {
        if (levelDatabase == null)
        {
            Debug.LogError("[GameManager] Cannot resolve level config: LevelDatabaseSO is null.");
            return -1;
        }

        int configLevelId = levelDatabase.ResolveConfigLevelId(progressLevelId);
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
}