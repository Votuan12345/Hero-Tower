using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Ads;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Level;
using HeroTower.Map;
using HeroTower.Player;
using HeroTower.Relic;
using HeroTower.Shared;
using HeroTower.UI;
using UnityEngine;

public class RelicManager : Singleton<RelicManager>, IRelicModifierView
{
    private const string RerollAdPlacement = "REWARD_RELIC_REROLL";

    [SerializeField] private RelicDatabaseSO database;
    [SerializeField] private PlayerController player;

    private static KillSource _killSource = KillSource.Combat;

    private readonly List<RelicDataSO> _eligibleBuffer = new();
    private readonly List<RelicDataSO> _currentChoices = new();
    private readonly List<RelicDataSO> _previousChoices = new();
    private readonly List<RelicCardData> _cardData = new();
    private readonly Dictionary<RelicRuntime, string> _ownedDescriptions = new();
    private readonly System.Random _rng = new();
    private CancellationTokenSource _popupCts;

    private RelicRunState _run;
    private LevelConfigSO _config;
    private RelicMechanic _nextPhaseMechanics;
    private bool _popupOpen;

    public RelicRunState Run => _run ??= CreateRun();
    public RelicDatabaseSO Database => database;
    public IReadOnlyList<RelicRuntime> OwnedRelics => Run.Owned;
    public IReadOnlyList<RelicDataSO> CurrentChoices => _currentChoices;
    public bool IsPopupOpen => _popupOpen;

    public int CurrentPhase => GameManager.Instance?.PhaseRun?.CurrentPhaseIndex ?? 0;

    #region Unity Event

    private void OnEnable()
    {
        var currentPlayer = GetPlayer();
        if (currentPlayer != null)
            currentPlayer.IdleStateEntered += HandleIdleStateEntered;

        EventBus<WeaponReceivedEvent>.Subscribe(HandleWeaponReceived);
    }

    private void OnDisable()
    {
        var currentPlayer = GetPlayer();
        if (currentPlayer != null)
            currentPlayer.IdleStateEntered -= HandleIdleStateEntered;

        EventBus<WeaponReceivedEvent>.Unsubscribe(HandleWeaponReceived);
    }

    #endregion

    // ─── Run Lifecycle ──────────────────────────────────────────────────────

    public void BeginRun(int levelId, LevelConfigSO config)
    {
        ClosePopupIfOpen();

        Run.Reset();
        _ownedDescriptions.Clear();
        _config = config;
        RefreshNextPhaseMechanics();
        _previousChoices.Clear();

        EventBus<RunResetEvent>.Raise(new RunResetEvent());
        Run.NotifyPhaseEntered(0);
        EventBus<PhaseEnteredEvent>.Raise(new PhaseEnteredEvent { PhaseIndex = 0 });
        RaiseEnergyChanged();
    }

    // Gọi từ GameManager.StartPhase (phase ≥ 1). Giữ _config phase 1 (pool override theo run).
    public void EnterPhase(int phaseIndex, LevelConfigSO phaseConfig)
    {
        RefreshNextPhaseMechanics();
        Run.NotifyPhaseEntered(phaseIndex);
        EventBus<PhaseEnteredEvent>.Raise(new PhaseEnteredEvent { PhaseIndex = phaseIndex });
    }

    // Eligibility xét phase hiện tại hoặc phase kế (spec Relic D7): map phase kế chưa load → quét tĩnh.
    private void RefreshNextPhaseMechanics() =>
        _nextPhaseMechanics = PhaseContentScanner.Scan(GameManager.Instance?.PhaseRun?.NextConfig);

    public void EndRun()
    {
        ClosePopupIfOpen();
        Run.ClearPendingPopup();
    }

    // ─── Modifier View (Preview, không đổi state) ──────────────────────────

    public int PreviewKillReward(EnemyEntity enemy, int baseReward, KillSource source)
    {
        var ctx = BuildKillContext(enemy, baseReward, source);
        return Run.PreviewKillReward(baseReward, ctx);
    }

