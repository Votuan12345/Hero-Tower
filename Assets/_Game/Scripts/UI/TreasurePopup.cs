using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;
using HeroTower.Ads;
using DG.Tweening;

namespace HeroTower.UI
{
    public class TreasurePopup : PopupUI
    {
        [Header("Slots — 9 pre-placed")]
        [RequiredListLength(9)]
        [SerializeField] private List<TreasureSlot> slots;

        [Header("Ref")]
        [SerializeField] private TreasurePoolSO treasurePool;

        [Header("Buttons")]
        [SerializeField] private Button continueButton;

        [Header("Reward Fly")]
        [SerializeField] private RewardValue coinRewardPrefab;
        [SerializeField] private CanvasGroup interactionDimGroup;
        [SerializeField, Range(0f, 1f)] private float interactionDimAlpha = 0.5f;
        [SerializeField] private float interactionDimDuration = 0.15f;
        [SerializeField] private Transform coinSpawnPoint;

        private Action _onClosed;
        private CancellationTokenSource _cts;

        private TreasureDrawPool _drawPool;
        private bool _isRvTierActive;
        private bool _isFirstTimeScenario;
        private bool _firstTimeBoosterGranted;

        private const int KeyGrantAmount = 3;

        private int _revealedCount;
        private bool _isRevealing;

        private bool _isInit;
        private int _startCoinValue;

        // ─────────────────────────────────────────────────
        private void Start()
        {
            continueButton.onClick.AddListener(OnClickContinue);
        }

        public void Init()
        {
            if (_isInit) return;
            _isInit = true;

            if (treasurePool == null)
            {
                GameLogger.LogError("[TreasurePopup] treasurePool is null");
                return;
            }

            foreach (var s in slots)
            {
                s.Init(treasurePool.CoinSprite);
            }
        }

        public void Setup(Action onClosed = null)
        {
            if (!_isInit) Init();

            _onClosed = onClosed;
            _drawPool = treasurePool.BuildDrawPool();
            _isRvTierActive = false;
            _firstTimeBoosterGranted = false;
            _isFirstTimeScenario = !(DataManager.Instance?.PlayerData.IsFirstTreasurePopupDone ?? true)
                                   && _drawPool.HasAnyBooster;
            _revealedCount = 0;
            _isRevealing = false;

            continueButton.gameObject.SetActive(false);

            foreach (var s in slots)
                s.Setup(OnSlotTapped);

            RefreshButtonState();
        }

        public override void Show(Action callback = null)
        {
            StopAll();
            Time.timeScale = 0f;
            if (interactionDimGroup != null)
                interactionDimGroup.alpha = 1f;

            UIManager.Instance.CurrencyDisplay?.BeginManualUpdate();
            _startCoinValue = DataManager.Instance.PlayerData.Currency;

            _cts = new CancellationTokenSource();
            base.Show(callback);
        }

        public override void Hide(Action callback = null)
        {
            StopAll();
            UIManager.Instance.CurrencyDisplay?.EndManualUpdate();

            base.Hide(callback);
            Time.timeScale = 1;
        }

        // ─────────────────────────────────────────────────
        private void OnSlotTapped(TreasureSlot slot)
        {
            if (_isRevealing || slot.IsRevealed || !_canClick) return;
            RevealSlotAsync(slot, _cts.Token).Forget();
        }

        private async UniTaskVoid RevealSlotAsync(TreasureSlot slot, CancellationToken ct)
        {
            _isRevealing = true;
            SetAllSlotsInteractable(false);
            SetAllSlotAdsVisible(false);

            try
            {
                bool isFreeTier = !_isRvTierActive;

                if (!TrySpendTreasureKey())
                {
                    isFreeTier = false;
                    _isRvTierActive = true;

                    bool success = await RewardedAdsAwaiter.ShowAsync("REWARD_TREASURE_KEY", ct);
                    if (!success)
                    {
                        RefreshButtonState();
                        return;
                    }

                    DataManager.Instance?.AddKeyCollected(KeyGrantAmount);

                    if (!TrySpendTreasureKey())
                    {
                        RefreshButtonState();
                        return;
                    }
                }

                var directive = TreasureDrawDirective.Normal;
                if (_isFirstTimeScenario && isFreeTier)
                {
                    if (_firstTimeBoosterGranted)
                        directive = TreasureDrawDirective.ForceCoin;
                    else if (!(DataManager.Instance?.HasAnyKey() ?? false))
                        directive = TreasureDrawDirective.ForceBooster; // last free-tier open, not granted yet
                }

                var tier = isFreeTier ? TreasureDrawTier.Free : TreasureDrawTier.RewardedAd;
                var prize = treasurePool.DrawPrize(_drawPool, tier, directive);

                if (_isFirstTimeScenario && isFreeTier && prize.IsBooster)
                {
                    _firstTimeBoosterGranted = true;
                    DataManager.Instance?.SetFirstTreasurePopupDone();
                }

                AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxOpenChest);

                await slot.RevealAsync(prize, ct);
                GrantPrize(prize);

                _revealedCount++;

                RefreshButtonState();
            }
            catch (OperationCanceledException) { }
            finally
            {
                _isRevealing = false;
            }
        }


