using System;
using System.Collections.Generic;
using System.Threading;
using Coffee.UIExtensions;
using Cysharp.Text;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class WinPopup : PopupUI
    {
        [Header("Display")] [SerializeField] private TextMeshProUGUI coinText;
        [SerializeField] private TextMeshProUGUI levelText;

        [Header("Item Unlock Progress")] [SerializeField]
        private ItemUnlockProgressUI itemUnlockProgressUI;

        [Header("Multiplier")] [SerializeField]
        private MultiplierSliderUI multiplierSlider;

        [SerializeField] private TextMeshProUGUI adsButtonCoinText;

        [Header("Buttons")] [SerializeField] private Button noThanksButton;
        [SerializeField] private Button adsMultiplyButton;

        [Header("Settings")] [SerializeField] private float delayShowNoThanksButton = 2f;
        [SerializeField] private float scaleShowNoThanksDuration = 0.35f;

        [Header("Animation")]
        [SerializeField] private SkeletonGraphic skeletonAnimation;
        [SerializeField] private List<UIParticle> particles;
        [SerializeField] private Image background;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform glow;
        
        [Header("Reward Fly")]
        [SerializeField] private Transform coinSpawnPoint;
        [SerializeField] private RewardValue coinRewardPrefab;
        [SerializeField] private CanvasGroup interactionDimGroup;
        [SerializeField, Range(0f, 1f)] private float interactionDimAlpha = 0.5f;
        [SerializeField] private float interactionDimDuration = 0.15f;
        
        private const string StartAnim = "1start";
        private const string AppearAnim = "2.appear";
        private const string IdleAnim = "3.idle";

        private Action _onClosed;
        private WinData _data;

        private Tween _scaleNoThanksTween;
        private Tween _scaleAdsButtonTween;
        
        private CancellationTokenSource _cts;

        // ─────────────────────────────────────────
        private new void Start()
        {
            base.Start();
            noThanksButton.onClick.AddListener(OnClickNext);
            adsMultiplyButton.onClick.AddListener(OnClickMultiply);
            adsButtonCoinText.raycastTarget = false;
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
            canClick = false;

            SetBackGroundAlpha(0);
            group.alpha = 0;
            group.interactable = false;
            adsMultiplyButton.transform.localScale = Vector3.one;
            adsMultiplyButton.transform.localScale = Vector3.zero;
            noThanksButton.transform.localScale = Vector3.zero;
            noThanksButton.gameObject.SetActive(false);
            skeletonAnimation.gameObject.SetActive(false);
            if (interactionDimGroup != null)
                interactionDimGroup.alpha = 1f;

            // Item unlock progress (unchanged)
            var db = DataManager.Instance?.ItemUnlockDatabase;
            int currentLevel = _data.LevelId + 1;
            itemUnlockProgressUI?.Prepare(currentLevel, db);

            // Multiplier slider
            if (multiplierSlider != null)
            {
                multiplierSlider.OnMultiplierChanged += OnMultiplierChanged;
            }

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
            await UniTask.Delay(TimeSpan.FromSeconds(delayShowNoThanksButton), ignoreTimeScale: true,
                cancellationToken: token);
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
            adsButtonCoinText.SetText(ZString.Concat(target));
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
            canClick = false;

            if (ManagerAds.ins == null)
            {
                canClick = true;
                GameLogger.Log("Ads Manager Is Missing");
                return;
            }

            ManagerAds.ins.ShowRewarded(success =>
            {
                if (!success)
                {
                    canClick = true;
                    GameLogger.Log("Ads Click Multiply Failed");
                    return;
                }

                multiplierSlider?.Stop();
                _scaleAdsButtonTween?.Kill();
                _scaleAdsButtonTween = null;
                
                int multiplied = _data.CoinEarned * (multiplierSlider?.CurrentMultiplier ?? 1);
                AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
                Proceed(multiplied);
            }, "REWARD_MULTIPLY_COIN");
        }

        private void Proceed(int coinAmount)
        {
            PlayCoinRewardThenCloseAsync(coinAmount).Forget();
        }

        private async UniTaskVoid PlayCoinRewardThenCloseAsync(int coinAmount)
        {
            var ct = _cts?.Token ?? CancellationToken.None;

            var rewardCollector = UIManager.Instance?.RewardCollector;

            if(rewardCollector == null) return;

            SetInteractionDim(true);
            var currencyDisplay = UIManager.Instance.CurrencyDisplay;
            
            if (coinAmount > 0 && rewardCollector != null && currencyDisplay != null && coinRewardPrefab != null)
            {
                currencyDisplay.BeginManualUpdate();
                
                var startValue = DataManager.Instance?.PlayerData.Currency ?? 0;
                DataManager.Instance?.AddCurrency(coinAmount);
                
                var runningTotal = startValue;

                void OnCoinLanded(int value)
                {
                    AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxCoinFly);
                    runningTotal += value;
                    currencyDisplay.ApplyManualValue(runningTotal, animate: false);
                }

                rewardCollector.OnRewardCollected += OnCoinLanded;

                try
                {
                    AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxCoinAppear);
                    
                    await rewardCollector.CollectRewards(currencyDisplay.CoinFlyTarget, coinAmount, coinRewardPrefab, coinSpawnPoint, ct);
                }
                catch (OperationCanceledException) { }
                finally
                {
                    rewardCollector.OnRewardCollected -= OnCoinLanded;
                    currencyDisplay.EndManualUpdate();
                }
            }
            else
            {
                DataManager.Instance?.AddCurrency(coinAmount);
            }

            Hide(() => _onClosed?.Invoke());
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

            _scaleAdsButtonTween?.Kill();
            _scaleAdsButtonTween = null;
            
            background?.DOKill();
            group?.DOKill();
            glow?.DOKill();
            
            adsMultiplyButton?.transform.DOKill();
            adsMultiplyButton?.transform.DOKill();
            noThanksButton?.transform.DOKill();
            coinText?.transform.DOKill();
            SetConfettiParticlesActive(false);
            itemUnlockProgressUI.StopAll();
        }

        private async UniTask PlayOneShotAsync(
            string animName,
            CancellationToken ct)
        {
            if (skeletonAnimation == null || skeletonAnimation.AnimationState == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(animName) ||
                skeletonAnimation.Skeleton?.Data?.FindAnimation(animName) == null)
            {
                return;
            }

            var tcs = new UniTaskCompletionSource();
            var trackEntry = skeletonAnimation.AnimationState.SetAnimation(0, animName, loop: false);

            trackEntry.Complete += _ => tcs.TrySetResult();
            trackEntry.Interrupt += _ => tcs.TrySetResult();

            await tcs.Task.AttachExternalCancellation(ct);
        }

        private void PlayIdle() => skeletonAnimation.AnimationState.SetAnimation(0, IdleAnim, loop: true);

        protected override void AnimateShow(Action callback = null)
        {
            AnimateAsync(_cts.Token, callback).Forget();
        }

        protected async UniTask AnimateAsync(CancellationToken ct, Action callback = null)
        {
            await background.DOFade(0.9f, 0.2f)
                .SetEase(Ease.OutSine)
                .SetUpdate(true)
                .ToUniTask(cancellationToken: ct);

            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxVictory);
            
            skeletonAnimation.gameObject.SetActive(true);
            await PlayOneShotAsync(StartAnim, ct);

            SetConfettiParticlesActive(true);

            await UniTask.Delay(TimeSpan.FromSeconds(0.3f), ignoreTimeScale: true, cancellationToken: ct);
            await PlayOneShotAsync(AppearAnim, ct);

            List<UniTask> tasks = new List<UniTask>();

            tasks.Add(group.DOFade(1f, 0.3f).SetEase(Ease.OutSine)
                .SetUpdate(true)
                .ToUniTask(cancellationToken: ct));
            tasks.Add(adsMultiplyButton.transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack)
                .SetUpdate(true)
                .ToUniTask(cancellationToken: ct));

            await UniTask.WhenAll(tasks);

            group.interactable = true;
            multiplierSlider?.Play();
            
            PlayItemUnlockAnimationAsync(ct).Forget();
            PlayIdle();

            callback?.Invoke();
            OnShowComplete();
            ShowNoThanksButtonWithDelay(ct).Forget();
            ShowScaleAdsButtonLoop();
            ShowGlowRotateLoop();
        }

        private async UniTask PlayItemUnlockAnimationAsync(CancellationToken ct)
        {
            if (itemUnlockProgressUI == null) return;

            try
            {
                await itemUnlockProgressUI.PlayAnimationAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // Popup closed while the unlock animation was playing.
            }
        }
        
        private void ShowScaleAdsButtonLoop()
        {
            _scaleAdsButtonTween?.Kill();

            _scaleAdsButtonTween = adsMultiplyButton.transform.DOScale(Vector3.one * 0.85f, 0.8f)
                .SetEase(Ease.OutSine)
                .SetUpdate(true)
                .SetLoops(-1, LoopType.Yoyo);
        }

        private void ShowGlowRotateLoop()
        {
            glow.rotation = Quaternion.Euler(0f, 0f, 0f);
            Vector3 rotateDirection = new Vector3(0f, 0f, 360f);
            
            glow.DORotate(rotateDirection, 5f, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear)
                .SetUpdate(true)
                .SetLoops(-1, LoopType.Restart);
        }

        private void SetConfettiParticlesActive(bool active)
        {
            if (particles == null) return;

            foreach (var particle in particles)
                SetParticleActive(particle, active);
        }

        private static void SetParticleActive(UIParticle particle, bool active)
        {
            if (particle == null) return;

            if(particle.gameObject.activeSelf != active) 
                particle.gameObject.SetActive(active);
            
            if (!active) return;
            
            if (particle.raycastTarget)
                particle.raycastTarget = false;
        }

        protected void SetBackGroundAlpha(float alpha)
        {
            if (background == null) return;

            Color c = background.color;
            c.a = alpha;
            background.color = c;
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