    public PowerValue PreviewItemValue(ItemEntity item, PowerValue baseValue)
    {
        var itemData = item != null ? item.GetData<ItemDataSO>() : null;
        bool isWeapon = itemData != null && itemData.IsWeapon;
        bool isNegative = item != null && item.ItemType == ItemType.DeBuff;

        return Run.PreviewItemValue(baseValue, new ItemContext(item, isWeapon, isNegative, CurrentPhase));
    }

    // ─── Commit ─────────────────────────────────────────────────────────────

    public static KillSourceScope UseKillSource(KillSource source) => new(source);

    // Gọi trước OnRemoved() trong OnDefeated (cần enemy.IsActive để chặn đếm 2 lần).
    public void ReportEnemyDefeated(EnemyEntity enemy)
    {
        if (enemy == null || !enemy.IsActive) return;
        if (GameManager.Instance == null || !GameManager.Instance.IsLevelActive) return;

        // Spec D25: Ambush = kill không điểm → chỉ cộng Energy.
        int baseReward = _killSource == KillSource.Ambush ? 0 : enemy.Power;
        var ctx = BuildKillContext(enemy, baseReward, _killSource);

        Run.CommitKill(ctx);

        var result = Run.GainEnergy(database != null ? database.GetEnergyForTier(ctx.Tier) : 0, CountEligible);

        EventBus<EnemyKilledEvent>.Raise(new EnemyKilledEvent
        {
            Enemy = enemy,
            Source = ctx.Source,
            BaseReward = baseReward,
            EnergyTier = ctx.Tier,
            PhaseIndex = ctx.PhaseIndex
        });

        RaiseEnergyChanged();

        if (result == EnergyGainResult.MaxRelicTooltip)
            EventBus<RelicMaxTooltipEvent>.Raise(new RelicMaxTooltipEvent());
    }

    private void HandleWeaponReceived(WeaponReceivedEvent evt) =>
        Run.CommitWeaponReceived(new WeaponContext(evt.WeaponItem, evt.Source));

    // ─── Eligibility ────────────────────────────────────────────────────────

    public int CountEligible()
    {
        CollectEligible();
        return _eligibleBuffer.Count;
    }

    private void CollectEligible()
    {
        var available = (MapController.Current != null
                            ? MapController.Current.ContentTracker.GetAvailable()
                            : RelicMechanic.None)
                        | _nextPhaseMechanics;

        var overridePool = _config != null && _config.relicPoolOverride != null
            ? _config.relicPoolOverride.Relics
            : null;

        RelicEligibility.Collect(
            database != null ? database.Relics : null,
            new RelicEligibilityContext(overridePool, Run, available),
            _eligibleBuffer);
    }

    // ─── Popup ──────────────────────────────────────────────────────────────

    private void HandleIdleStateEntered() => TryOpenPendingPopupAsync().Forget();

    private async UniTaskVoid TryOpenPendingPopupAsync()
    {
        // Chờ 1 frame để tutorial (cùng lần Idle) kịp đặt cờ IsRunning trước.
        await UniTask.Yield();

        if (!CanOpenPopupNow())
            return;

        if (!RelicRoller.CanOpenPopup(CountEligible()))
        {
            Run.ClearPendingPopup();
            return;
        }

        if (!Run.TryConsumePendingPopup())
            return;

        OpenChoosePopup();
    }

    private bool CanOpenPopupNow()
    {
        var gm = GameManager.Instance;
        var currentPlayer = GetPlayer();

        return gm != null
               && gm.IsLevelActive
               && !gm.IsLevelEnded
               && !gm.IsReviveInProgress
               && !gm.IsAnyIdleTutorialRunning
               && !(gm.PhaseRun?.IsTransitioning ?? false)
               && !gm.IsPhaseExitRevealRunning
               && currentPlayer != null
               && !currentPlayer.IsTimeUpLocked
               && currentPlayer.StateMachine.IsState<PlayerIdleState>()
               && !_popupOpen
               && Run.HasPendingPopup;
    }

