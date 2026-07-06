using System;
using System.Threading;
using Cysharp.Text;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class WinPopup : PopupUI
    {
        [Header("Display")]
        [SerializeField] private TextMeshProUGUI coinText;
        [SerializeField] private TextMeshProUGUI levelText;

        [Header("Item Unlock Progress")]
        [SerializeField] private ItemUnlockProgressUI itemUnlockProgressUI;

        [Header("Multiplier")]
        [SerializeField] private MultiplierSliderUI multiplierSlider;
        [SerializeField] private TextMeshProUGUI adsButtonCoinText;

        [Header("Buttons")]
        [SerializeField] private Button noThanksButton;
        [SerializeField] private Button adsMultiplyButton;

        [Header("Settings")]
        [SerializeField] private float delayShowNoThanksButton = 1.5f;
        [SerializeField] private float scaleShowNoThanksDuration = 0.35f;

        private Action _onClosed;
        private WinData _data;

        private Tween _scaleNoThanksTween;

        private CancellationTokenSource _cts;

        // ─────────────────────────────────────────
        private new void Start()
        {
            base.Start();
            noThanksButton.onClick.AddListener(OnClickNext);
            adsMultiplyButton.onClick.AddListener(OnClickMultiply);
        }

        public void Setup(WinData data, Action onClosed = null)
        {
            _data = data;
            _onClosed = onClosed;

            levelText?.SetText(ZString.Concat("Level ", data.LevelId + 1));
            coinText?.SetText(ZString.Concat("+", data.CoinEarned));
        }

        // ─────────────────────────────────────────
        public override void Show(Action callback = null)
        {
            Time.timeScale = 0f;
            StopAll();
            _cts = new CancellationTokenSource();

            noThanksButton.gameObject.SetActive(false);

            // Item unlock progress (unchanged)
            var db = DataManager.Instance?.ItemUnlockDatabase;
            int currentLevel = _data.LevelId + 1;
            itemUnlockProgressUI?.Setup(currentLevel, db, _cts.Token);

            // Multiplier slider
            if (multiplierSlider != null)
            {
                multiplierSlider.OnMultiplierChanged += OnMultiplierChanged;
                multiplierSlider.Play();
            }

            ShowNoThanksButtonWithDelay(_cts.Token).Forget();
            base.Show(callback);
        }

        public override void Hide(Action callback = null)
        {
            StopAll();
            base.Hide(callback);
            Time.timeScale = 1f;
        }

        // ─────────────────────────────────────────
        protected override void OnShowComplete()
        {
            base.OnShowComplete();
            AnimateCoinText();
        }

        private void AnimateCoinText()
        {
            if (coinText == null) return;
            coinText.transform.DOKill();
            coinText.transform
                .DOPunchScale(Vector3.one * 0.4f, 0.4f, vibrato: 6)
                .SetUpdate(true);
        }

        private async UniTask ShowNoThanksButtonWithDelay(CancellationToken token)
        {
            await UniTask.Delay(TimeSpan.FromSeconds(delayShowNoThanksButton), ignoreTimeScale: true, cancellationToken: token);
            noThanksButton.transform.localScale = Vector3.zero;
            noThanksButton.gameObject.SetActive(true);

            _scaleNoThanksTween?.Kill();
            _scaleNoThanksTween = noThanksButton.transform
                .DOScale(Vector3.one, scaleShowNoThanksDuration)
                .SetEase(Ease.OutBack)
                .SetUpdate(true)
                .SetLink(noThanksButton.gameObject);
        }

        private void OnMultiplierChanged(int multiplier)
        {
            if (adsButtonCoinText == null) return;

            int target = _data.CoinEarned * multiplier;
            adsButtonCoinText.SetText(ZString.Concat("+", target));
        }

        // ─────────────────────────────────────────
        private void OnClickNext()
        {
            if (!canClick) return;
            canClick = false;
            multiplierSlider?.Stop();
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            Proceed(_data.CoinEarned);
        }

        private void OnClickMultiply()
        {
            if (!canClick) return;

            ManagerAds.ins?.ShowRewarded(success =>
            {
                if (!success)
                {
                    GameLogger.Log("Ads Click Multiply Failed");
                    return;
                }
                
                canClick = true;
                multiplierSlider?.Stop();

                int multiplied = _data.CoinEarned * (multiplierSlider?.CurrentMultiplier ?? 1);
                AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
                Proceed(multiplied);

            }, "REWARD_MULTIPLY_COIN");
        }

        private void Proceed(int coinAmount)
        {
            DataManager.Instance?.AddCurrency(coinAmount);
            Hide(() => _onClosed?.Invoke());
        }

        // ─────────────────────────────────────────
        private void StopAll()
        {
            if (_cts != null)
            {
                _cts.Cancel();
                _cts.Dispose();
                _cts = null;
            }

            if (multiplierSlider != null)
            {
                multiplierSlider.Stop();
                multiplierSlider.OnMultiplierChanged -= OnMultiplierChanged;
            }

            _scaleNoThanksTween?.Kill();
            _scaleNoThanksTween = null;

            coinText?.transform.DOKill();
        }

        private void OnDisable() => StopAll();

        protected override void OnDestroy()
        {
            base.OnDestroy();
            StopAll();
            noThanksButton.onClick.RemoveListener(OnClickNext);
            adsMultiplyButton.onClick.RemoveListener(OnClickMultiply);
        }
    }
}