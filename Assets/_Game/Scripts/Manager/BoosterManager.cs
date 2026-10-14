using Cysharp.Threading.Tasks;
using Firebase.Analytics;
using HeroTower.Booster;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Level;
using HeroTower.Map;
using HeroTower.Player;
using HeroTower.Relic;
using HeroTower.Shared;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;

public class BoosterManager : Singleton<BoosterManager>
{
    [SerializeField] private BoosterDatabaseSO database;
    [SerializeField] private PlayerController player;
    [SerializeField] private HintPathVisualizer hintPathVisualizer;
    [SerializeField] private DivineSwordTargeting divineSwordTargeting;
    [SerializeField] private VibrationType divineSwordImpactVibration = VibrationType.Medium;

    [Header("Relic Sword (Last Resort)")]
    [Tooltip("Kiếm đỏ của relic. Để trống = dùng kiếm booster.")]
    [SerializeField] private DivineSwordTargeting relicSwordTargeting;
    [SerializeField, Min(0f)] private float relicSwordFadeDuration = 1f;
    [SerializeField, Min(1)] private int relicSwordOrbCount = 3;

    // ─── Runtime flags ───────────────────────────────────────────────────────
    public bool IsGodBlessingActive { get; private set; }
    public bool IsGodGuidesActive { get; private set; }
    public bool IsDivineSwordActive { get; private set; }
    public bool IsRelicSwordActive { get; private set; }
    public bool IsExecutingBooster => _isExecutingBooster;

    private LevelConfigSO _currentConfig;
    private DivineSwordDataSO _divineSwordData;
    private MapNode _divineSwordHoveredNode;
    private CancellationTokenSource _divineSwordCts;
    private bool _isExecutingBooster;
    private string _freeBoosterId;
    private bool _freeBoosterConsumed;

    // Kiếm đang dùng chung hover/tap/execute: booster hoặc relic (Last Resort).
    private DivineSwordTargeting _activeSword;
    private KillSource _swordKillSource = KillSource.DivineSword;
    private UniTaskCompletionSource _relicSwordTcs;

    private DivineSwordTargeting ActiveSword => _activeSword != null ? _activeSword : divineSwordTargeting;

    private void OnEnable()
    {
        EventBus<BoosterRequestedEvent>.Subscribe(HandleBoosterRequested);
        EventBus<LevelStartedEvent>.Subscribe(HandleLevelStarted);
        EventBus<PhaseStartedEvent>.Subscribe(HandlePhaseStarted);
    }

    private void OnDisable()
    {
        EventBus<BoosterRequestedEvent>.Unsubscribe(HandleBoosterRequested);
        EventBus<LevelStartedEvent>.Unsubscribe(HandleLevelStarted);
        EventBus<PhaseStartedEvent>.Unsubscribe(HandlePhaseStarted);
    }

    // ─── Level Context ───────────────────────────────────────────────────────
    public void SetLevelContext(LevelConfigSO config, int progressLevelId = -1)
    {
        _currentConfig = config;
        PrepareFreeBooster(config, progressLevelId);
    }

    // ─── Event Handlers ──────────────────────────────────────────────────────

    private void HandleLevelStarted(LevelStartedEvent evt) => ResetAll();

    // Đổi phase: giữ God Blessing + free booster theo run, chỉ cập nhật config map và dọn hint/targeting.
    private void HandlePhaseStarted(PhaseStartedEvent evt)
    {
        if (evt.PhaseIndex <= 0) return;

        _currentConfig = evt.Config;
        hintPathVisualizer?.HidePath();
        if (IsDivineSwordActive) CancelDivineSword();
    }