    private void OpenChoosePopup()
    {
        _previousChoices.Clear();
        RelicRoller.Roll(_eligibleBuffer, null, _rng, _currentChoices);
        BuildCardData();

        var ui = UIManager.Instance;
        if (ui == null || ui.RelicChoosePopup == null)
        {
            GameLogger.LogWarning($"[RelicManager] RelicChoosePopup chưa gán trong UIManager. Choices: {DescribeChoices()}");
            return;
        }

        _popupOpen = true;
        _popupCts?.Cancel();
        _popupCts?.Dispose();
        _popupCts = new CancellationTokenSource();

        GetPlayer()?.SetInputEnabled(false);
        ui.InGameUI?.PauseCountdown();
        ui.ShowRelicChoosePopup(_cardData, CurrentRerollOption, Run.Reroll?.CoinCost ?? 0, HandleCardPicked, HandleRerollClicked);
    }

    private void HandleCardPicked(int index)
    {
        if (index < 0 || index >= _currentChoices.Count) return;
        SelectRelic(_currentChoices[index]);
    }

    private void HandleRerollClicked() => RerollFromPopupAsync(_popupCts?.Token ?? CancellationToken.None).Forget();

    private async UniTaskVoid RerollFromPopupAsync(CancellationToken ct)
    {
        try
        {
            await RequestRerollAsync(ct);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (!_popupOpen) return;

        // Luôn refresh (kể cả reroll thất bại) để mở khoá nút trên popup.
        UIManager.Instance?.RelicChoosePopup?.Refresh(_cardData, CurrentRerollOption);
    }

    public void SelectRelic(RelicDataSO data)
    {
        if (data == null) return;

        var runtime = data.CreateRuntime();
        if (!Run.TryAdd(runtime))
        {
            GameLogger.LogError($"[RelicManager] Cannot add relic '{data.relicId}' (max {Run.MaxRelics} or duplicate).");
            ClosePopupIfOpen();
            return;
        }

        var currentPlayer = GetPlayer();
        _ownedDescriptions[runtime] = FindChoiceDescription(data)
                                      ?? data.FormatDescription(currentPlayer != null ? currentPlayer.CurrentPower : 0);

        if (runtime is IRelicInstantEffect instant && currentPlayer != null)
        {
            var change = instant.Apply(new RelicActionContext(currentPlayer.CurrentPower));
            if (change.Delta != 0)
                currentPlayer.SetPower(currentPlayer.CurrentPower + change.Delta);
        }

        Run.OnRelicChosen();
        ClosePopupIfOpen();

        EventBus<RelicAcquiredEvent>.Raise(new RelicAcquiredEvent { Relic = data });
        RaiseEnergyChanged();
    }

    // ─── Reroll ─────────────────────────────────────────────────────────────

    public RerollOption CurrentRerollOption
    {
        get
        {
            if (!RelicRoller.CanReroll(_eligibleBuffer.Count) || Run.Reroll == null)
                return RerollOption.None;

            return Run.Reroll.GetNextOption(DataManager.Instance != null ? DataManager.Instance.PlayerData.Currency : 0);
        }
    }

    public async UniTask<bool> RequestRerollAsync(CancellationToken ct)
    {
        var option = CurrentRerollOption;
        switch (option)
        {
            case RerollOption.None:
                return false;
            case RerollOption.Coin:
                if (DataManager.Instance == null || !DataManager.Instance.SpendCurrency(Run.Reroll.CoinCost))
                    return false;
                break;
            case RerollOption.CoinFallbackAd:
            case RerollOption.Ad:
                if (!await RewardedAdsAwaiter.ShowAsync(RerollAdPlacement, ct))
                    return false;
                break;
        }

        Run.Reroll.Consume(option);

        _previousChoices.Clear();
        _previousChoices.AddRange(_currentChoices);

        CollectEligible();
        RelicRoller.Roll(_eligibleBuffer, _previousChoices, _rng, _currentChoices);
        BuildCardData();

        GameLogger.Log($"[RelicManager] Reroll ({option}): {DescribeChoices()}");
        return true;
    }

    // ─── Helpers ────────────────────────────────────────────────────────────

    private RelicRunState CreateRun()
    {
        if (database == null)
        {
            GameLogger.LogError("[RelicManager] RelicDatabaseSO is not assigned.");
            return new RelicRunState(10, 5, new RerollBudget(200, 2, CoinFallbackAdMode.ReplacesCoinSlot));
        }

        return new RelicRunState(database.MaxEnergy, database.MaxRelics,
            new RerollBudget(database.RerollCoinCost, database.MaxAdRerollsPerRun, database.CoinFallbackAdMode));
    }

    private KillContext BuildKillContext(EnemyEntity enemy, int baseReward, KillSource source)
    {
        var tier = enemy != null ? enemy.EnergyTier : EnemyEnergyTier.I;
        return new KillContext(enemy, baseReward, tier, CurrentPhase, source);
    }

    // DiscoverRelic gọi trước khi render card để biết NEW! (spec §11.3).
    private void BuildCardData()
    {
        _cardData.Clear();
        int power = GetPlayer() != null ? GetPlayer().CurrentPower : 0;

        for (int i = 0; i < _currentChoices.Count; i++)
        {
            var relic = _currentChoices[i];
            bool isNew = DataManager.Instance != null && DataManager.Instance.DiscoverRelic(relic.relicId);
            _cardData.Add(new RelicCardData(relic, isNew, relic.FormatDescription(power)));
        }
    }

    // Mô tả đúng như card người chơi đã thấy lúc chọn (vd Power Boost "+356").
    public string GetOwnedDescription(RelicRuntime relic)
    {
        if (relic == null) return string.Empty;
        if (_ownedDescriptions.TryGetValue(relic, out var text)) return text;

        return relic.Data != null ? relic.Data.GetGenericDescription() : string.Empty;
    }

    private string FindChoiceDescription(RelicDataSO data)
    {
        for (int i = 0; i < _cardData.Count; i++)
        {
            if (_cardData[i].Relic == data)
                return _cardData[i].Description;
        }

        return null;
    }

    private void ClosePopupIfOpen()
    {
        if (!_popupOpen) return;

        _popupOpen = false;
        _popupCts?.Cancel();
        _popupCts?.Dispose();
        _popupCts = null;

        var ui = UIManager.Instance;
        ui?.HideRelicChoosePopup();
        ui?.InGameUI?.ResumeCountdown();
        GetPlayer()?.SetInputEnabled(true);
    }

    private void RaiseEnergyChanged() =>
        EventBus<RelicEnergyChangedEvent>.Raise(new RelicEnergyChangedEvent { Energy = Run.Energy, Max = Run.MaxEnergy });

    private string DescribeChoices()
    {
        var names = new string[_currentChoices.Count];
        for (int i = 0; i < _currentChoices.Count; i++)
            names[i] = _currentChoices[i] != null ? _currentChoices[i].relicId : "null";

        return string.Join(", ", names);
    }

    private PlayerController GetPlayer()
    {
        if (player == null && GameManager.Instance != null)
            player = GameManager.Instance.Player;

        return player;
    }

#if UNITY_EDITOR
    [Sirenix.OdinInspector.Button("Debug Add Energy")]
    private void DebugAddEnergy(int amount = 10)
    {
        var result = Run.GainEnergy(amount, CountEligible);
        RaiseEnergyChanged();
        GameLogger.Log($"[RelicManager] Debug +{amount} Energy → {Run.Energy}/{Run.MaxEnergy} ({result})");
    }
#endif

    public readonly struct KillSourceScope : IDisposable
    {
        private readonly KillSource _previous;

        public KillSourceScope(KillSource source)
        {
            _previous = _killSource;
            _killSource = source;
        }

        public void Dispose() => _killSource = _previous;
    }
}