        private void OnClickContinue()
        {
            if (_isRevealing || !_canClick) return;
            _canClick = false;
            PlayCoinFlyThenCloseAsync().Forget();
        }

        private async UniTaskVoid PlayCoinFlyThenCloseAsync()
        {
            var ct = _cts?.Token ?? CancellationToken.None;
            var currencyDisplay = UIManager.Instance.CurrencyDisplay;

            var rewardCollector = UIManager.Instance.RewardCollector;

            if (rewardCollector == null) return;

            SetInteractionDim(true);

            var totalCoinValue = GetTotalRevealedCoinValue();
            var runningTotal = _startCoinValue;

            void OnCoinLanded(int value)
            {
                AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxCoinFly);
                runningTotal += value;
                currencyDisplay.ApplyManualValue(runningTotal, animate: false);
            }

            rewardCollector.OnRewardCollected += OnCoinLanded;

            if (totalCoinValue > 0 && rewardCollector != null && currencyDisplay != null && coinRewardPrefab != null)
            {
                try
                {
                    AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxCoinAppear);

                    await rewardCollector.CollectRewards(currencyDisplay.CoinFlyTarget, totalCoinValue,
                        coinRewardPrefab, coinSpawnPoint, ct);
                }
                catch (OperationCanceledException)
                {
                }
                finally
                {
                    rewardCollector.OnRewardCollected -= OnCoinLanded;
                }
            }

            Hide(() => _onClosed?.Invoke());
        }

        private int GetTotalRevealedCoinValue()
        {
            var total = 0;
            foreach (var slot in slots)
            {
                if (!slot.IsRevealed) continue;

                var prize = slot.GetPrize();
                if (!prize.IsBooster)
                    total += prize.coinAmount;
            }

            return total;
        }

        private void SetInteractionDim(bool dimmed)
        {
            if (interactionDimGroup == null) return;

            interactionDimGroup.DOKill();
            DOTween.To(() => interactionDimGroup.alpha, x => interactionDimGroup.alpha = x,
                    dimmed ? interactionDimAlpha : 1f, interactionDimDuration)
                .SetUpdate(true)
                .SetTarget(interactionDimGroup);
        }

        // ─────────────────────────────────────────────────
        private void GrantPrize(TreasurePrize prize)
        {
            if (prize.IsBooster)
            {
                DataManager.Instance?.AddBooster(prize.booster.BoosterId);
            }
            else if (prize.coinAmount > 0)
            {
                DataManager.Instance?.AddCurrency(prize.coinAmount);
            }
        }

        private void SetAllSlotsInteractable(bool value)
        {
            foreach (var s in slots) s.SetInteractable(value);
        }

        private void SetUnrevealedSlotsInteractable(bool value)
        {
            foreach (var s in slots)
                if (!s.IsRevealed) s.SetInteractable(value);
        }

        private void SetAllSlotAdsVisible(bool value)
        {
            foreach (var s in slots)
                s.SetAdsVisible(value);
        }

        private void SetUnrevealedSlotAdsVisible(bool value)
        {
            foreach (var s in slots)
                if (!s.IsRevealed) s.SetAdsVisible(value);
        }

        private void RefreshButtonState()
        {
            bool allRevealed = _revealedCount >= slots.Count;

            if (allRevealed)
            {
                continueButton.gameObject.SetActive(true);
                SetUnrevealedSlotsInteractable(false);
                SetUnrevealedSlotAdsVisible(false);
                return;
            }

            bool hasKeys = DataManager.Instance?.HasAnyKey() ?? false;

            if (hasKeys)
            {
                continueButton.gameObject.SetActive(false);
                SetUnrevealedSlotsInteractable(true);
                SetUnrevealedSlotAdsVisible(false);
            }
            else
            {
                continueButton.gameObject.SetActive(true);
                SetUnrevealedSlotsInteractable(true);
                SetUnrevealedSlotAdsVisible(true);
            }
        }

        private static bool TrySpendTreasureKey()
        {
            return DataManager.Instance?.UseKeyCollected(1) == true;
        }

        // ─────────────────────────────────────────────────
        private void StopAll()
        {
            if (_cts == null) return;
            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            StopAll();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            StopAll();
            continueButton.onClick.RemoveListener(OnClickContinue);
        }

#if UNITY_EDITOR
        [Button]
        private void FindSlotItem()
        {
            slots = new List<TreasureSlot>();
            slots.AddRange(GetComponentsInChildren<TreasureSlot>());

            int i = 1;

            foreach (var slot in slots)
            {
                slot.name = "SlotItem_" + (i++);
                UnityEditor.EditorUtility.SetDirty(slot);
            }
        }
#endif
    }
}
