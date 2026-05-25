using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Booster;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Level;
using HeroTower.Player;
using UnityEngine;
using HeroTower.Map;

public class BoosterManager : Singleton<BoosterManager>
    {
        [SerializeField] private BoosterDatabaseSO database;
        [SerializeField] private PlayerController player;
        [SerializeField] private HintPathVisualizer hintPathVisualizer;
        [SerializeField] private DivineSwordTargeting divineSwordTargeting;
        
        // ─── Runtime flags ───────────────────────────────────────────────────────
        public bool IsGodBlessingActive { get; private set; }
        public bool IsGodGuidesActive   { get; private set; }
        public bool IsDivineSwordActive  { get; private set; }
        
        private LevelConfigSO _currentConfig;
        private DivineSwordDataSO _divineSwordData;
        private MapNode _divineSwordHoveredNode;
        private CancellationTokenSource _divineSwordCts;

        private void OnEnable()
        {
            EventBus<BoosterRequestedEvent>.Subscribe(HandleBoosterRequested);
            EventBus<LevelStartedEvent>.Subscribe(HandleLevelStarted);
        }

        private void OnDisable()
        {
            EventBus<BoosterRequestedEvent>.Unsubscribe(HandleBoosterRequested);
            EventBus<LevelStartedEvent>.Unsubscribe(HandleLevelStarted);
        }

        // ─── Level Context ───────────────────────────────────────────────────────
        public void SetLevelContext(LevelConfigSO config)
        {
            _currentConfig  = config;
        }
        
        // ─── Event Handlers ──────────────────────────────────────────────────────

        private void HandleLevelStarted(LevelStartedEvent evt) => ResetAll();

        private void HandleBoosterRequested(BoosterRequestedEvent evt)
        {
            var data = database?.Get(evt.BoosterId);
            if (data == null)
            {
                GameLogger.LogError($"[BoosterManager] Booster not found: {evt.BoosterId}");
                return;
            }
            
            if (IsBoosterActive(evt.BoosterId))
            {
                GameLogger.Log($"[BoosterManager] {evt.BoosterId} already active.");
                return;
            }

            var dataManager = DataManager.Instance;
            
            if(dataManager.HasBooster(evt.BoosterId))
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
        
        private void SpendAndActivate(BoosterDataSO data)
        {
            DataManager.Instance.SpendCurrency(data.coinCost);
            Activate(data);
        }

        private void ShowAdsAndActivate(BoosterDataSO data)
        {
            // TODO: AdsManager.ShowRewarded(() => Activate(data), "BOOSTER_" + data.boosterId);
            GameLogger.Log($"[BoosterManager] Show Ads for {data.BoosterId} — stub");
            Activate(data);
        }

        private void Activate(BoosterDataSO data)
        {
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
            player.SetPower(newPower);
            ApplyGodBlessingVisual();

            GameLogger.Log($"[BoosterManager] God Blessing activated. Power x{data.powerMultiplier} = {newPower}");
        }

        private void ApplyGodBlessingVisual()
        {
            player.ShowGodBlessingVFX(true);
            player.SetGodBlessingSkin();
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
            
            var hintNodes = GodGuidesPathfinder.FindHintPath(
                player.CurrentNode,
                player.CurrentPower,
                _currentConfig.levelType,
                MapController.Current);

            if (hintNodes.Count == 0)
            {
                GameLogger.LogWarning("[BoosterManager] GodGuides: no path found.");
                return;
            }

            // Convert node path → world path
            var fullHintNodes = new List<MapNode> { player.CurrentNode };
            fullHintNodes.AddRange(hintNodes);

            var worldPath = MapController.Current.GetFullMovePath(fullHintNodes);
            if (worldPath == null || worldPath.Length < 2) return;

            // Setup + show
            hintPathVisualizer.Setup(
                data.arrowSpacing,
                data.minArrows,
                data.maxArrows,
                data.flowSpeed,
                data.arrowScale);

            hintPathVisualizer.ShowPath(worldPath);

            IsGodGuidesActive = true;

            GameLogger.Log($"[BoosterManager] God Guides activated. Path: {hintNodes.Count} nodes.");
        }
        
            // ─── Divine Sword ────────────────────────────────────────────────────────

    private void ActivateDivineSword(DivineSwordDataSO data)
    {
        if (data == null) return;

        _divineSwordData        = data;
        _divineSwordHoveredNode = null;
        IsDivineSwordActive     = true;
        
        divineSwordTargeting?.Show(player.transform.position);

        GameLogger.Log("[BoosterManager] Divine Sword activated — waiting for target.");
    }
    
    public void OnDivineSwordHover(MapNode node)
    {
        if (!IsDivineSwordActive) return;

        if (node != null && HasCombatEntities(node))
        {
            _divineSwordHoveredNode = node;
            divineSwordTargeting?.TweenToEnemy(
                node.transform.position,
                _divineSwordData?.indicatorTweenDuration ?? 0.15f);
        }
        else
        {
            _divineSwordHoveredNode = null;
            divineSwordTargeting?.ReturnToPlayer();
        }
    }
    
    public void OnDivineSwordHoverEnd()
    {
        if (!IsDivineSwordActive) return;
        
        _divineSwordHoveredNode = null;
        divineSwordTargeting?.ReturnToPlayer();
    }
    
    public void OnDivineSwordTap(MapNode node)
    {
        if (!IsDivineSwordActive) return;

        if (node != null && HasCombatEntities(node))
        {
            ExecuteDivineSword(node);
        }
        else
        {
            _divineSwordHoveredNode = null;
            divineSwordTargeting?.ReturnToPlayer();
            GameLogger.Log("[BoosterManager] Divine Sword: invalid target, waiting...");
        }
    }

    private void ExecuteDivineSword(MapNode targetNode)
    {
        if (targetNode == null) return;
        
        _divineSwordCts?.Cancel();
        _divineSwordCts = new CancellationTokenSource();
        ExecuteDivineSwordAsync(targetNode, _divineSwordCts.Token).Forget();
    }
    
    private async UniTaskVoid ExecuteDivineSwordAsync(MapNode targetNode, CancellationToken token)
    {
        player.SetInputEnabled(false);
    
        if(divineSwordTargeting != null)
            await divineSwordTargeting.PlayDivineSwordAsync(targetNode, token);
        
        player.SetPower(player.CurrentPower + targetNode.TotalPower);
        
        var enemies = targetNode.Entities.OfType<EnemyEntity>().ToList();
        foreach (var enemy in enemies) enemy.OnDefeated();
        
        GameManager.Instance.PlayShake();
        
        if(divineSwordTargeting != null)
            await divineSwordTargeting.PlayerSwordVFXAsync(token);
        
        IsDivineSwordActive     = false;
        _divineSwordHoveredNode = null;
        _divineSwordData        = null;
        divineSwordTargeting?.Hide();
        
        player.SetInputEnabled(true);
    }
    
    public void CancelDivineSword()
    {
        if (!IsDivineSwordActive) return;

        IsDivineSwordActive     = false;
        _divineSwordHoveredNode = null;
        _divineSwordData        = null;
        divineSwordTargeting?.Hide();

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
                GodGuidesDataSO.ID   => IsGodGuidesActive,
                DivineSwordDataSO.ID => IsDivineSwordActive,
                _                    => false
            };

        private static bool HasCombatEntities(MapNode node)
        {
            foreach (var e in node.Entities)
                if (e.EntityType is EntityType.Enemy
                    or EntityType.Boss) return true;
            return false;
        }

        private void OnDestroy()
        {
            _divineSwordCts?.Cancel();
            _divineSwordCts?.Dispose();
            _divineSwordCts = null;
        }
    }