    private void HandleBoosterRequested(BoosterRequestedEvent evt)
    {
        var data = database?.Get(evt.BoosterId);
        if (data == null)
        {
            GameLogger.LogError($"[BoosterManager] Booster not found: {evt.BoosterId}");
            return;
        }

        if (_isExecutingBooster)
        {
            GameLogger.Log("[BoosterManager] Booster is executing. Request ignored.");
            return;
        }

        if (IsRelicSwordActive)
        {
            GameLogger.Log("[BoosterManager] Relic sword is active. Request ignored.");
            return;
        }

        if (IsBoosterActive(evt.BoosterId))
        {
            GameLogger.Log($"[BoosterManager] {evt.BoosterId} already active.");
            return;
        }

        if (evt.BoosterId == DivineSwordDataSO.ID && !CanActivateDivineSword())
        {
            GameLogger.Log("[BoosterManager] Divine Sword is not available right now.");
            return;
        }

        var dataManager = DataManager.Instance;

        if (HasFreeUse(evt.BoosterId))
        {
            UseFreeAndActivate(data);
        }
        else if (dataManager.HasBooster(evt.BoosterId))
        {
            UseAndActivate(data);
        }
        else if (dataManager.PlayerData.Currency >= data.coinCost)
            SpendAndActivate(data);
        else
            ShowAdsAndActivate(data);
    }

    // ─── Activation ──────────────────────────────────────────────────────────

    private void UseAndActivate(BoosterDataSO data)
    {
        DataManager.Instance.UseBooster(data.BoosterId);
        Activate(data);
    }

    private void UseFreeAndActivate(BoosterDataSO data)
    {
        _freeBoosterConsumed = true;
        Activate(data);
    }

    private void SpendAndActivate(BoosterDataSO data)
    {
        FirebaseAnalytics.LogEvent(
            "booster_buy",
            new Parameter("booster_name", data.displayName),
            new Parameter("currency", DataManager.Instance.PlayerData.Currency.ToString()),
            new Parameter("price", data.coinCost)
        );

        DataManager.Instance.SpendCurrency(data.coinCost);
        Activate(data);
    }

    private void ShowAdsAndActivate(BoosterDataSO data)
    {
        ManagerAds.ins?.ShowRewarded(success =>
        {
            if (!success)
            {
                GameLogger.Log($"[BoosterManager] Rewarded ad failed for {data.BoosterId}");
                return;
            }

            Activate(data);
            GameLogger.Log($"[BoosterManager] Rewarded ad success for {data.BoosterId}");
        }, "REWARD_BOOSTER_" + data.BoosterId);
    }

    private void Activate(BoosterDataSO data)
    {
        AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxUseBooster);

        switch (data.BoosterId)
        {
            case GodBlessingDataSO.ID:
                ActivateGodBlessing(data as GodBlessingDataSO);
                break;
            case GodGuidesDataSO.ID:
                ActivateGodGuides(data as GodGuidesDataSO);
                break;
            case DivineSwordDataSO.ID:
                ActivateDivineSword(data as DivineSwordDataSO);
                break;
            default:
                GameLogger.LogError($"[BoosterManager] No handler for: {data.BoosterId}");
                return;
        }

