using Firebase.Analytics;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class RatePopup : PopupUI
    {
        [Header("Buttons")]
        [SerializeField] private Button rateButton;
        [SerializeField] private Button laterButton;

        [Header("Store")]
        [Tooltip("App Store ID (chỉ phần số, vd 1234567890). Chỉ dùng cho iOS.")]
        [SerializeField] private string iosAppId;

        private Action _onClosed;
        private int _level;

        protected override void Awake()
        {
            base.Awake();
            rateButton.onClick.AddListener(OnClickRate);
            laterButton.onClick.AddListener(OnClickLater);
        }

        public void Setup(int level, Action onClosed)
        {
            _level = level;
            _onClosed = onClosed;
        }

        public override void Show(Action callback = null)
        {
            base.Show(callback);
            LogEvent("rate_show");
        }

        private void OnClickRate()
        {
            if (!_canClick) return;
            _canClick = false;

            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            LogEvent("rate_click");
            DataManager.Instance?.MarkAppRated();
            OpenStorePage();
            Hide();
        }

        private void OnClickLater()
        {
            if (!_canClick) return;
            _canClick = false;

            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            LogEvent("rate_later");
            Hide();
        }

        // Nút X (nếu prefab có) được tính như Later.
        protected override void OnClickExitButton()
        {
            if (!_canClick) return;
            LogEvent("rate_later");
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

        protected override void OnDestroy()
        {
            base.OnDestroy();
            rateButton.onClick.RemoveListener(OnClickRate);
            laterButton.onClick.RemoveListener(OnClickLater);
        }
    }
}
