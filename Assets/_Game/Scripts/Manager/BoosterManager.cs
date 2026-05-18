using System.Collections.Generic;
using HeroTower.Booster;
using HeroTower.Core;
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

        // ─── Runtime flags ───────────────────────────────────────────────────────
        public bool IsGodBlessingActive { get; private set; }
        public bool IsGodGuidesActive   { get; private set; }
        
        private LevelConfigSO _currentConfig;
        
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
            
            if (DataManager.Instance.PlayerData.Currency >= data.coinCost)
                SpendAndActivate(data);
            else
                ShowAdsAndActivate(data);
        }

        // ─── Activation ──────────────────────────────────────────────────────────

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
                
                // TODO: case DivineSwordDataSO.ID, GodGuidesDataSO.ID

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
            // TODO: swap player sprite / play aura VFX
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

        // ─── Reset ───────────────────────────────────────────────────────────────

        private void ResetAll()
        {
            IsGodBlessingActive = false;
            IsGodGuidesActive = false;

            ResetGodBlessingVisual();
            hintPathVisualizer?.HidePath();
        }

        // ─── Helpers ─────────────────────────────────────────────────────────────

        private bool IsBoosterActive(string boosterId)
        {
            return boosterId switch
            {
                GodBlessingDataSO.ID => IsGodBlessingActive,
                GodGuidesDataSO.ID   => IsGodGuidesActive,
                _ => false
            };
        }
    }
