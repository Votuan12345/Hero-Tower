using DG.Tweening;
using Firebase.Analytics;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class RatePopup : PopupUI
    {
        [Header("Buttons")]
        [SerializeField] private Button rateButton;
        [SerializeField] private Button laterButton;

        [Header("Stars")]
        [Tooltip("Thứ tự từ sao 1 → sao 5.")]
        [SerializeField] private List<Button> starButtons = new();
        [Tooltip("Image vàng của từng sao, cùng thứ tự với Star Buttons.")]
        [SerializeField] private List<GameObject> starFilledImages = new();
        [Tooltip("Số sao tối thiểu để hiện nút Rate (ẩn Later).")]
        [SerializeField, Min(1)] private int rateThreshold = 4;

        [Header("Star Bounce")]
        [SerializeField] private float starBounceScale = 1.25f;
        [SerializeField] private float starBounceDuration = 0.2f;
        [SerializeField] private float starBounceStagger = 0.05f;

        [Header("Store")]
        [Tooltip("App Store ID (chỉ phần số, vd 1234567890). Chỉ dùng cho iOS.")]
        [SerializeField] private string iosAppId;

        private Action _onClosed;
        private int _level;
        private int _stars;

        private Tween[] _starTweens;
        private Vector3[] _starBaseScales;

        private int StarCount => Mathf.Min(starButtons.Count, starFilledImages.Count);

        protected override void Awake()
        {
            base.Awake();
            rateButton.onClick.AddListener(OnClickRate);
            laterButton.onClick.AddListener(OnClickLater);

            _starTweens = new Tween[StarCount];
            _starBaseScales = new Vector3[StarCount];

            for (int i = 0; i < StarCount; i++)
            {
                var stars = i + 1;
                _starBaseScales[i] = starButtons[i].transform.localScale;
                starButtons[i].onClick.AddListener(() => OnClickStar(stars));
            }
        }

        public void Setup(int level, Action onClosed)
        {
            _level = level;
            _onClosed = onClosed;
        }

        public override void Show(Action callback = null)
        {
            SetStars(0, animate: false);
            base.Show(callback);
            LogEvent("rate_show");
        }

        // ─── Stars ───────────────────────────────────────────────────────────────

        private void OnClickStar(int stars)
        {
            if (!_canClick) return;

            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            SetStars(stars, animate: true);
        }

        /// <summary>
        /// Sao 1..stars vàng, phần còn lại xám. Tăng sao → các sao mới sáng lần lượt kèm nảy;
        /// giảm hoặc nhấn lại → chỉ sao cuối còn vàng nảy.
        /// </summary>
        private void SetStars(int stars, bool animate)
        {
            var previous = _stars;
            _stars = Mathf.Clamp(stars, 0, StarCount);

            KillStarTweens();

            for (int i = 0; i < StarCount; i++)
                starFilledImages[i].SetActive(i < _stars);

            RefreshButtons();

            if (!animate || _stars == 0) return;

            if (_stars > previous)
            {
                for (int i = previous; i < _stars; i++)
                {
                    starFilledImages[i].SetActive(false);
                    PlayStarBounce(i, (i - previous) * starBounceStagger);
                }
            }
            else
            {
                PlayStarBounce(_stars - 1, 0f);
            }
        }

        private void PlayStarBounce(int index, float delay)
        {
            var target = starButtons[index].transform;
            var baseScale = _starBaseScales[index];
            var halfDuration = starBounceDuration * 0.5f;

            _starTweens[index] = DOTween.Sequence()
                .AppendInterval(delay)
                .AppendCallback(() => starFilledImages[index].SetActive(true))
                .Append(target.DOScale(baseScale * starBounceScale, halfDuration).SetEase(Ease.OutQuad))
                .Append(target.DOScale(baseScale, halfDuration).SetEase(Ease.InQuad))
                .SetUpdate(true);
        }

        // Kill giữa chừng thì trả scale về gốc; trạng thái vàng/xám do SetStars set lại.
        private void KillStarTweens()
        {
            if (_starTweens == null) return;

            for (int i = 0; i < _starTweens.Length; i++)
            {
                _starTweens[i]?.Kill();
                _starTweens[i] = null;

                if (starButtons[i] != null)
                    starButtons[i].transform.localScale = _starBaseScales[i];
            }
        }

        private void RefreshButtons()
        {
            var canRate = _stars >= rateThreshold;
            rateButton.gameObject.SetActive(canRate);
            laterButton.gameObject.SetActive(!canRate);
        }

        // ─── Buttons ─────────────────────────────────────────────────────────────

        private void OnClickRate()
        {
            if (!_canClick) return;
            _canClick = false;

            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            LogEventWithStars("rate_click");
            DataManager.Instance?.MarkAppRated();
            OpenStorePage();
            Hide();
        }

        private void OnClickLater()
        {
            if (!_canClick) return;
            _canClick = false;

            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            LogEventWithStars("rate_later");
            Hide();
        }

        // Nút X (nếu prefab có) được tính như Later.
        protected override void OnClickExitButton()
        {
            if (!_canClick) return;
            LogEventWithStars("rate_later");
            base.OnClickExitButton();
        }

        public override void Hide(Action callback = null)
        {
            base.Hide(() =>
            {
                callback?.Invoke();
                _onClosed?.Invoke();
                _onClosed = null;
            });
        }

        private void OpenStorePage()
        {
#if UNITY_IOS
            if (string.IsNullOrEmpty(iosAppId))
            {
                Debug.LogWarning("[RatePopup] Chưa cấu hình iosAppId.");
                return;
            }

            Application.OpenURL($"itms-apps://itunes.apple.com/app/id{iosAppId}?action=write-review");
#else
            // Link https: máy có Play Store sẽ mở bằng app Play Store, không có thì mở trình duyệt.
            Application.OpenURL($"https://play.google.com/store/apps/details?id={Application.identifier}");
#endif
        }

        private void LogEvent(string eventName)
        {
            FirebaseAnalytics.LogEvent(eventName, new Parameter("level", _level));
        }

        private void LogEventWithStars(string eventName)
        {
            FirebaseAnalytics.LogEvent(eventName, new Parameter("level", _level), new Parameter("stars", _stars));
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            KillStarTweens();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            rateButton.onClick.RemoveListener(OnClickRate);
            laterButton.onClick.RemoveListener(OnClickLater);

            KillStarTweens();
            foreach (var star in starButtons)
            {
                if (star != null)
                    star.onClick.RemoveAllListeners();
            }
        }
    }
}
