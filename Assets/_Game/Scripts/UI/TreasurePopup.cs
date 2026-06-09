using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Sirenix.OdinInspector;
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

        [Header("Buttons")]
        [SerializeField] private Button continueButton;
        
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

            continueButton.gameObject.SetActive(false);
            
            for (int i = 0; i < slots.Count; i++)
            {
                var prize = i < _prizes.Count ? _prizes[i] : new TreasurePrize();
                slots[i].Setup(prize, OnSlotTapped);
            }

            RefreshButtonState();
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
            SetAllSlotAdsVisible(false);

            try
            {
                if (!TrySpendTreasureKey())
                {
                    var success = await ShowRewardedAdAsync(ct);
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

                await slot.RevealAsync(ct);
                GrantPrize(slot.GetPrize());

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
        private static async UniTask<bool> ShowRewardedAdAsync(CancellationToken ct)
        {
            // TODO: AdsManager.ShowRewarded(onSuccess: () => { ... })
            GameLogger.Log("[TreasurePopup] Watch Ads +3 keys - stub success");
            await UniTask.Yield(cancellationToken: ct);
            return true;
        }

        private void OnClickContinue()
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

        private void OnDisable() => StopAll();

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
            slots = new  List<TreasureSlot>();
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
