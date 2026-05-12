using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Level;
using HeroTower.Player;
using HeroTower.Shared;
using UnityEngine;

public class GameManager : Singleton<GameManager>
{
    [SerializeField] private bool enableLog = true;
    [SerializeField] private NodeEffectController nodeEffectController;
    [SerializeField] private LevelDatabaseSO levelDatabase;
    [SerializeField] private PlayerController player;
    [SerializeField] private int startLevelId = 0;
    [SerializeField] private Transform mapParent;
    
    private const int KeyTarget = 3;

    private LevelLoader _levelLoader;
    private LevelConfigSO _currentConfig;
    private int _currentLevelId;
    private int _enemyRemaining;
    private bool _bossDefeated;
    private bool _princessRescued;
    private int _keyCount;
    private bool _pendingTreasure;
    private bool _levelCompleted;
    private bool _levelFailed;

    public NodeEffectController NodeEffectController => nodeEffectController;

    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);

        GameLogger.EnableLogging = enableLog;
        _levelLoader = new LevelLoader(levelDatabase, player, mapParent);
    }

    private void Start()
    {
        LoadLevel(startLevelId);
    }

    private void OnEnable()
    {
        EventBus<EnemyDefeatedEvent>.Subscribe(HandleEnemyDefeated);
        EventBus<BossDefeatedEvent>.Subscribe(HandleBossDefeated);
        EventBus<PrincessRescuedEvent>.Subscribe(HandlePrincessRescued);
        EventBus<ItemCollectedEvent>.Subscribe(HandleItemCollected);
        EventBus<LevelFailedEvent>.Subscribe(HandleLevelFailed);
    }

    private void OnDisable()
    {
        EventBus<EnemyDefeatedEvent>.Unsubscribe(HandleEnemyDefeated);
        EventBus<BossDefeatedEvent>.Unsubscribe(HandleBossDefeated);
        EventBus<PrincessRescuedEvent>.Unsubscribe(HandlePrincessRescued);
        EventBus<ItemCollectedEvent>.Unsubscribe(HandleItemCollected);
        EventBus<LevelFailedEvent>.Unsubscribe(HandleLevelFailed);
    }

    public void LoadLevel(int levelId)
    {
        _currentLevelId = levelId;

        if (_levelLoader == null)
            _levelLoader = new LevelLoader(levelDatabase, player, mapParent);

        var config = _levelLoader.LoadLevel(levelId);
        if (config == null) return;

        StartLevel(config);
    }

    public void StartLevel(LevelConfigSO config)
    {
        _currentConfig = config;
        _enemyRemaining = CountEnemyTargets(config);
        _bossDefeated = false;
        _princessRescued = false;
        _keyCount = 0;
        _pendingTreasure = false;
        _levelCompleted = false;
        _levelFailed = false;

        if (_currentConfig == null)
        {
            Debug.LogError("[GameManager] StartLevel failed: LevelConfigSO is null.");
            return;
        }

        EventBus<LevelStartedEvent>.Raise(new LevelStartedEvent
        {
            LevelId = _currentConfig.levelId
        });
    }

    public void OnRevive()
    {
        _levelFailed = false;
    }

    public void NextLevel()
    {
        LoadLevel(_currentLevelId + 1);
    }

    public void RestartLevel()
    {
        LoadLevel(_currentLevelId);
    }

    public void ShowWinPopup()
    {
        // TODO: UIManager.ShowWinPopup(onClosed: HandleWinPopupClosed)
        Debug.Log("[GameManager] ShowWinPopup");
        HandleWinPopupClosed();
    }

    public void ShowLosePopup()
    {
        // TODO: UIManager.ShowLosePopup()
        Debug.Log("[GameManager] ShowLosePopup");
    }

    public void ShowTreasurePopup()
    {
        // TODO: UIManager.ShowTreasurePopup()
        Debug.Log("[GameManager] ShowTreasurePopup");
    }

    private void HandleEnemyDefeated(EnemyDefeatedEvent evt)
    {
        if (_currentConfig == null || _levelCompleted || _levelFailed) return;

        _enemyRemaining = Mathf.Max(0, _enemyRemaining - 1);

        if (_currentConfig.levelType == LevelType.Normal && _enemyRemaining <= 0)
            TriggerLevelComplete(LevelResultType.AllEnemiesDefeated);
    }

    private void HandleBossDefeated(BossDefeatedEvent evt)
    {
        if (_currentConfig == null || _levelCompleted || _levelFailed) return;

        _bossDefeated = true;
        _enemyRemaining = Mathf.Max(0, _enemyRemaining - 1);
        TrackDefeatedBoss(evt.BossId);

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

        _keyCount++;
        if (_keyCount >= KeyTarget)
        {
            _pendingTreasure = true;
            EventBus<AllKeysCollectedEvent>.Raise(new AllKeysCollectedEvent
            {
                TotalCollected = _keyCount
            });
        }
    }

    private void HandleLevelFailed(LevelFailedEvent evt)
    {
        if (_levelCompleted || _levelFailed) return;

        _levelFailed = true;
        ShowLosePopup();
    }

    private void TriggerLevelComplete(LevelResultType resultType)
    {
        if (_levelCompleted || _levelFailed) return;

        _levelCompleted = true;
        EventBus<LevelCompleteEvent>.Raise(new LevelCompleteEvent
        {
            ResultType = resultType
        });

        ShowWinPopup();
    }

    private void HandleWinPopupClosed()
    {
        if (!_pendingTreasure) return;

        _pendingTreasure = false;
        ShowTreasurePopup();
    }

    private static int CountEnemyTargets(LevelConfigSO config)
    {
        if (config == null) return 0;

        var count = 0;
        foreach (var spawnConfig in config.spawnConfigs)
        {
            if (spawnConfig.spawnMode == SpawnMode.Random)
            {
                count += spawnConfig.enemyCount;
                continue;
            }

            if (spawnConfig.entityDataSO is EnemyDataSO)
                count++;
        }

        return count;
    }

    private static void TrackDefeatedBoss(string bossId)
    {
        if (string.IsNullOrEmpty(bossId)) return;

        // TODO: DataManager.PlayerData.defeatedBossIds.Add(bossId) when DataManager exists.
    }
}
