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
using UnityEngine;

public class RelicManager : Singleton<RelicManager>, IRelicModifierView
{
    private const string RerollAdPlacement = "REWARD_RELIC_REROLL";

    [SerializeField] private RelicDatabaseSO database;
    [SerializeField] private PlayerController player;
    [SerializeField] private BoosterManager boosterManager;
    [Tooltip("Chờ thêm sau khi số Power của player chạy xong (cho vfxPowerUp) rồi mới mở popup relic.")]
    [SerializeField, Min(0f)] private float popupOpenDelay = 0.3f;

    private static KillSource _killSource = KillSource.Combat;

    private readonly List<RelicDataSO> _eligibleBuffer = new();
    private readonly List<RelicDataSO> _currentChoices = new();
    private readonly List<RelicDataSO> _previousChoices = new();
    private readonly List<RelicCardData> _cardData = new();
    private readonly Dictionary<RelicRuntime, string> _ownedDescriptions = new();
    private readonly System.Random _rng = new();
    private CancellationTokenSource _popupCts;
    private IRelicChoosePresenter _choosePresenter;
    private IRelicIntroPresenter _introPresenter;
    private IRelicPowerFeedbackPresenter _powerFeedbackPresenter;

    private RelicRunState _run;
    private LevelConfigSO _config;
    private RelicMechanic _nextPhaseMechanics;
    private bool _popupOpen;
    private int _cardPower;
    private bool _systemEnabled;

    // Hàng đợi Idle có khoá (spec §6.4) + trình tự relic đang chạy (Sacrifice / Debt / Last Resort).
    private readonly List<EnemyEntity> _enemyBuffer = new();
    private bool _idleQueueRunning;
    private bool _sequenceRunning;
    private CancellationTokenSource _sequenceCts;

    public RelicRunState Run => _run ??= CreateRun();
    public RelicDatabaseSO Database => database;
    public IReadOnlyList<RelicRuntime> OwnedRelics => Run.Owned;
    public IReadOnlyList<RelicDataSO> CurrentChoices => _currentChoices;
    public bool IsPopupOpen => _popupOpen;

    // GD: relic chỉ áp dụng cho level có từ 2 phase trở lên. Tắt = không Energy, không popup, ẩn UI relic.
    public bool IsSystemEnabled => _systemEnabled;

    // Relic Intro chỉ ở phase 1 của level có relic (Restart/Skip intro vẫn chạy).
    public bool ShouldPlayIntro(int phaseIndex) =>
        _systemEnabled && phaseIndex == 0 && _introPresenter != null && _introPresenter.CanPlay && GetPlayer() != null;

    public UniTask PlayIntroAsync(CancellationToken token) =>
        _introPresenter != null ? _introPresenter.PlayAsync(GetPlayer(), token) : UniTask.CompletedTask;

    public void SetChoosePresenter(IRelicChoosePresenter presenter) => _choosePresenter = presenter;

    public void ClearChoosePresenter(IRelicChoosePresenter presenter)
    {
        if (_choosePresenter == presenter)
            _choosePresenter = null;
    }

    public void SetIntroPresenter(IRelicIntroPresenter presenter) => _introPresenter = presenter;

    public void ClearIntroPresenter(IRelicIntroPresenter presenter)
    {
        if (_introPresenter == presenter)
            _introPresenter = null;
    }

    public void SetPowerFeedbackPresenter(IRelicPowerFeedbackPresenter presenter) => _powerFeedbackPresenter = presenter;

    public void ClearPowerFeedbackPresenter(IRelicPowerFeedbackPresenter presenter)
    {
        if (_powerFeedbackPresenter == presenter)
            _powerFeedbackPresenter = null;
    }

    public bool IsSequenceRunning => _sequenceRunning;

    public int CurrentPhase => GameManager.Instance?.PhaseRun?.CurrentPhaseIndex ?? 0;

    #region Unity Event

