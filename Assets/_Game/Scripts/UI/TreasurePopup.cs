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
        [SerializeField] private Button adsKeyButton;
        [SerializeField] private CanvasGroup adsKeyGroup;
        [SerializeField, Range(0f, 1f)] private float adsKeyDisabledAlpha = 0.5f;
        [SerializeField] private RectTransform adsKeySource;

        [Header("Keys")]
        [SerializeField] private KeyDisplay keyDisplay;
        [Tooltip("Layer chứa key bay; để trống dùng Main.")]
        [SerializeField] private RectTransform flyLayer;
        [SerializeField] private float keyFlyDuration = 0.45f;
        [SerializeField] private float keyJumpPower = 140f;
        [SerializeField] private float keyGrantStagger = 0.15f;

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
        private const string AdsPlacement = "REWARD_TREASURE_KEY";

        private int _revealedCount;
        private bool _isRevealing;
        private bool _isGrantingKeys;
        private bool _isAdsKeyEnabled;
        private readonly List<GameObject> _flyingKeys = new();

        private bool _isInit;
        private int _startCoinValue;

        private RectTransform FlyLayer => flyLayer != null ? flyLayer : main;
        private static int KeyCount => DataManager.Instance?.GetKeyCollected() ?? 0;
        private bool AllRevealed => _revealedCount >= slots.Count;

        private void Start()
        {
            continueButton.onClick.AddListener(OnClickContinue);
            if (adsKeyButton != null)
                adsKeyButton.onClick.AddListener(OnClickAdsKey);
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
            _isGrantingKeys = false;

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

            if (keyDisplay != null)
            {
                keyDisplay.BeginManualUpdate();
                keyDisplay.ApplyManualValue(KeyCount);
            }

            _cts = new CancellationTokenSource();
            base.Show(callback);
        }

        public override void Hide(Action callback = null)
        {
            StopAll();
            UIManager.Instance.CurrencyDisplay?.EndManualUpdate();
            if (keyDisplay != null)
                keyDisplay.EndManualUpdate();

            base.Hide(callback);
            Time.timeScale = 1;
        }

        private bool IsBusy => _isRevealing || _isGrantingKeys;

        private void OnSlotTapped(TreasureSlot slot)
        {
            if (IsBusy || slot.IsRevealed || !_canClick || _cts == null) return;

            if (KeyCount <= 0)
            {
                HintAdsButton();
                return;
            }

            RevealSlotAsync(slot, _cts.Token).Forget();
        }

        private async UniTaskVoid RevealSlotAsync(TreasureSlot slot, CancellationToken ct)
        {
            var keyIndex = KeyCount - 1;
            if (!TrySpendTreasureKey()) return;

            _isRevealing = true;
            RefreshButtonState();

            try
            {
                bool isFreeTier = !_isRvTierActive;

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

                GrantPrize(prize);

                await FlyKeyToChestAsync(keyIndex, slot, ct);

                AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxOpenChest);
                await slot.RevealAsync(prize, ct);

                _revealedCount++;
            }
            catch (OperationCanceledException) { }
            finally
            {
                _isRevealing = false;
                if (!ct.IsCancellationRequested)
                    RefreshButtonState();
            }
        }

        private void OnClickAdsKey()
        {
            if (IsBusy || !_canClick || _cts == null) return;
            if (KeyCount > 0 || AllRevealed) return;

            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            WatchAdsForKeysAsync(_cts.Token).Forget();
        }

        private async UniTaskVoid WatchAdsForKeysAsync(CancellationToken ct)
        {
            _isGrantingKeys = true;
            RefreshButtonState();

            try
            {
                bool success = await RewardedAdsAwaiter.ShowAsync(AdsPlacement, ct);
                if (!success) return;

                _isRvTierActive = true;

                var before = KeyCount;
                DataManager.Instance?.AddKeyCollected(KeyGrantAmount);
                var after = KeyCount;
                RefreshButtonState();

                await PlayKeyGrantAsync(before, after, ct);
            }
            catch (OperationCanceledException) { }
            finally
            {
                _isGrantingKeys = false;
                if (!ct.IsCancellationRequested)
                {
                    if (keyDisplay != null)
                        keyDisplay.ApplyManualValue(KeyCount);
                    RefreshButtonState();
                }
            }
        }

        private async UniTask FlyKeyToChestAsync(int keyIndex, TreasureSlot slot, CancellationToken ct)
        {
            if (keyDisplay == null || keyIndex < 0 || keyIndex >= keyDisplay.SlotCount) return;

            var key = SpawnFlyKey(keyIndex);
            keyDisplay.ApplyManualValue(keyIndex);
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxCollectKey);

            var baseScale = key.localScale;
            var target = (Vector2)FlyLayer.InverseTransformPoint(slot.ChestRect.position);

            try
            {
                await DOTween.Sequence()
                    .Append(key.DOScale(baseScale * 1.5f, 0.12f).SetEase(Ease.OutBack))
                    .Append(key.DOLocalJump(target, keyJumpPower, 1, keyFlyDuration).SetEase(Ease.InQuad))
                    .Join(key.DOLocalRotate(new Vector3(0f, 0f, -360f), keyFlyDuration, RotateMode.FastBeyond360))
                    .Join(key.DOScale(baseScale * 0.6f, keyFlyDuration).SetEase(Ease.InQuad))
                    .SetUpdate(true)
                    .SetTarget(key)
                    .ToUniTask(TweenCancelBehaviour.KillAndCancelAwait, ct);
            }
            finally
            {
                DestroyFlyKey(key.gameObject);
            }
        }

        private async UniTask PlayKeyGrantAsync(int before, int after, CancellationToken ct)
        {
            if (keyDisplay == null) return;

            if (adsKeyButton != null)
            {
                var t = adsKeyButton.transform;
                t.DOKill(true);
                t.DOPunchScale(Vector3.one * 0.15f, 0.3f, 6).SetUpdate(true).SetTarget(t);
            }

            var flights = new List<UniTask>();
            var last = Mathf.Min(after, keyDisplay.SlotCount);
            for (int i = before; i < last; i++)
                flights.Add(FlyKeyToBarAsync(i, (i - before) * keyGrantStagger, ct));

            await UniTask.WhenAll(flights);
        }

        private async UniTask FlyKeyToBarAsync(int keyIndex, float delay, CancellationToken ct)
        {
            var key = SpawnFlyKey(keyIndex);
            var endPos = (Vector2)key.localPosition;
            var endScale = key.localScale;

            var source = adsKeySource != null ? adsKeySource : adsKeyButton != null ? (RectTransform)adsKeyButton.transform : null;
            if (source != null)
                key.localPosition = FlyLayer.InverseTransformPoint(source.position);
            key.localScale = Vector3.zero;

            try
            {
                await DOTween.Sequence()
                    .AppendInterval(delay)
                    .AppendCallback(() => AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxCoinAppear))
                    .Append(key.DOScale(endScale * 1.8f, 0.18f).SetEase(Ease.OutBack))
                    .Append(key.DOLocalJump(endPos, keyJumpPower, 1, keyFlyDuration).SetEase(Ease.InOutQuad))
                    .Join(key.DOLocalRotate(new Vector3(0f, 0f, 360f), keyFlyDuration, RotateMode.FastBeyond360))
                    .Join(key.DOScale(endScale, keyFlyDuration).SetEase(Ease.InQuad))
                    .SetUpdate(true)
                    .SetTarget(key)
                    .ToUniTask(TweenCancelBehaviour.KillAndCancelAwait, ct);
            }
            finally
            {
                DestroyFlyKey(key.gameObject);
            }

            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxCollectKey);
            keyDisplay.ApplyManualValue(keyIndex + 1);
            keyDisplay.PunchKey(keyIndex);
        }

        private RectTransform SpawnFlyKey(int keyIndex)
        {
            var source = keyDisplay.GetKeyIcon(keyIndex);
            var go = Instantiate(source.gameObject, source.parent);
            go.SetActive(true);

            var rect = (RectTransform)go.transform;
            rect.SetParent(FlyLayer, true);
            rect.SetAsLastSibling();
            foreach (var g in go.GetComponentsInChildren<Graphic>(true))
                g.raycastTarget = false;

            _flyingKeys.Add(go);
            return rect;
        }

        private void DestroyFlyKey(GameObject key)
        {
            if (key == null) return;
            _flyingKeys.Remove(key);
            key.transform.DOKill();
            Destroy(key);
        }

        private void HintAdsButton()
        {
            if (adsKeyButton == null || !_isAdsKeyEnabled) return;

            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxTapValid);
            var t = adsKeyButton.transform;
            t.DOKill(true);
            t.DOPunchScale(Vector3.one * 0.12f, 0.35f, 8).SetUpdate(true).SetTarget(t);
        }

        private void OnClickContinue()
        {
            if (IsBusy || !_canClick) return;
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

        private void RefreshButtonState()
        {
            bool hasKeysToSpend = !AllRevealed && KeyCount > 0;

            continueButton.gameObject.SetActive(!hasKeysToSpend && !_isRevealing);

            SetAdsKeyEnabled(!hasKeysToSpend && !AllRevealed && !IsBusy);
        }

        private void SetAdsKeyEnabled(bool enabled)
        {
            _isAdsKeyEnabled = enabled;

            if (adsKeyGroup != null)
            {
                adsKeyGroup.alpha = enabled ? 1f : adsKeyDisabledAlpha;
                adsKeyGroup.interactable = enabled;
            }

            if (adsKeyButton != null)
                adsKeyButton.interactable = enabled;
        }

        private static bool TrySpendTreasureKey()
        {
            return DataManager.Instance?.UseKeyCollected(1) == true;
        }

        private void StopAll()
        {
            if (_cts != null)
            {
                _cts.Cancel();
                _cts.Dispose();
                _cts = null;
            }

            for (int i = _flyingKeys.Count - 1; i >= 0; i--)
                DestroyFlyKey(_flyingKeys[i]);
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
            if (adsKeyButton != null)
                adsKeyButton.onClick.RemoveListener(OnClickAdsKey);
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
