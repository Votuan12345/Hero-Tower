using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class LosePopup : PopupUI
    {
        [Header("Buttons")] [SerializeField] private Button restartButton;
        [SerializeField] private Button reviveButton;
        [SerializeField] private Button outOfReviveButton;

        [Header("Animation")]
        [SerializeField] private Image background;
        [SerializeField, Range(0f, 1f)] private float backgroundAlpha = 0.9f;
        [SerializeField] private RectTransform bannerRoot;
        [SerializeField] private float bannerDropOffset = 150f;
        [SerializeField] private float bannerDropDuration = 0.6f;
        [Tooltip("Object CHA bọc Ground + Shadow + 2 Spine — chỉ hiện dần, không nhấp nhô.")]
        [SerializeField] private RectTransform characterRoot;
        [SerializeField] private CanvasGroup characterGroup;
        [SerializeField] private List<SkeletonGraphic> characterSpines;
        [Tooltip("Object bọc Spine hero + shadow của hero.")]
        [SerializeField] private RectTransform heroRoot;
        [SerializeField] private RectTransform heroSoloAnchor;
        [SerializeField] private RectTransform heroWithPrincessAnchor;
        [SerializeField] private GameObject princessRoot;
        [SerializeField, Range(0.5f, 1f)] private float characterIntroScale = 0.9f;
        [SerializeField] private float characterIntroDuration = 0.4f;
        [SerializeField] private float buttonPulseScale = 1.08f;
        [SerializeField] private float delayShowRestartButton = 2f;
        [SerializeField] private float scaleShowRestartDuration = 0.35f;

        private Action _onRestart;
        private Action _onRevive;
        private Action _onClosed;
        private bool _canRevive;
        private bool _showPrincess;

        private CancellationTokenSource _cts;
        private Tween _pulseTween;

        private bool _originsCached;
        private Vector3 _bannerScale = Vector3.one;
        private Vector2 _bannerPos;
        private Vector3 _characterScale = Vector3.one;

        private Button MainButton => _canRevive ? reviveButton : outOfReviveButton;

        private void Start()
        {
            restartButton.onClick.AddListener(OnClickRestart);
            reviveButton.onClick.AddListener(OnClickRevive);
            outOfReviveButton.onClick.AddListener(OnClickRestart);
        }

        public void Setup(Action onRestart = null, Action onRevive = null, bool canRevive = true,
            Action onClosed = null, bool showPrincess = false)
        {
            _onRestart = onRestart;
            _onRevive = onRevive;
            _onClosed = onClosed;
            _canRevive = canRevive;
            _showPrincess = showPrincess;

            reviveButton.gameObject.SetActive(canRevive);
            restartButton.gameObject.SetActive(canRevive);
            outOfReviveButton.gameObject.SetActive(!canRevive);
        }

        private void OnClickRestart()
        {
            if (!_canClick) return;
            _canClick = false;
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            Hide(() => _onRestart?.Invoke());
        }

        private void OnClickRevive()
        {
            if (!_canClick) return;

            if (ManagerAds.ins == null)
            {
                _canClick = false;

                AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxUseBooster);
                Hide(() => _onRevive?.Invoke());
            }
            else
            {
                ManagerAds.ins.ShowRewarded(success =>
                {
                    if (!success)
                    {
                        _canClick = true;
                        GameLogger.Log("Ads Revive Failed");
                        return;
                    }

                    _canClick = false;

                    AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxUseBooster);
                    Hide(() => _onRevive?.Invoke());
                }, "REWARD_REVIVE");
            }
        }

        // Cache ở Show (không phải Awake) vì Show đặt scale 0 trước khi tween vào.
        private void CacheOriginsOnce()
        {
            if (_originsCached) return;
            _originsCached = true;

            if (bannerRoot != null)
            {
                _bannerScale = bannerRoot.localScale;
                _bannerPos = bannerRoot.anchoredPosition;
            }

            if (characterRoot != null) _characterScale = characterRoot.localScale;
        }

        public override void Show(Action callback = null)
        {
            CacheOriginsOnce();
            Time.timeScale = 0f;
            StopAll();
            _cts = new CancellationTokenSource();
            _canClick = false;

            ApplyCharacterLayout();
            SetBackgroundAlpha(0f);
            if (bannerRoot != null) bannerRoot.localScale = Vector3.zero;
            if (characterGroup != null) characterGroup.alpha = 0f;
            if (MainButton != null) MainButton.transform.localScale = Vector3.zero;
            if (_canRevive)
            {
                restartButton.transform.localScale = Vector3.zero;
                restartButton.gameObject.SetActive(false);
            }

            base.Show(callback);
        }

        private void ApplyCharacterLayout()
        {
            if (princessRoot != null) princessRoot.SetActive(_showPrincess);

            var anchor = _showPrincess ? heroWithPrincessAnchor : heroSoloAnchor;
            if (heroRoot != null && anchor != null) heroRoot.position = anchor.position;
        }

        public override void Hide(Action callback = null)
        {
            StopAll();
            _onClosed?.Invoke();
            base.Hide(callback);
            Time.timeScale = 1f;
        }

        protected override void AnimateShow(Action callback = null)
        {
            AnimateAsync(_cts.Token, callback).Forget();
        }

        private async UniTask AnimateAsync(CancellationToken ct, Action callback)
        {
            if (background != null)
            {
                await background.DOFade(backgroundAlpha, 0.25f)
                    .SetEase(Ease.OutSine)
                    .SetUpdate(true)
                    .ToUniTask(cancellationToken: ct);
            }

            if (_canRevive) ShowRestartButtonWithDelayAsync(ct).Forget();

            PlayCharacterIn();
            await DelayRealtime(0.15f, ct);

            PlayBannerIn();
            await DelayRealtime(0.45f, ct);

            var mainButton = MainButton;
            if (mainButton != null)
            {
                await mainButton.transform.DOScale(Vector3.one, 0.3f)
                    .SetEase(Ease.OutBack)
                    .SetUpdate(true)
                    .ToUniTask(cancellationToken: ct);
            }

            callback?.Invoke();
            OnShowComplete();
            PlayButtonPulse(mainButton != null ? mainButton.transform : null);
        }

        private static UniTask DelayRealtime(float seconds, CancellationToken ct) =>
            UniTask.Delay(TimeSpan.FromSeconds(seconds), ignoreTimeScale: true, cancellationToken: ct);

        private async UniTaskVoid ShowRestartButtonWithDelayAsync(CancellationToken ct)
        {
            try
            {
                await DelayRealtime(delayShowRestartButton, ct);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            restartButton.transform.localScale = Vector3.zero;
            restartButton.gameObject.SetActive(true);
            restartButton.transform.DOScale(Vector3.one, scaleShowRestartDuration)
                .SetEase(Ease.OutBack)
                .SetUpdate(true)
                .SetLink(restartButton.gameObject);
        }

        private void PlayBannerIn()
        {
            if (bannerRoot == null) return;

            bannerRoot.DOKill();
            bannerRoot.localScale = _bannerScale;
            bannerRoot.localRotation = Quaternion.identity;
            bannerRoot.anchoredPosition = _bannerPos + new Vector2(0f, bannerDropOffset);

            // Lose: banner rơi xuống nảy nặng rồi đứng yên (không "thở" như Win).
            DOTween.Sequence()
                .Append(bannerRoot.DOAnchorPos(_bannerPos, bannerDropDuration).SetEase(Ease.OutBounce))
                .Join(bannerRoot.DOScale(_bannerScale, 0.2f).From(_bannerScale * 0.6f).SetEase(Ease.OutSine))
                .SetUpdate(true)
                .SetTarget(bannerRoot);
        }

        private void PlayCharacterIn()
        {
            RestartSpines(characterSpines);

            if (characterGroup != null)
            {
                characterGroup.DOKill();
                characterGroup.DOFade(1f, characterIntroDuration)
                    .SetEase(Ease.OutSine)
                    .SetUpdate(true)
                    .SetTarget(characterGroup);
            }

            if (characterRoot == null) return;

            characterRoot.DOKill();
            characterRoot.localScale = _characterScale * characterIntroScale;
            characterRoot.DOScale(_characterScale, characterIntroDuration)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true)
                .SetTarget(characterRoot);
        }

        private static void RestartSpines(List<SkeletonGraphic> spines)
        {
            if (spines == null) return;

            foreach (var spine in spines)
            {
                if (spine == null || !spine.gameObject.activeInHierarchy ||
                    string.IsNullOrEmpty(spine.startingAnimation)) continue;

                spine.Initialize(false);
                spine.AnimationState?.SetAnimation(0, spine.startingAnimation, spine.startingLoop);
            }
        }

        private void PlayButtonPulse(Transform target)
        {
            _pulseTween?.Kill();
            if (target == null) return;

            _pulseTween = target.DOScale(Vector3.one * buttonPulseScale, 0.6f)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(target.gameObject);
        }

        private void StopAll()
        {
            if (_cts != null)
            {
                _cts.Cancel();
                _cts.Dispose();
                _cts = null;
            }

            _pulseTween?.Kill();
            _pulseTween = null;

            if (background != null) background.DOKill();
            ResetButtonScale(reviveButton);
            ResetButtonScale(outOfReviveButton);
            ResetButtonScale(restartButton);

            ResetJuice();
        }

        private static void ResetButtonScale(Button button)
        {
            if (button == null) return;

            button.transform.DOKill();
            button.transform.localScale = Vector3.one;
        }

        private void ResetJuice()
        {
            if (!_originsCached) return;

            if (bannerRoot != null)
            {
                bannerRoot.DOKill();
                bannerRoot.localScale = _bannerScale;
                bannerRoot.localRotation = Quaternion.identity;
                bannerRoot.anchoredPosition = _bannerPos;
            }

            if (characterRoot != null)
            {
                characterRoot.DOKill();
                characterRoot.localScale = _characterScale;
            }

            if (characterGroup != null)
            {
                characterGroup.DOKill();
                characterGroup.alpha = 1f;
            }
        }

        private void SetBackgroundAlpha(float alpha)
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
            restartButton.onClick.RemoveListener(OnClickRestart);
            reviveButton.onClick.RemoveListener(OnClickRevive);
            outOfReviveButton.onClick.RemoveListener(OnClickRestart);
        }
    }
}