    private void OnEnable()
    {
        var currentPlayer = GetPlayer();
        if (currentPlayer != null)
            currentPlayer.IdleStateEntered += HandleIdleStateEntered;

        EventBus<WeaponReceivedEvent>.Subscribe(HandleWeaponReceived);
        EventBus<ItemAppliedEvent>.Subscribe(HandleItemApplied);
        EventBus<NodePowerEffectEvent>.Subscribe(HandleNodePowerEffect);
        EventBus<NodeInteractedEvent>.Subscribe(HandleNodeInteracted);
        EventBus<LevelFailedEvent>.Subscribe(HandleLevelFailed);
    }

    private void OnDisable()
    {
        var currentPlayer = GetPlayer();
        if (currentPlayer != null)
            currentPlayer.IdleStateEntered -= HandleIdleStateEntered;

        EventBus<WeaponReceivedEvent>.Unsubscribe(HandleWeaponReceived);
        EventBus<ItemAppliedEvent>.Unsubscribe(HandleItemApplied);
        EventBus<NodePowerEffectEvent>.Unsubscribe(HandleNodePowerEffect);
        EventBus<NodeInteractedEvent>.Unsubscribe(HandleNodeInteracted);
        EventBus<LevelFailedEvent>.Unsubscribe(HandleLevelFailed);
    }

    // Spec D30: chết giữa kiếm đỏ → huỷ, không hoàn charge/Power.
    private void HandleLevelFailed(LevelFailedEvent evt)
    {
        if (boosterManager != null) boosterManager.CancelRelicSword();
    }

    private void CancelSequences()
    {
        _sequenceCts?.Cancel();
        _sequenceCts?.Dispose();
        _sequenceCts = null;
        _sequenceRunning = false;
        GetPlayer()?.UnlockInput(PlayerInputLock.Relic);
        if (boosterManager != null) boosterManager.CancelRelicSword();
    }

    #endregion

    // ─── Run Lifecycle ──────────────────────────────────────────────────────

    public void BeginRun(int levelId, LevelConfigSO config)
    {
        ClosePopupIfOpen();
        CancelSequences();

        Run.Reset();
        _ownedDescriptions.Clear();
        _config = config;
        RefreshNextPhaseMechanics();
        _previousChoices.Clear();
        _systemEnabled = GameManager.Instance?.PhaseRun?.IsMultiPhase ?? false;

        EventBus<RunResetEvent>.Raise(new RunResetEvent());
        EventBus<RelicSystemStateChangedEvent>.Raise(new RelicSystemStateChangedEvent { Enabled = _systemEnabled });
        // Ẩn Power + vòng dưới chân ngay từ lúc load (trước khi lộ màn) nếu sẽ chạy Relic Intro; không thì đảm bảo đang bật.
        GetPlayer()?.SetRelicIntroHidden(ShouldPlayIntro(0));
        Run.NotifyPhaseEntered(0);
        EventBus<PhaseEnteredEvent>.Raise(new PhaseEnteredEvent { PhaseIndex = 0 });
        RaiseEnergyChanged();
        RaiseDebtChanged();
    }

