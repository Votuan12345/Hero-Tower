using HeroTower.Booster;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Player;
using UnityEngine;

public class BoosterManager : Singleton<BoosterManager>
    {
        [SerializeField] private BoosterDatabaseSO database;
        [SerializeField] private PlayerController player;

        // ─── Runtime flags ───────────────────────────────────────────────────────
        public bool IsGodBlessingActive { get; private set; }
        // God Guides + Divine Sword sẽ thêm sau
        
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

        // ─── Reset ───────────────────────────────────────────────────────────────

        private void ResetAll()
        {
            IsGodBlessingActive = false;
            ResetGodBlessingVisual();

            // TODO: reset Divine Sword, God Guides khi implement
        }

        // ─── Helpers ─────────────────────────────────────────────────────────────

        private bool IsBoosterActive(string boosterId)
        {
            return boosterId switch
            {
                GodBlessingDataSO.ID => IsGodBlessingActive,
                _ => false
            };
        }
    }
