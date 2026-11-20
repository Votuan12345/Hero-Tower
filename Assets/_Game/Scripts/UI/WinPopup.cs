using System;
using System.Collections.Generic;
using System.Threading;
using Coffee.UIExtensions;
using Cysharp.Text;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Game.Core;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class WinPopup : PopupUI
    {
        [Header("Display")][SerializeField] private TextMeshProUGUI coinText;
        [SerializeField] private TextMeshProUGUI levelText;

        [Header("Item Unlock Progress")]
        [SerializeField]
        private ItemUnlockProgressUI itemUnlockProgressUI;

        [Header("Multiplier")]
        [SerializeField]
        private MultiplierSliderUI multiplierSlider;

        [SerializeField] private TextMeshProUGUI adsButtonCoinText;

        [Header("Buttons")][SerializeField] private Button noThanksButton;
        [SerializeField] private Button adsMultiplyButton;

        [Header("Settings")][SerializeField] private float delayShowNoThanksButton = 2f;
        [SerializeField] private float scaleShowNoThanksDuration = 0.35f;

        [Header("Animation")]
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

        [Header("Win Juice")]
        [Tooltip("Banner VICTORY (TitleVictoryImg).")]
        [SerializeField] private RectTransform bannerRoot;
        [Tooltip("Object CHA bọc 2 Spine nhân vật — chỉ trồi lên + hiện dần 1 lần, không nhấp nhô.")]
        [SerializeField] private RectTransform characterRoot;
        [SerializeField] private CanvasGroup characterGroup;
        [SerializeField] private SkeletonGraphic playerSpine;
        [SerializeField] private SkeletonGraphic pricessSpine;
        [SerializeField] private RectTransform playerSoloAnchor;
        [SerializeField] private RectTransform playerWithPrincessAnchor;

        [Tooltip("Icon tiến độ (12%). Để trống = dùng transform của itemUnlockProgressUI.")]
        [SerializeField] private RectTransform progressIconRoot;
        [Tooltip("Thanh nhân X2..X5. Để trống = dùng transform của multiplierSlider.")]
        [SerializeField] private RectTransform multiplierRoot;
        [Tooltip("Object bọc nút Ad (AdsButtonPulse) để pulse — tách khỏi scale hover/press của UIButton. Để trống = pulse chính nút.")]
        [SerializeField] private RectTransform adsPulseTarget;
        [Tooltip("Text số coin trên nút COLLECT (RewardPriceTxt).")]
        [SerializeField] private TextMeshProUGUI collectCoinText;
        [SerializeField] private float characterJumpOffset = 250f;
        [SerializeField] private float multiplierSlideOffset = 150f;
        [SerializeField] private float adsPulseScale = 1.08f;
        [SerializeField] private float coinCountDuration = 0.45f;

        private const string StartAnim = "1start";
        private const string AppearAnim = "2.appear";
        private const string IdleAnim = "3.idle";

        private Action _onClosed;
        private Action _onMultiplyClicked;
        private WinData _data;

        private Tween _scaleNoThanksTween;
        private Tween _scaleAdsButtonTween;

        private CancellationTokenSource _cts;

        private Tween _adsCoinTween;
        private int _adsCoinShown;

        private Vector3 _bannerScale = Vector3.one;
        private Vector3 _characterScale = Vector3.one;
        private Vector2 _characterPos;
        private Vector3 _progressIconScale = Vector3.one;
        private Vector3 _multiplierScale = Vector3.one;
        private Vector2 _multiplierPos;
        private Vector3 _adsPulseOriginScale = Vector3.one;

        private List<string> playerDanceAnims => playerSpine != null ? new List<string> { "hero_dance_1", "hero_dance_2" } : null;
        private List<string> princessDanceAnims => pricessSpine != null ? new List<string> { "dance" } : null;

        private RectTransform ProgressIconRoot =>
            progressIconRoot != null ? progressIconRoot
            : itemUnlockProgressUI != null ? (RectTransform)itemUnlockProgressUI.transform : null;

        private RectTransform MultiplierRoot =>
            multiplierRoot != null ? multiplierRoot
            : multiplierSlider != null ? (RectTransform)multiplierSlider.transform : null;

        private Transform AdsPulseTarget =>
            adsPulseTarget != null ? adsPulseTarget
            : adsMultiplyButton != null ? adsMultiplyButton.transform : null;

        private bool _originsCached;

        /// <summary>
        /// Lưu scale/vị trí gốc 1 lần, gọi ở đầu Show() TRƯỚC khi ẩn các phần về scale 0.
        /// Không làm trong Awake: WinUI inactive sẵn trong scene nên Awake chạy sau khi Show đã set scale 0.
        /// </summary>
        private void CacheOriginsOnce()
        {
            if (_originsCached) return;
            _originsCached = true;

            if (bannerRoot != null) _bannerScale = bannerRoot.localScale;
            if (characterRoot != null)
            {
                _characterScale = characterRoot.localScale;
                _characterPos = characterRoot.anchoredPosition;
            }

            var progress = ProgressIconRoot;
            if (progress != null) _progressIconScale = progress.localScale;

            var multiplier = MultiplierRoot;
            if (multiplier != null)
            {
                _multiplierScale = multiplier.localScale;
                _multiplierPos = multiplier.anchoredPosition;
            }

            // Pulse trên chính nút → gốc là 1 (UIButton luôn reset về 1).
            if (adsPulseTarget != null) _adsPulseOriginScale = adsPulseTarget.localScale;
        }

        private void Start()
        {
            if (noThanksButton != null) noThanksButton.onClick.AddListener(OnClickNext);
            if (adsMultiplyButton != null) adsMultiplyButton.onClick.AddListener(OnClickMultiply);
            if (adsButtonCoinText != null) adsButtonCoinText.raycastTarget = false;
        }

        public void Setup(WinData data, Action onClosed = null, Action onMultiplyClicked = null)
        {
            _data = data;
            _onClosed = onClosed;
            _onMultiplyClicked = onMultiplyClicked;

            levelText?.SetText(ZString.Concat("Level ", data.LevelId + 1));
            coinText?.SetText(ZString.Concat("+", data.CoinEarned));
            if (collectCoinText != null) collectCoinText.SetText(ZString.Concat(data.CoinEarned));
        }

        public override void Show(Action callback = null)
        {
            CacheOriginsOnce();
            Time.timeScale = 0f;
            StopAll();
            _cts = new CancellationTokenSource();
            _canClick = false;

            ApplyCharacterLayout();
            SetBackGroundAlpha(0);
            group.alpha = 0;
            group.interactable = false;
            if (adsMultiplyButton != null) adsMultiplyButton.transform.localScale = Vector3.zero;
            if (noThanksButton != null)
            {
                noThanksButton.transform.localScale = Vector3.zero;
                noThanksButton.gameObject.SetActive(false);
            }
            if (interactionDimGroup != null)
                interactionDimGroup.alpha = 1f;

            // Ẩn trước các phần sẽ pop-in lần lượt.
            if (bannerRoot != null) bannerRoot.localScale = Vector3.zero;
            if (characterRoot != null) characterRoot.localScale = Vector3.zero;
            if (characterGroup != null) characterGroup.alpha = 0f;
            var progressRoot = ProgressIconRoot;
            if (progressRoot != null) progressRoot.localScale = Vector3.zero;
            var multiplier = MultiplierRoot;
            if (multiplier != null) multiplier.localScale = Vector3.zero;

            _adsCoinShown = 0;
            if (adsButtonCoinText != null) adsButtonCoinText.SetText("0");

            var db = DataManager.Instance?.ItemUnlockDatabase;
            int currentLevel = _data.LevelId + 1;
            itemUnlockProgressUI?.Prepare(currentLevel, db);

            if (multiplierSlider != null)
            {
                multiplierSlider.OnMultiplierChanged += OnMultiplierChanged;
            }

            base.Show(callback);
        }

        public override void Hide(Action callback = null)
        {
            StopAll();
            AudioManager.Instance?.ResumeBackgroundMusic();
            base.Hide(callback);
            Time.timeScale = 1f;
        }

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
            if (noThanksButton == null) return;

            noThanksButton.transform.localScale = Vector3.zero;
            noThanksButton.gameObject.SetActive(true);

            _scaleNoThanksTween?.Kill();
            _scaleNoThanksTween = noThanksButton.transform
                .DOScale(Vector3.one, scaleShowNoThanksDuration)
                .SetEase(Ease.OutBack)
                .SetUpdate(true)
                .SetLink(noThanksButton.gameObject);

            _ = CountUpText(collectCoinText, 0, _data.CoinEarned, coinCountDuration);
        }

        private void OnMultiplierChanged(int multiplier)
        {
            if (adsButtonCoinText == null) return;

            int target = _data.CoinEarned * multiplier;

            // Lần đầu đếm từ 0 lên chậm, các lần đổi ô sau lăn số nhanh.
            float duration = _adsCoinShown == 0 ? coinCountDuration : 0.15f;
            _adsCoinTween?.Kill();
            _adsCoinTween = CountUpText(adsButtonCoinText, _adsCoinShown, target, duration,
                v => _adsCoinShown = v);
        }

        private static Tween CountUpText(TextMeshProUGUI text, int from, int to, float duration,
            Action<int> onValue = null)
        {
            if (text == null) return null;

            text.DOKill();
            int current = from;
            text.SetText(ZString.Concat(from));
            return DOTween.To(() => current, x =>
                {
                    current = x;
                    text.SetText(ZString.Concat(x));
                    onValue?.Invoke(x);
                }, to, duration)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true)
                .SetTarget(text);
        }

        private void OnClickNext()
        {
            if (!_canClick) return;
            _canClick = false;
            multiplierSlider?.Stop();
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            Proceed(_data.CoinEarned);
        }

        private void OnClickMultiply()
        {
            if (!_canClick) return;

            if (ManagerAds.ins == null)
            {
                GameLogger.Log("Ads Manager Is Missing");
                return;
            }

            _onMultiplyClicked?.Invoke();

            ManagerAds.ins.ShowRewarded(success =>
            {
                if (!success)
                {
                    _canClick = true;
                    GameLogger.Log("Ads Click Multiply Failed");
                    return;
                }

                _canClick = false;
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

            if (rewardCollector == null) return;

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

            _adsCoinTween?.Kill();
            _adsCoinTween = null;

            if (background != null) background.DOKill();
            if (group != null) group.DOKill();
            if (glow != null) glow.DOKill();

            if (adsMultiplyButton != null) adsMultiplyButton.transform.DOKill();
            if (noThanksButton != null) noThanksButton.transform.DOKill();
            if (coinText != null) coinText.transform.DOKill();
            if (adsButtonCoinText != null) adsButtonCoinText.DOKill();
            if (collectCoinText != null) collectCoinText.DOKill();

            ResetJuice();
            SetConfettiParticlesActive(false);
            if (itemUnlockProgressUI != null) itemUnlockProgressUI.StopAll();
        }

        /// <summary>Kill các tween "Win Juice" và trả transform về trạng thái gốc.</summary>
        private void ResetJuice()
        {
            if (!_originsCached) return;

            if (bannerRoot != null)
            {
                bannerRoot.DOKill();
                bannerRoot.localScale = _bannerScale;
                bannerRoot.localRotation = Quaternion.identity;
            }

            if (characterRoot != null)
            {
                characterRoot.DOKill();
                characterRoot.localScale = _characterScale;
                characterRoot.anchoredPosition = _characterPos;
            }

            if (characterGroup != null)
            {
                characterGroup.DOKill();
                characterGroup.alpha = 1f;
            }

            var progress = ProgressIconRoot;
            if (progress != null)
            {
                progress.DOKill();
                progress.localScale = _progressIconScale;
            }

            var multiplier = MultiplierRoot;
            if (multiplier != null)
            {
                multiplier.DOKill();
                multiplier.localScale = _multiplierScale;
                multiplier.anchoredPosition = _multiplierPos;
            }

            if (adsPulseTarget != null)
            {
                adsPulseTarget.DOKill();
                adsPulseTarget.localScale = _adsPulseOriginScale;
            }
        }

        protected override void AnimateShow(Action callback = null)
        {
            AnimateAsync(_cts.Token, callback).Forget();
        }

        protected async UniTask AnimateAsync(CancellationToken ct, Action callback = null)
        {
            // 0.00 — nền tối dần
            if (background != null)
            {
                await background.DOFade(0.9f, 0.15f)
                    .SetEase(Ease.OutSine)
                    .SetUpdate(true)
                    .ToUniTask(cancellationToken: ct);
            }

            AudioManager.Instance?.PlayResultMusic(AudioManager.Instance.sfxVictory);

            // Đếm delay nút COLLECT từ đầu chuỗi (≈ 2s sau khi popup mở).
            ShowNoThanksButtonWithDelay(ct).Forget();

            // 0.15 — banner VICTORY punch vào
            PlayBannerIn();
            await DelayRealtime(0.25f, ct);

            // 0.40 — nhân vật nảy lên + confetti
            if (group != null)
                _ = group.DOFade(1f, 0.2f).SetEase(Ease.OutSine).SetUpdate(true);
            PlayCharacterIn();
            SetConfettiParticlesActive(true);
            await DelayRealtime(0.35f, ct);

            // 0.75 — icon tiến độ pop-in rồi chạy anim % cũ
            PlayProgressIconIn();
            PlayItemUnlockAnimationAsync(ct).Forget();
            await DelayRealtime(0.15f, ct);

            // 0.90 — thanh nhân trượt lên, các ô pop lần lượt, kim bắt đầu chạy
            await PlayMultiplierInAsync(ct);
            multiplierSlider?.Play();

            // ~1.20 — nút Ad pop-in (số coin đếm lên qua OnMultiplierChanged)
            if (adsMultiplyButton != null)
            {
                await adsMultiplyButton.transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack)
                    .SetUpdate(true)
                    .ToUniTask(cancellationToken: ct);
            }

            if (group != null) group.interactable = true;

            callback?.Invoke();
            OnShowComplete();
            ShowScaleAdsButtonLoop();
            ShowGlowRotateLoop();
        }

        private static UniTask DelayRealtime(float seconds, CancellationToken ct) =>
            UniTask.Delay(TimeSpan.FromSeconds(seconds), ignoreTimeScale: true, cancellationToken: ct);

        private void PlayBannerIn()
        {
            if (bannerRoot == null) return;

            bannerRoot.DOKill();
            bannerRoot.localScale = Vector3.zero;
            bannerRoot.localRotation = Quaternion.identity;

            DOTween.Sequence()
                .Append(bannerRoot.DOScale(_bannerScale * 1.15f, 0.25f).SetEase(Ease.OutBack))
                .Append(bannerRoot.DOScale(_bannerScale, 0.15f).SetEase(Ease.InOutSine))
                .Insert(0.2f, bannerRoot.DOPunchRotation(new Vector3(0f, 0f, 6f), 0.45f, vibrato: 6))
                .SetUpdate(true)
                .SetTarget(bannerRoot)
                .OnComplete(() =>
                {
                    // "Thở" nhẹ liên tục
                    bannerRoot.DOScale(_bannerScale * 1.04f, 1f)
                        .SetEase(Ease.InOutSine)
                        .SetLoops(-1, LoopType.Yoyo)
                        .SetUpdate(true)
                        .SetLink(bannerRoot.gameObject);
                });
        }

        // Nhân vật đã có anim Spine riêng → chỉ trồi lên 1 lần rồi đứng yên.
        private void PlayCharacterIn()
        {
            RestartSpines();

            if (characterGroup != null)
            {
                characterGroup.DOKill();
                characterGroup.DOFade(1f, 0.25f)
                    .SetEase(Ease.OutSine)
                    .SetUpdate(true)
                    .SetTarget(characterGroup);
            }

            if (characterRoot == null) return;

            characterRoot.DOKill();
            characterRoot.localScale = _characterScale * 0.8f;
            characterRoot.anchoredPosition = _characterPos - new Vector2(0f, characterJumpOffset);

            DOTween.Sequence()
                .Append(characterRoot.DOAnchorPos(_characterPos, 0.45f).SetEase(Ease.OutBack))
                .Join(characterRoot.DOScale(_characterScale, 0.45f).SetEase(Ease.OutBack))
                .SetUpdate(true)
                .SetTarget(characterRoot);
        }

        private void ApplyCharacterLayout()
        {
            if (pricessSpine != null) pricessSpine.gameObject.SetActive(_data.ShowPrincess);

            var anchor = _data.ShowPrincess ? playerWithPrincessAnchor : playerSoloAnchor;
            if (playerSpine != null && anchor != null) playerSpine.rectTransform.position = anchor.position;
        }

        private void RestartSpines()
        {
            if(playerSpine != null)
            {
                var index = UnityEngine.Random.Range(0, playerDanceAnims.Count);
                SpineAnimationUtility.TryPlayLoop(playerSpine, playerDanceAnims[index]);
            }

            if(pricessSpine != null && pricessSpine.gameObject.activeInHierarchy)
            {
                var index = UnityEngine.Random.Range(0, princessDanceAnims.Count);
                SpineAnimationUtility.TryPlayLoop(pricessSpine, princessDanceAnims[index]);
            }
        }

        private void PlayProgressIconIn()
        {
            var root = ProgressIconRoot;
            if (root == null) return;

            root.DOKill();
            root.localScale = Vector3.zero;
            root.DOScale(_progressIconScale, 0.35f)
                .SetEase(Ease.OutBack)
                .SetUpdate(true)
                .SetLink(root.gameObject);
        }

        private async UniTask PlayMultiplierInAsync(CancellationToken ct)
        {
            var root = MultiplierRoot;
            if (root == null) return;

            root.DOKill();
            root.localScale = _multiplierScale;
            root.anchoredPosition = _multiplierPos - new Vector2(0f, multiplierSlideOffset);

            var seq = DOTween.Sequence()
                .Append(root.DOAnchorPos(_multiplierPos, 0.3f).SetEase(Ease.OutCubic));

            if (multiplierSlider != null)
                _ = seq.Insert(0.1f, multiplierSlider.CreateSlotsIntro(0.05f, 0.2f));

            await seq.SetUpdate(true)
                .SetTarget(root)
                .ToUniTask(cancellationToken: ct);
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

            var target = AdsPulseTarget;
            if (target == null) return;

            _scaleAdsButtonTween = target.DOScale(_adsPulseOriginScale * adsPulseScale, 0.6f)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(target.gameObject);
        }

        private void ShowGlowRotateLoop()
        {
            if (glow == null) return;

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

            if (particle.gameObject.activeSelf != active)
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

        protected override void OnDisable()
        {
            base.OnDisable();
            StopAll();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            StopAll();
            noThanksButton.onClick.RemoveListener(OnClickNext);
            adsMultiplyButton.onClick.RemoveListener(OnClickMultiply);
        }
    }
}