    // Gọi từ GameManager.StartPhase (phase ≥ 1). Giữ _config phase 1 (pool override theo run).
    public void EnterPhase(int phaseIndex, LevelConfigSO phaseConfig)
    {
        GetPlayer()?.SetRelicIntroHidden(false);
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
        CancelSequences();
        Run.ClearPendingPopup();
        // Home / Restart giữa Relic Intro: bật lại Power + vòng dưới chân.
        GetPlayer()?.SetRelicIntroHidden(false);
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

    public PowerValue PreviewRewardRoomPower(ItemDataSO item, PowerValue baseValue) =>
        Run.PreviewRewardRoomPower(baseValue, new RewardRoomContext(item, item != null && item.IsWeapon, CurrentPhase));

    public int PreviewBombDelta(int delta) => Run.PreviewBombDelta(delta);

    // ─── Commit ─────────────────────────────────────────────────────────────

    public static KillSourceScope UseKillSource(KillSource source) => new(source);

    // Gọi trước OnRemoved() trong OnDefeated (cần enemy.IsActive để chặn đếm 2 lần).
    public void ReportEnemyDefeated(EnemyEntity enemy)
    {
        if (!_systemEnabled) return;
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

    private void HandleItemApplied(ItemAppliedEvent evt) =>
        Run.CommitItemApplied(new ItemAppliedContext(evt.ItemData, evt.AppliedDelta, evt.IsNegative));

    private void HandleNodePowerEffect(NodePowerEffectEvent evt) =>
        Run.CommitNodePowerEffect(new NodeContext(evt.NodeId, CurrentPhase));

    private void HandleNodeInteracted(NodeInteractedEvent evt)
    {
        Run.CommitNodeInteracted(new NodeContext(evt.NodeId, CurrentPhase));
        RaiseDebtChanged();
    }

    // Gọi từ GameManager ở cả 2 luồng revive: Forbidden Power reset bộ đếm.
    public void NotifyRevived()
    {
        Run.NotifyRevived();
        RaiseDebtChanged();
    }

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

    private void HandleIdleStateEntered() => RunIdleQueue();

    // Spec §6.4: hàng đợi có khoá Debt → Popup → Last Resort, mỗi lượt Idle tối đa 1 việc UI.
    public void RunIdleQueue() => RunIdleQueueAsync().Forget();

    private async UniTaskVoid RunIdleQueueAsync()
    {
        if (_idleQueueRunning) return;
        _idleQueueRunning = true;

        try
        {
            // Chờ 1 frame để tutorial (cùng lần Idle) kịp đặt cờ IsRunning trước.
            await UniTask.Yield();

            if (!IsIdleGateOpen())
                return;

            await ApplyIdleSettledAsync();

            if (!IsIdleGateOpen())
                return;

            if (Run.HasPendingPopup)
            {
                if (!RelicRoller.CanOpenPopup(CountEligible()))
                {
                    Run.ClearPendingPopup();
                }
                else
                {
                    // Gate đóng trong lúc chờ (hết giờ, Restart…) → giữ cờ chờ, mở ở lần Idle hợp lệ sau.
                    if (!await WaitPowerFeedbackAsync())
                        return;

                    if (Run.TryConsumePendingPopup())
                    {
                        OpenChoosePopup();
                        return;
                    }
                }
            }

            TryStartLastResort();
        }
        finally
        {
            _idleQueueRunning = false;
        }
    }

    // Popup dừng game (timeScale 0) → chờ số Power chạy xong + VFX một nhịp rồi mới mở, khoá input trong lúc chờ.
    private async UniTask<bool> WaitPowerFeedbackAsync()
    {
        var currentPlayer = GetPlayer();
        if (currentPlayer == null || !currentPlayer.IsPowerAnimating)
            return true;

        var token = BeginSequence();
        currentPlayer.LockInput(PlayerInputLock.Relic);

        await UniTask.WaitUntil(() => !currentPlayer.IsPowerAnimating, cancellationToken: token)
            .SuppressCancellationThrow();

        if (!token.IsCancellationRequested && popupOpenDelay > 0f)
        {
            await UniTask.Delay(TimeSpan.FromSeconds(popupOpenDelay), cancellationToken: token)
                .SuppressCancellationThrow();
        }

        if (!EndSequence(token))
            return false;

        RestorePlayerInput(currentPlayer);
        return IsIdleGateOpen();
    }

    public bool IsIdleGateOpen()
    {
        var gm = GameManager.Instance;
        var currentPlayer = GetPlayer();

        return _systemEnabled
               && gm != null
               && gm.IsLevelActive
               && !gm.IsLevelEnded
               && !gm.IsReviveInProgress
               && !gm.IsAnyIdleTutorialRunning
               && !(gm.PhaseRun?.IsTransitioning ?? false)
               && !gm.IsPhaseExitRevealRunning
               && !(boosterManager != null && boosterManager.IsDivineSwordActive)
               && !_sequenceRunning
               && currentPlayer != null
               && !currentPlayer.IsTimeUpLocked
               && !currentPlayer.IsInputLocked(PlayerInputLock.LevelFlow)
               && currentPlayer.StateMachine.IsState<PlayerIdleState>()
               && !_popupOpen;
    }

    // Cộng và trừ tách nhịp (D29): Debt Forbidden trừ ở Idle, có feedback, khoá input tới khi xong.
    private async UniTask ApplyIdleSettledAsync()
    {
        var currentPlayer = GetPlayer();
        if (currentPlayer == null) return;

        int before = currentPlayer.CurrentPower;
        int delta = Run.NotifyIdleSettled(before);

        if (delta > 0)
        {
            currentPlayer.SetPower(before + delta);
        }
        else if (delta < 0)
        {
            var token = BeginSequence();
            currentPlayer.LockInput(PlayerInputLock.Relic);

            try
            {
                currentPlayer.SetPower(before + delta);
                RaiseDebtChanged();

                if (_powerFeedbackPresenter != null)
                    await _powerFeedbackPresenter.PlayPlayerLossAsync(currentPlayer, before - currentPlayer.CurrentPower, token);
            }
            finally
            {
                if (EndSequence(token))
                    RestorePlayerInput(currentPlayer);
            }
        }

        RaiseDebtChanged();
    }

    // ─── Relic Sequences (Sacrifice / Debt / Last Resort) ───────────────────

    private CancellationToken BeginSequence()
    {
        _sequenceCts?.Cancel();
        _sequenceCts?.Dispose();
        _sequenceCts = new CancellationTokenSource();
        _sequenceRunning = true;
        return _sequenceCts.Token;
    }

    // false = trình tự đã bị CancelSequences thay thế (Restart/Home) → không đụng state mới.
    private bool EndSequence(CancellationToken token)
    {
        if (_sequenceCts == null || _sequenceCts.Token != token)
            return false;

        _sequenceCts.Dispose();
        _sequenceCts = null;
        _sequenceRunning = false;
        return true;
    }

    private static void RestorePlayerInput(PlayerController currentPlayer) =>
        currentPlayer?.UnlockInput(PlayerInputLock.Relic);

    // Spec D26: player trừ Cost (≥ 1), enemy trên node có vòng sáng (gồm Boss) giảm theo effect.
    private async UniTaskVoid RunAcquireLossSequenceAsync(IRelicEnemyPowerEffect enemyEffect, int playerDelta)
    {
        var currentPlayer = GetPlayer();
        if (currentPlayer == null) return;

        var token = BeginSequence();
        currentPlayer.LockInput(PlayerInputLock.Relic);

        try
        {
            var tasks = new List<UniTask>();
            var fx = _powerFeedbackPresenter;

            if (playerDelta < 0)
            {
                int before = currentPlayer.CurrentPower;
                int newPower = Mathf.Max(1, before + playerDelta);
                currentPlayer.SetPower(newPower);

                if (fx != null)
                    tasks.Add(fx.PlayPlayerLossAsync(currentPlayer, before - newPower, token));
            }

            if (enemyEffect != null)
            {
                foreach (var enemy in CollectReachableEnemies(currentPlayer))
                {
                    int oldPower = enemy.Power;
                    int newPower = enemyEffect.ModifyEnemyPower(oldPower);
                    if (newPower >= oldPower) continue;

                    enemy.SetRuntimePower(newPower);
                    if (fx != null)
                        tasks.Add(fx.PlayEnemyLossAsync(enemy, oldPower - newPower, token));
                }
            }

            if (tasks.Count > 0)
                await UniTask.WhenAll(tasks);
        }
        finally
        {
            if (EndSequence(token))
            {
                RestorePlayerInput(currentPlayer);
                currentPlayer.RefreshReachableGroundRings();
                RunIdleQueue();
            }
        }
    }

    // Node có vòng sáng: MapReachability từ node hiện tại, bỏ node hiện tại, chỉ node IsInteractable.
    private List<EnemyEntity> CollectReachableEnemies(PlayerController currentPlayer)
    {
        _enemyBuffer.Clear();

        var map = MapController.Current;
        if (map == null || currentPlayer.CurrentNode == null)
            return _enemyBuffer;

        var reachability = MapReachability.Build(currentPlayer.CurrentNode, map);
        foreach (var pair in reachability.DistanceByNode)
        {
            var node = pair.Key;
            if (node == null || node == currentPlayer.CurrentNode || !node.IsInteractable) continue;

            foreach (var entity in node.Entities)
            {
                if (entity is EnemyEntity enemy && enemy.IsActive)
                    _enemyBuffer.Add(enemy);
            }
        }

        return _enemyBuffer;
    }

    // Spec D27: có target kề → mở kiếm đỏ; không có → giữ charge, thử lại ở lượt Idle sau.
    private bool TryStartLastResort()
    {
        var charged = Run.FindPendingCharged();
        if (charged == null) return false;

        var booster = boosterManager;
        if (booster == null || !IsIdleGateOpen() || !booster.HasAvailableDivineSwordTarget())
            return false;

        RunLastResortAsync(charged).Forget();
        return true;
    }

    private async UniTaskVoid RunLastResortAsync(IRelicChargedAction charged)
    {
        var currentPlayer = GetPlayer();
        if (currentPlayer == null) return;

        var token = BeginSequence();
        currentPlayer.SetInputEnabled(false);

        GameManager.Instance?.HudGate.Lock(HudLockReason.RelicSword);
        GameManager.Instance?.LevelTimer.Pause();

        try
        {
            int before = currentPlayer.CurrentPower;
            int newPower = Mathf.Max(1, before - charged.Resolve(before, 0).PlayerCost);
            currentPlayer.SetPower(newPower);

            // D30: charge tiêu ngay khi kích hoạt, không hoàn nếu bị huỷ.
            charged.ConsumeCharge();
            EventBus<RelicActivatedEvent>.Raise(new RelicActivatedEvent { Relic = (charged as RelicRuntime)?.Data });

            if (_powerFeedbackPresenter != null)
                _powerFeedbackPresenter.PlayPlayerLossAsync(currentPlayer, before - newPower, token).Forget();

            await boosterManager.RunRelicSwordAsync(token);
        }
        finally
        {
            GameManager.Instance?.HudGate.Unlock(HudLockReason.RelicSword);
            GameManager.Instance?.LevelTimer.Resume();

            if (EndSequence(token))
                RunIdleQueue();
        }
    }

    private void OpenChoosePopup()
    {
        _previousChoices.Clear();
        RelicRoller.Roll(_eligibleBuffer, null, _rng, _currentChoices);
        BuildCardData();

        if (_choosePresenter == null
            || !_choosePresenter.Show(_cardData, CurrentRerollOption, Run.Reroll?.CoinCost ?? 0, HandleCardPicked, HandleRerollClicked))
        {
            GameLogger.LogWarning($"[RelicManager] RelicChoosePopup chưa gán trong UIManager. Choices: {DescribeChoices()}");
            return;
        }

        _popupOpen = true;
        _popupCts?.Cancel();
        _popupCts?.Dispose();
        _popupCts = new CancellationTokenSource();

        GetPlayer()?.LockInput(PlayerInputLock.Relic);
        GameManager.Instance?.LevelTimer.Pause();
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
        _choosePresenter?.Refresh(_cardData, CurrentRerollOption);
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
        // Giữ {N} trong template để Current Relics panel thay số đếm live.
        int descriptionPower = IsInCurrentCards(data) ? _cardPower : currentPlayer != null ? currentPlayer.CurrentPower : 0;
        _ownedDescriptions[runtime] = data.FormatDescription(descriptionPower);

        int instantDelta = 0;
        if (runtime is IRelicInstantEffect instant && currentPlayer != null)
        {
            instantDelta = instant.Apply(new RelicActionContext(currentPlayer.CurrentPower)).Delta;
            if (instantDelta > 0)
                currentPlayer.SetPower(currentPlayer.CurrentPower + instantDelta);
        }

        Run.OnRelicChosen();
        ClosePopupIfOpen();

        // Relic Book chỉ mở khoá relic đã chọn (lưu level/phase lúc chọn, đánh dấu New).
        DataManager.Instance?.DiscoverRelic(data.relicId,
            GameManager.Instance != null ? GameManager.Instance.CurrentProgressLevelId : 0, CurrentPhase);

        EventBus<RelicAcquiredEvent>.Raise(new RelicAcquiredEvent { Relic = data });
        RaiseEnergyChanged();
        RaiseDebtChanged();

        // Spec §6.6/§6.7: trừ Power có feedback chạy thành trình tự; charged relic (Last Resort) mở kiếm đỏ nếu có target.
        var enemyEffect = runtime as IRelicEnemyPowerEffect;
        if (currentPlayer != null && (instantDelta < 0 || enemyEffect != null))
            RunAcquireLossSequenceAsync(enemyEffect, instantDelta).Forget();
        else if (runtime is IRelicChargedAction)
            TryStartLastResort();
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

    // NEW! trên card = relic chưa từng được chọn (chưa mở khoá trong Book). Chỉ đọc, không ghi save.
    private void BuildCardData()
    {
        _cardData.Clear();
        int power = GetPlayer() != null ? GetPlayer().CurrentPower : 0;
        _cardPower = power;

        for (int i = 0; i < _currentChoices.Count; i++)
        {
            var relic = _currentChoices[i];
            bool isNew = DataManager.Instance != null && !DataManager.Instance.IsRelicDiscovered(relic.relicId);
            _cardData.Add(new RelicCardData(relic, isNew, relic.FormatCardDescription(power)));
        }
    }

    // {X} giữ đúng như card lúc chọn (vd Power Boost "+356"); {N} = số đếm live của relic.
    public string GetOwnedDescription(RelicRuntime relic)
    {
        if (relic == null || relic.Data == null) return string.Empty;

        if (!_ownedDescriptions.TryGetValue(relic, out var text))
            text = relic.Data.GetGenericDescription();

        int counter = relic is IRelicDescriptionCounter live ? live.DescriptionCounter : relic.Data.InitialCounter;
        return RelicDataSO.ApplyCounter(text, counter);
    }

    private bool IsInCurrentCards(RelicDataSO data)
    {
        for (int i = 0; i < _cardData.Count; i++)
        {
            if (_cardData[i].Relic == data)
                return true;
        }

        return false;
    }

    private void ClosePopupIfOpen()
    {
        if (!_popupOpen) return;

        _popupOpen = false;
        _popupCts?.Cancel();
        _popupCts?.Dispose();
        _popupCts = null;

        _choosePresenter?.Hide();
        GameManager.Instance?.LevelTimer.Resume();
        GetPlayer()?.UnlockInput(PlayerInputLock.Relic);
    }

    private void RaiseEnergyChanged() =>
        EventBus<RelicEnergyChangedEvent>.Raise(new RelicEnergyChangedEvent { Energy = Run.Energy, Max = Run.MaxEnergy });

    private void RaiseDebtChanged()
    {
        var countdown = Run.FindActiveCountdown();
        EventBus<RelicDebtChangedEvent>.Raise(new RelicDebtChangedEvent
        {
            Active = countdown != null,
            RemainingNodes = countdown?.CountdownRemaining ?? 0
        });
    }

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
