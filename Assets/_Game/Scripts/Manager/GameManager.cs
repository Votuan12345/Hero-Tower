using System.Threading;
using Cysharp.Threading.Tasks;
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

public class GameManager : Singleton<GameManager>
{
    [SerializeField] private bool enableLog = true;
    [SerializeField] private NodeEffectController nodeEffectController;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private LevelDatabaseSO levelDatabase;
    [SerializeField] private PlayerController player;
    [SerializeField] private int fallbackLevelId = 0;
    [SerializeField] private Transform mapParent;
    [SerializeField] private Transform entityRoot;
    [SerializeField] private float winPopupDelay = 2.0f;
    [SerializeField] private int maxRevivesPerLevel = 10;
    
    private int _reviveCount;
    private const int coinEarned = 200; 

    private LevelLoader _levelLoader;
    private LevelConfigSO _currentConfig;
    private int _currentLevelId;
    private int _enemyRemaining;
    private bool _bossDefeated;
    private bool _princessRescued;
    private bool _pendingTreasure;
    private bool _levelCompleted;
    private bool _levelFailed;
    private CancellationTokenSource _winFlowCts;
    
    public NodeEffectController NodeEffectController => nodeEffectController;
    public bool CanRevive => _reviveCount < maxRevivesPerLevel;
    
    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);
        GameLogger.EnableLogging = enableLog;
        _levelLoader = new LevelLoader(levelDatabase, player, mapParent, entityRoot);
    }

    private void OnEnable()
    {
        EventBus<EnemyDefeatedEvent>.Subscribe(HandleEnemyDefeated);
        EventBus<BossDefeatedEvent>.Subscribe(HandleBossDefeated);
        EventBus<PrincessRescuedEvent>.Subscribe(HandlePrincessRescued);
        EventBus<ItemCollectedEvent>.Subscribe(HandleItemCollected);
        EventBus<LevelFailedEvent>.Subscribe(HandleLevelFailed);
        EventBus<CoinCollectedEvent>.Subscribe(HandleCoinCollected);
    }

    private void OnDisable()
    {
        EventBus<EnemyDefeatedEvent>.Unsubscribe(HandleEnemyDefeated);
        EventBus<BossDefeatedEvent>.Unsubscribe(HandleBossDefeated);
        EventBus<PrincessRescuedEvent>.Unsubscribe(HandlePrincessRescued);
        EventBus<ItemCollectedEvent>.Unsubscribe(HandleItemCollected);
        EventBus<LevelFailedEvent>.Unsubscribe(HandleLevelFailed);
        EventBus<CoinCollectedEvent>.Unsubscribe(HandleCoinCollected);
        
        _winFlowCts?.Cancel();
        _winFlowCts?.Dispose();
        _winFlowCts = null;
    }

    // ─── Level Loading ───────────────────────────────────────────────────────
    public void LoadLevel(int levelId)
    {
        _currentLevelId = levelId;

        if (_levelLoader == null)
            _levelLoader = new LevelLoader(levelDatabase, player, mapParent, entityRoot);

        var config = _levelLoader.LoadLevel(levelId);
        if (config == null) return;
        
        var startNode = MapController.Current.GetNodeById(config.playerStartNodeId);
        BoosterManager.Instance?.SetLevelContext(config);
        
        StartLevel(config);
    }

    public void StartLevel(LevelConfigSO config)
    {
        _currentConfig   = config;
        _enemyRemaining  = CountEnemyTargets(config);
        _bossDefeated    = false;
        _princessRescued = false;
        _pendingTreasure = DataManager.Instance?.HasEnoughKeys() == true;
        _levelCompleted  = false;
        _levelFailed     = false;
        _reviveCount = 0;
        
        if (_currentConfig == null)
        {
            Debug.LogError("[GameManager] StartLevel failed: config is null.");
            return;
        }

        EventBus<LevelStartedEvent>.Raise(new LevelStartedEvent
        {
            LevelId = _currentConfig.levelId
        });
    }

    // ─── Level Flow ──────────────────────────────────────────────────────────
    public void NextLevel()
    {
        var nextConfig = levelDatabase.GetNext(_currentLevelId);
        if (nextConfig == null)
        {
            GameLogger.Log("[GameManager] Đã hoàn thành tất cả level!");
            UIManager.Instance?.ShowHome();
            return;
        }

        var nextId = nextConfig.levelId;
        DataManager.Instance?.SetCurrentLevel(nextId);
        LoadLevel(nextId);
    }

    public void RestartLevel() => LoadLevel(_currentLevelId);

    public void OnRevive()
    {
        _levelFailed = false;
        // TODO: Respawn player
    }

    // ─── Popups — delegate sang UIManager ────────────────────────────────────
    public void ShowWinPopup()
    {
        UIManager.Instance?.ShowWinPopup(
            new WinData
            {
                LevelId    = _currentLevelId,
                CoinEarned = coinEarned
            },
            onClosed: HandleWinPopupClosed
        );
    }

    public void ShowLosePopup()
    {
        bool canRevive = _reviveCount < maxRevivesPerLevel;
        UIManager.Instance?.ShowLosePopup(
            onRestart:  RestartLevel,
            onRevive:   ExecuteReviveAsync,   
            canRevive:  canRevive            
        );
    }
    
    private async void ExecuteReviveAsync()
    {
        if (_reviveCount >= maxRevivesPerLevel) return;

        _reviveCount++;
        _levelFailed = false;

        var deadState   = player.StateMachine.DeadState;
        int revivePower = deadState.RevivePower;
        
        await UIManager.Instance.FadeUI.FadeInAsync();
        
        player.Revive(revivePower);
        
        await UIManager.Instance.FadeUI.FadeOutAsync();
        
        player.ResolveCurrentNode();
    }

    public void ShowTreasurePopup()
    {
        var unlockedItems = GetUnlockedItemsAtLevel(_currentLevelId);
        UIManager.Instance?.ShowTreasurePopup(
            onClosed: NextLevel
        );
    }
    
    public void PlayShake(float force = 1f) => cameraController?.PlayShake(force);

    // ─── Event Handlers ──────────────────────────────────────────────────────
    private void HandleEnemyDefeated(EnemyDefeatedEvent evt)
    {
        if (_currentConfig == null || _levelCompleted || _levelFailed) return;

        _enemyRemaining =  Mathf.Max(0, _enemyRemaining - 1);
        
        if (_currentConfig.levelType == LevelType.Normal && _enemyRemaining <= 0)
            TriggerLevelComplete(LevelResultType.AllEnemiesDefeated);
    }

    private void HandleBossDefeated(BossDefeatedEvent evt)
    {
        if (_currentConfig == null || _levelCompleted || _levelFailed) return;

        _bossDefeated   =  true;
        _enemyRemaining =  Mathf.Max(0, _enemyRemaining - 1);

        if (_currentConfig.levelType == LevelType.Boss)
        {
            TriggerLevelComplete(LevelResultType.BossDefeated);
            return;
        }

        if (_currentConfig.levelType == LevelType.Normal && _enemyRemaining <= 0)
            TriggerLevelComplete(LevelResultType.AllEnemiesDefeated);
    }

    private void HandlePrincessRescued(PrincessRescuedEvent evt)
    {
        if (_currentConfig == null || _levelCompleted || _levelFailed) return;

        _princessRescued = true;

        if (_currentConfig.levelType == LevelType.SaveTheGirl)
            TriggerLevelComplete(LevelResultType.PrincessRescued);
    }

    private void HandleItemCollected(ItemCollectedEvent evt)
    {
        if (_currentConfig == null || _levelCompleted || _levelFailed) return;
        if (evt.ItemType != ItemType.Key) return;
        
        var dataManager = DataManager.Instance;
        dataManager?.AddKeyCollected(1);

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
        _levelFailed = true;
        ShowLosePopup();
    }

    private void HandleCoinCollected(CoinCollectedEvent evt)
    {
        if (_currentConfig == null || _levelCompleted || _levelFailed) return;
        DataManager.Instance.AddCurrency(evt.Value);
    }

    // ─── Win Flow ────────────────────────────────────────────────────────────
    private void TriggerLevelComplete(LevelResultType resultType)
    {
        if (_levelCompleted || _levelFailed) return;

        _levelCompleted = true;
        EventBus<LevelCompleteEvent>.Raise(new LevelCompleteEvent
        {
            ResultType = resultType
        });

        _winFlowCts?.Cancel();
        _winFlowCts?.Dispose();
        _winFlowCts = new CancellationTokenSource();

        WinFlowAsync(resultType, _winFlowCts.Token).Forget();
    }
    
    private async UniTaskVoid WinFlowAsync(LevelResultType resultType, CancellationToken ct)
    {
        try
        {
            // SaveTheGirl: princess dance trước
            if (resultType == LevelResultType.PrincessRescued)
            {
                var princess = FindPrincess();
                if (princess != null)
                {
                    princess.PlayDanceLoop();
                }
            }
            
            player.PlayDanceWinLoop();
            
            await UniTask.Delay(
                System.TimeSpan.FromSeconds(winPopupDelay),
                cancellationToken: ct);

            ShowWinPopup();
        }
        catch (System.OperationCanceledException) { }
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
    private static int CountEnemyTargets(LevelConfigSO config)
    {
        if (config == null) return 0;
        var count = 0;
        foreach (var spawnConfig in config.spawnConfigs)
            foreach (var entry in spawnConfig.entities)
                if (entry?.data is EnemyDataSO)
                    count++;
        return count;
    }

    private static System.Collections.Generic.List<HeroTower.Entities.ItemDataSO>
        GetUnlockedItemsAtLevel(int levelId)
    {
        var result = new System.Collections.Generic.List<HeroTower.Entities.ItemDataSO>();
        var db = DataManager.Instance?.ItemUnlockDatabase;
        if (db == null) return result;

        foreach (var entry in db.GetAll())
        {
            if (entry?.item != null && entry.unlockAtLevel == levelId)
                result.Add(entry.item);
        }

        return result;
    }
    
    private static PrincessEntity FindPrincess()
    {
        if (MapController.Current == null) return null;

        foreach (var node in MapController.Current.GetAllNodes())
        foreach (var entity in node.Entities)
            if (entity is PrincessEntity princess)
                return princess;

        return null;
    }
}