        EventBus<BoosterActivatedEvent>.Raise(new BoosterActivatedEvent
        {
            BoosterId = data.BoosterId
        });
    }

    // ─── God Blessing ────────────────────────────────────────────────────────

    private void ActivateGodBlessing(GodBlessingDataSO data)
    {
        if (data == null) return;

        IsGodBlessingActive = true;
        int newPower = player.CurrentPower * data.powerMultiplier;
        player.SetPower(newPower, false);
        ApplyGodBlessingVisual(data.weaponData, data.skinData);

        GameLogger.Log($"[BoosterManager] God Blessing activated. Power x{data.powerMultiplier} = {newPower}");
    }

    private void ApplyGodBlessingVisual(WeaponDataSO weaponDataSo, SkinDataSO skinDataSo)
    {
        player.ShowGodBlessingVFX(true);
        player.SetGodBlessingSkin(weaponDataSo, skinDataSo);
    }

    private void ResetGodBlessingVisual()
    {
        // TODO: restore original sprite / stop VFX
    }

    // ─── God Guides ──────────────────────────────────────────────────────────

    private void ActivateGodGuides(GodGuidesDataSO data)
    {
        if (data == null) return;
        if (_currentConfig == null || player == null || player.CurrentNode == null)
        {
            GameLogger.LogError("[BoosterManager] GodGuides: missing level context.");
            return;
        }

        if (MapController.Current == null)
        {
            GameLogger.LogError("[BoosterManager] GodGuides: MapController not ready.");
            return;
        }
        
        bool isMoving = player.StateMachine.IsState<PlayerMovingState>();
        MapNode startNode = isMoving
            ? player.StateMachine.MovingState.Destination
            : player.CurrentNode;
        
        var hintNodes = GodGuidesPathfinder.FindHintPath(
            startNode,
            player.GodGuidesPower,
            player.CurrentWeapon,
            IsGodBlessingActive,
            _currentConfig.levelType,
            MapController.Current);
        
        if (hintNodes.Count == 0)
        {
            GameLogger.LogWarning("[BoosterManager] GodGuides: no path found.");
            return;
        }
        
        // Convert node path → world path
        var worldSegments = BuildHintWorldPathSegments(startNode, hintNodes);
        if (worldSegments == null || worldSegments.Count == 0) return;

        // Setup + show
        hintPathVisualizer.Setup(
            data.arrowSpacing,
            data.minArrows,
            data.maxArrows,
            data.flowSpeed,
            data.arrowScale);

        hintPathVisualizer.ShowPath(worldSegments);

        IsGodGuidesActive = true;

        GameLogger.Log($"[BoosterManager] God Guides activated. Path: {hintNodes.Count} nodes.");
    }

    private static bool TryGetTeleportOffset(MapNode from, MapNode to, out Vector2 offset)
    {
        offset = default;

        foreach (var entity in from.Entities)
        {
            if (entity is not TeleportGateEntity gate) continue;

            foreach (var otherEntity in to.Entities)
            {
                if (otherEntity is TeleportGateEntity otherGate && otherGate.PairId == gate.PairId)
                {
                    offset = otherGate.TeleportOffset;
                    return true;
                }
            }
        }

        return false;
    }
    
    private List<Vector3[]> BuildHintWorldPathSegments(MapNode startNode, List<MapNode> hintNodes)
    {
        var fullNodes = new List<MapNode> { startNode };
        fullNodes.AddRange(hintNodes);

        var segments = new List<Vector3[]>();
        var currentSegment = new List<Vector3> { fullNodes[0].transform.position };

        for (int i = 0; i < fullNodes.Count - 1; i++)
        {
            var from = fullNodes[i];
            var to = fullNodes[i + 1];

            if (TryGetTeleportOffset(from, to, out var offset))
            {
                if (currentSegment.Count >= 2)
                    segments.Add(currentSegment.ToArray());
                
                currentSegment = new List<Vector3> { to.transform.position + (Vector3)offset };
                continue;
            }

            var waypoints = MapController.Current.GetWaypoints(from, to);
            currentSegment.AddRange(waypoints);
            currentSegment.Add(to.transform.position);
        }

        if (currentSegment.Count >= 2)
            segments.Add(currentSegment.ToArray());

        return segments;
    }

    // ─── Divine Sword ────────────────────────────────────────────────────────

    private void ActivateDivineSword(DivineSwordDataSO data)
    {
        if (data == null) return;

        _divineSwordData = data;
        _divineSwordHoveredNode = null;
        _activeSword = divineSwordTargeting;
        _swordKillSource = KillSource.DivineSword;
        IsRelicSwordActive = false;
        IsDivineSwordActive = true;

        ActiveSword?.Show(player.transform.position);

        GameLogger.Log("[BoosterManager] Divine Sword activated — waiting for target.");
    }

    // Last Resort (spec D27): kiếm đỏ dùng chung luồng chọn target/execute của Divine Sword.
    // Hoàn tất khi execute xong hoặc bị huỷ. Không tiêu booster, không raise event booster.
    public async UniTask RunRelicSwordAsync(CancellationToken ct)
    {
        if (player == null) return;

        if (relicSwordTargeting == null)
            GameLogger.LogWarning("[BoosterManager] relicSwordTargeting not assigned — fallback to Divine Sword object.");

        _activeSword = relicSwordTargeting != null ? relicSwordTargeting : divineSwordTargeting;
        _swordKillSource = KillSource.LastResort;
        _divineSwordData = null;
        _divineSwordHoveredNode = null;
        _relicSwordTcs = new UniTaskCompletionSource();
        IsRelicSwordActive = true;
        IsDivineSwordActive = true;

        var tcs = _relicSwordTcs;

        try
        {
            if (_activeSword != null)
            {
                _activeSword.Show(player.transform.position);
                _activeSword.SetSwordAlpha(0f);

                await UniTask.WhenAll(
                    player.PlayPowerTransferAsync(_activeSword.SwordWorldPosition, relicSwordOrbCount, ct),
                    _activeSword.FadeInAsync(relicSwordFadeDuration, ct));
            }

            if (!IsRelicSwordActive) return;

            player.SetInputEnabled(true);
            await tcs.Task.AttachExternalCancellation(ct);
        }
        catch (OperationCanceledException)
        {
            CancelRelicSword();
        }
    }

    public void CancelRelicSword()
    {
        if (IsRelicSwordActive) CancelDivineSword();
    }

    private void EndRelicSword()
    {
        if (!IsRelicSwordActive) return;

        IsRelicSwordActive = false;
        _swordKillSource = KillSource.DivineSword;
        _relicSwordTcs?.TrySetResult();
        _relicSwordTcs = null;
    }

    public bool OnDivineSwordHover(MapNode node)
    {
        if (!IsDivineSwordActive) return false;

        if (IsValidDivineSwordTarget(node))
        {
            _divineSwordHoveredNode = node;

            float divineSwordMaxOffsetY = 0f;

            foreach (var entity in node.BaseEntities)
            {
                if (entity != null && entity.DivineSwordOffsetY > divineSwordMaxOffsetY)
                    divineSwordMaxOffsetY = entity.DivineSwordOffsetY;
            }

            ActiveSword?.UpdateDivineSwordOffsetY(divineSwordMaxOffsetY);
            ActiveSword?.TweenToEnemy(
                GetSwordTargetPosition(node),
                _divineSwordData?.indicatorTweenDuration ?? 0.15f);

            return true;
        }

        _divineSwordHoveredNode = null;
        ActiveSword?.ReturnToPlayer(player.transform.position);
        return false;
    }

    public void OnDivineSwordHoverEnd()
    {
        if (!IsDivineSwordActive) return;

        _divineSwordHoveredNode = null;
        ActiveSword?.ReturnToPlayer(player.transform.position);
    }

    public void OnDivineSwordTap(MapNode node)
    {
        if (!IsDivineSwordActive) return;

        if (IsValidDivineSwordTarget(node))
        {
            var isRelicSword = IsRelicSwordActive;
            ExecuteDivineSword(node);

            if (!isRelicSword)
            {
                EventBus<DivineSwordTargetSelectedEvent>.Raise(new DivineSwordTargetSelectedEvent
                {
                    NodeId = node.NodeId
                });
            }
        }
        else
        {
            _divineSwordHoveredNode = null;
            ActiveSword?.ReturnToPlayer(player.transform.position);
            GameLogger.Log("[BoosterManager] Divine Sword: invalid target, waiting...");
        }
    }

    private void ExecuteDivineSword(MapNode targetNode)
    {
        if (targetNode == null) return;

        _isExecutingBooster = true;
        _divineSwordCts?.Cancel();
        _divineSwordCts = new CancellationTokenSource();
        ExecuteDivineSwordAsync(targetNode, _divineSwordCts.Token).Forget();
    }

    private async UniTaskVoid ExecuteDivineSwordAsync(MapNode targetNode, CancellationToken token)
    {
        player.SetInputEnabled(false);
        var shouldEnablePlayerInput = true;

        try
        {
            var enemies = targetNode.Entities.OfType<EnemyEntity>().ToList();
            if (enemies.Count == 0) return;

            int powerReward = enemies.Sum(enemy => enemy == null
                ? 0
                : RelicManager.Instance?.PreviewKillReward(enemy, enemy.Power, _swordKillSource) ?? enemy.Power);
            string nodeId = targetNode.NodeId;
            var defeatedEvents = new List<DivineSwordDefeatInfo>(enemies.Count);

            foreach (var enemy in enemies)
            {
                defeatedEvents.Add(new DivineSwordDefeatInfo(
                    enemy is BossEntity,
                    enemy.EntityId,
                    nodeId,
                    enemy.Power));
            }

            if (ActiveSword != null)
                await ActiveSword.PlayDivineSwordAsync(GetSwordTargetPosition(targetNode), token);

            // ─── Impact ───
            var preset = GameManager.Instance?.PlayerAttackFeelDatabase?
                .GetSpecialPreset(CombatFeelSequenceType.DivineSword);

            if (ActiveSword != null)
            {
                ActiveSword.PlayerSwordVFXAsync(token).Forget();
                ActiveSword.PlayDisableSwordAsync(token).Forget();
                ActiveSword.PlayerGroundVfxAsync(token).Forget();
            }

            var shakeType = preset != null && preset.shakeType != CameraShakeType.None
                ? preset.shakeType
                : CameraShakeType.Skill;
            GameManager.Instance.PlayShake(shakeType);

            EventBus<VibrationRequestedEvent>.Raise(new VibrationRequestedEvent
            {
                Type = divineSwordImpactVibration
            });

            foreach (var enemy in enemies)
                enemy?.PlayHitFeedbackAsync(token).Forget();

            if (preset != null && preset.hitStopDuration > 0f)
                await PlayDivineSwordHitStopAsync(enemies, preset.hitStopDuration, token);

            var launchSource = player.transform.position;
            foreach (var enemy in enemies)
            {
                if (enemy == null) continue;
                if (enemy.TryPlayDeathLaunch(launchSource, preset?.deathLaunch)) continue;
                if (preset != null)
                    enemy.PlayKnockback(launchSource, preset.knockbackDistance, preset.knockbackDuration);
            }

            var dieTasks = new List<UniTask>(enemies.Count);
            foreach (var enemy in enemies)
                if (enemy != null && enemy.IsActive)
                    dieTasks.Add(enemy.PlayDieAsync(token));

            if (dieTasks.Count > 0)
                await UniTask.WhenAll(dieTasks);

            using (RelicManager.UseKillSource(_swordKillSource))
            {
                foreach (var enemy in enemies)
                    if (enemy != null)
                        enemy.OnDefeated(raiseEvent: false);
            }

            await player.MoveToNodeWithoutInteractionAsync(targetNode, token);

            player.SetPower(player.CurrentPower + powerReward);
            RaiseDelayedDefeatEvents(defeatedEvents);

            if (HasPrincess(targetNode))
            {
                shouldEnablePlayerInput = false;
                player.ResetInteractionCts();
                player.StateMachine.SaveTheGirlState.Setup(targetNode);
                player.StateMachine.ChangeState(player.StateMachine.SaveTheGirlState);
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            IsDivineSwordActive = false;
            _divineSwordHoveredNode = null;
            _divineSwordData = null;
            _isExecutingBooster = false;
            ActiveSword?.Hide();

            if (player.StateMachine.IsState<PlayerMovingState>())
                player.StateMachine.ChangeState(player.StateMachine.IdleState);

            if (shouldEnablePlayerInput)
                player.SetInputEnabled(true);

            EndRelicSword();
        }
    }

    private static UniTask PlayDivineSwordHitStopAsync(List<EnemyEntity> enemies, float duration, CancellationToken token)
    {
        var freezeActions = new List<Action<float>>();
        foreach (var enemy in enemies)
        {
            if (enemy == null) continue;
            freezeActions.Add(enemy.SetAnimationTimeScale);
            freezeActions.Add(scale => enemy.SetActiveVfxPaused(scale <= 0f));
        }

        return HitStopUtility.PlayAsync(duration, token, freezeActions.ToArray());
    }

    public void CancelDivineSword()
    {
        if (!IsDivineSwordActive) return;

        _divineSwordCts?.Cancel();
        IsDivineSwordActive = false;
        _divineSwordHoveredNode = null;
        _divineSwordData = null;
        _isExecutingBooster = false;
        ActiveSword?.Hide();
        EndRelicSword();

        GameLogger.Log("[BoosterManager] Divine Sword cancelled.");
    }

    // ─── Reset ───────────────────────────────────────────────────────────────

    private void ResetAll()
    {
        IsGodBlessingActive = false;
        IsGodGuidesActive = false;

        if (IsDivineSwordActive) CancelDivineSword();

        ResetGodBlessingVisual();
        hintPathVisualizer?.HidePath();
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    private bool IsBoosterActive(string boosterId) =>
        boosterId switch
        {
            GodBlessingDataSO.ID => IsGodBlessingActive,
            GodGuidesDataSO.ID => IsGodGuidesActive,
            DivineSwordDataSO.ID => IsDivineSwordActive,
            _ => false
        };

    public bool HasFreeUse(string boosterId)
    {
        return !string.IsNullOrEmpty(boosterId)
               && !_freeBoosterConsumed
               && _freeBoosterId == boosterId;
    }

    public BoosterDataSO GetUnlockBoosterForLevel(int levelId)
    {
        var db = database != null ? database : DataManager.Instance?.BoosterDatabase;
        return db != null ? db.GetUnlockAtLevel(levelId) : null;
    }

    private void PrepareFreeBooster(LevelConfigSO config, int progressLevelId)
    {
        _freeBoosterId = null;
        _freeBoosterConsumed = false;

        if (config == null)
            return;

        int unlockLevelId = progressLevelId >= 0 ? progressLevelId : config.levelId;
        var unlockedBooster = GetUnlockBoosterForLevel(unlockLevelId);
        if (unlockedBooster != null)
            _freeBoosterId = unlockedBooster.BoosterId;
    }

    private bool CanActivateDivineSword()
    {
        if (player == null || player.StateMachine == null) return false;
        if (!CanCheckDivineSwordTarget()) return false;

        return HasAvailableDivineSwordTarget();
    }

    private bool IsValidDivineSwordTarget(MapNode node)
    {
        if (node == null) return false;
        if (player == null || player.CurrentNode == null) return false;
        if (MapController.Current == null) return false;
        if (!HasCombatEntities(node)) return false;
        if (!player.StateMachine.IsState<PlayerIdleState>()) return false;

        var neighbors = MapController.Current.GetNeighbors(player.CurrentNode);
        if (!neighbors.Contains(node)) return false;
        return MapController.Current.HasValidPath(player.CurrentNode, node);
    }

    private static bool HasCombatEntities(MapNode node)
    {
        foreach (var e in node.Entities)
            if (e.EntityType is EntityType.Enemy
                or EntityType.Boss
                or EntityType.RangeEnemy)
                return true;
        return false;
    }

    // Kiếm nhắm vào enemy khi node chỉ có 1 enemy/boss (entity khác không tính); từ 2 enemy/boss trở lên → giữa node.
    private static Vector3 GetSwordTargetPosition(MapNode node)
    {
        EnemyEntity single = null;
        foreach (var e in node.Entities)
        {
            if (e is not EnemyEntity enemy || !enemy.IsActive) continue;
            if (single != null) return node.transform.position;
            single = enemy;
        }

        return single != null ? single.transform.position : node.transform.position;
    }

    private static bool HasPrincess(MapNode node)
    {
        return node != null && node.Entities.OfType<PrincessEntity>().Any();
    }

    private static void RaiseDelayedDefeatEvents(List<DivineSwordDefeatInfo> defeatedEvents)
    {
        foreach (var evt in defeatedEvents)
        {
            if (evt.IsBoss)
            {
                EventBus<BossDefeatedEvent>.Raise(new BossDefeatedEvent
                {
                    BossId = evt.EntityId,
                    NodeId = evt.NodeId,
                    PowerGained = evt.PowerGained
                });
            }
            else
            {
                EventBus<EnemyDefeatedEvent>.Raise(new EnemyDefeatedEvent
                {
                    NodeId = evt.NodeId,
                    PowerGained = evt.PowerGained
                });
            }
        }
    }

    public bool HasAvailableDivineSwordTarget()
    {
        if (!CanCheckDivineSwordTarget()) return false;

        var currentNode = player.CurrentNode;
        var neighbors = MapController.Current.GetNeighbors(currentNode);

        foreach (var node in neighbors)
        {
            if (IsValidDivineSwordTargetFrom(currentNode, node))
                return true;
        }

        return false;
    }

    private bool CanCheckDivineSwordTarget()
    {
        return player != null
               && player.CurrentNode != null
               && MapController.Current != null;
    }

    private bool IsValidDivineSwordTargetFrom(MapNode fromNode, MapNode targetNode)
    {
        if (targetNode == null) return false;
        if (!HasCombatEntities(targetNode)) return false;

        return MapController.Current.HasValidPath(fromNode, targetNode);
    }

    public bool TryGetSuggestedDivineSwordTarget(out MapNode targetNode, out EnemyEntity targetEnemy)
    {
        targetNode = null;
        targetEnemy = null;

        if (!CanCheckDivineSwordTarget())
            return false;

        var currentNode = player.CurrentNode;
        var neighbors = MapController.Current.GetNeighbors(currentNode);

        var bestPower = int.MinValue;
        var bestHasBoss = false;

        foreach (var node in neighbors)
        {
            if (!IsValidDivineSwordTargetFrom(currentNode, node))
                continue;

            if (!TryGetDivineSwordNodeInfo(
                    node,
                    out var nodePower,
                    out var hasBoss,
                    out var suggestedEnemy))
            {
                continue;
            }
            
            if (nodePower < bestPower)
                continue;
            
            if (nodePower == bestPower && !hasBoss && bestHasBoss)
                continue;

            bestPower = nodePower;
            bestHasBoss = hasBoss;
            targetNode = node;
            targetEnemy = suggestedEnemy;
        }

        return targetNode != null;
    }

    private static bool TryGetDivineSwordNodeInfo(
        MapNode node,
        out int nodePower,
        out bool hasBoss,
        out EnemyEntity suggestedEnemy)
    {
        nodePower = 0;
        hasBoss = false;
        suggestedEnemy = null;

        if (node == null)
            return false;

        var enemies = node.Entities
            .OfType<EnemyEntity>()
            .Where(enemy => enemy != null && enemy.IsActive)
            .ToList();

        if (enemies.Count == 0)
            return false;

        nodePower = enemies.Sum(enemy => enemy.Power);
        hasBoss = enemies.Any(enemy => enemy is BossEntity);

        suggestedEnemy = enemies
            .OrderByDescending(enemy => enemy is BossEntity)
            .ThenByDescending(enemy => enemy.Power)
            .FirstOrDefault();

        return suggestedEnemy != null;
    }

    private static EnemyEntity GetBestDivineSwordEnemy(MapNode node)
    {
        EnemyEntity best = null;
        var bestRank = -1;
        var bestPower = int.MinValue;

        foreach (var enemy in node.Entities.OfType<EnemyEntity>())
        {
            if (enemy == null || !enemy.IsActive)
                continue;

            var rank = enemy is BossEntity ? 2 : 1;
            var power = enemy.Power;

            if (rank < bestRank)
                continue;

            if (rank == bestRank && power <= bestPower)
                continue;

            best = enemy;
            bestRank = rank;
            bestPower = power;
        }

        return best;
    }

    private readonly struct DivineSwordDefeatInfo
    {
        public readonly bool IsBoss;
        public readonly string EntityId;
        public readonly string NodeId;
        public readonly int PowerGained;

        public DivineSwordDefeatInfo(bool isBoss, string entityId, string nodeId, int powerGained)
        {
            IsBoss = isBoss;
            EntityId = entityId;
            NodeId = nodeId;
            PowerGained = powerGained;
        }
    }

    private void OnDestroy()
    {
        _divineSwordCts?.Cancel();
        _divineSwordCts?.Dispose();
        _divineSwordCts = null;
    }
}
