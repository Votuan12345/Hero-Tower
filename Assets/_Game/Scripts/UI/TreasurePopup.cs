using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class TreasurePopup : PopupUI
    {
        [Header("Slots — 9 pre-placed")]
        [RequiredListLength(9)]
        [SerializeField] private List<TreasureSlot> slots;

        [Header("Ref")]
        [SerializeField] private TreasurePoolSO treasurePool;
        
        [Header("Result Panel")]
        [SerializeField] private RewardResultPanel rewardResultPanel;
        [SerializeField] private int revealResultDelayMs = 600;

        [Header("Buttons")]
        [SerializeField] private Button watchAdsButton;
        [SerializeField] private Button noThanksButton;
        [SerializeField] private Button returnButton;
        
        private Action _onClosed;
        private CancellationTokenSource _cts;
        private List<TreasurePrize> _prizes;
        
        private const int    KeyGrantAmount = 3;
        
        private int  _revealedCount;
        private bool _isRevealing;

        private bool _isInit;
        
        // ─────────────────────────────────────────────────
        private new void Start()
        {
            base.Start();
            watchAdsButton.onClick.AddListener(OnClickWatchAds);
            noThanksButton.onClick.AddListener(OnClickNoThanks);
            returnButton.onClick.AddListener(OnClickNoThanks);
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
                s.Init(treasurePool.ChestClosed, treasurePool.ChestOpen, treasurePool.CoinSprite);
            }
        }

        public void Setup(Action onClosed = null)
        {
            if(!_isInit) Init();
            
            _onClosed     = onClosed;
            _prizes       = treasurePool.PickRandom9();
            _revealedCount = 0;
            _isRevealing   = false;

            watchAdsButton.gameObject.SetActive(false);
            noThanksButton.gameObject.SetActive(false);
            returnButton.gameObject.SetActive(false);
            
            for (int i = 0; i < slots.Count; i++)
            {
                var prize = i < _prizes.Count ? _prizes[i] : new TreasurePrize();
                slots[i].Setup(prize, OnSlotTapped);
            }
        }

        public override void Show(Action callback = null)
        {
            StopAll();
            Time.timeScale = 0f;
            _cts = new CancellationTokenSource();
            base.Show(callback);
        }

        public override void Hide(Action callback = null)
        {
            StopAll();
            base.Hide(callback);
            Time.timeScale = 1;
        }

        // ─────────────────────────────────────────────────
        private void OnSlotTapped(TreasureSlot slot)
        {
            if (_isRevealing || slot.IsRevealed || !canClick) return;
            RevealSlotAsync(slot, _cts.Token).Forget();
        }

        private async UniTaskVoid RevealSlotAsync(TreasureSlot slot, CancellationToken ct)
        {
            _isRevealing = true;
            SetAllSlotsInteractable(false);

            try
            {
                await slot.RevealAsync(ct);
                GrantPrize(slot.GetPrize());
                
                DataManager.Instance?.UseKeyCollected();
                
                await rewardResultPanel.ShowAndWaitAsync(slot.GetPrize(), revealResultDelayMs, ct);

                _revealedCount++;

                RefreshButtonState();
            }
            catch (OperationCanceledException) { }
            finally
            {
                _isRevealing = false;
            }
        }

        // ─────────────────────────────────────────────────
        private void OnClickWatchAds()
        {
            if (_isRevealing || !canClick) return;

            // TODO: AdsManager.ShowRewarded(onSuccess: () => { ... })
            GameLogger.Log("[TreasurePopup] Watch Ads +3 keys — stub");

            DataManager.Instance?.AddKeyCollected(KeyGrantAmount);

            watchAdsButton.gameObject.SetActive(false);
            noThanksButton.gameObject.SetActive(false);
            returnButton.gameObject.SetActive(false);
            SetUnrevealedSlotsInteractable(true);
        }

        private void OnClickNoThanks()
        {
            if (_isRevealing || !canClick) return;
            canClick = false;
            Hide(() => _onClosed?.Invoke());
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
        
        private void RefreshButtonState()
        {
            bool allRevealed = _revealedCount >= slots.Count;

            if (allRevealed)
            {
                watchAdsButton.gameObject.SetActive(false);
                noThanksButton.gameObject.SetActive(false);

                returnButton.gameObject.SetActive(true);
                return;
            }

            bool hasKeys = DataManager.Instance?.HasEnoughKeys() ?? false;

            if(returnButton.gameObject.activeSelf) returnButton.gameObject.SetActive(false);
            
            if (hasKeys)
            {
                watchAdsButton.gameObject.SetActive(false);
                noThanksButton.gameObject.SetActive(false);
                SetUnrevealedSlotsInteractable(true);
            }
            else
            {
                watchAdsButton.gameObject.SetActive(true);
                noThanksButton.gameObject.SetActive(true);
            }
        }

        // ─────────────────────────────────────────────────
        private void StopAll()
        {
            if (_cts == null) return;
            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
            rewardResultPanel?.Hide();
        }

        private void OnDisable() => StopAll();

        protected override void OnDestroy()
        {
            base.OnDestroy();
            StopAll();
            watchAdsButton.onClick.RemoveListener(OnClickWatchAds);
            noThanksButton.onClick.RemoveListener(OnClickNoThanks);
            returnButton.onClick.RemoveListener(OnClickNoThanks);
        }
    }
}