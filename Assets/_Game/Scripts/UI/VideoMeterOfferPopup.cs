using System;
using Cysharp.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class VideoMeterOfferPopup : PopupUI
    {
        [Serializable]
        private class VideoMeterStepNode
        {
            public GameObject lockedObject;
            public GameObject currentObject;
            public GameObject completedObject;
            public TextMeshProUGUI numberText;
        }

        [Serializable]
        private class VideoMeterEndNode
        {
            public TextMeshProUGUI countdownText;
            public GameObject maxedBadge;
        }

        [Header("Meter Track")]
        [SerializeField] private Image meterFillImage;
        [SerializeField] private VideoMeterStepNode stepNode1;
        [SerializeField] private VideoMeterStepNode stepNode2;
        [SerializeField] private VideoMeterStepNode stepNode3;
        [SerializeField] private VideoMeterEndNode noAdsNode;

        [Header("Actions")]
        [SerializeField] private Button watchButton;

        private const int AdsPerBatch = 3;
        private const double MaxSeconds = 12 * 60;

        private Action _onClosed;
        private VideoMeterStepNode[] _stepNodes;
        private VideoMeterStepNode[] StepNodes => _stepNodes ??= new[] { stepNode1, stepNode2, stepNode3 };

        protected override void Awake()
        {
            base.Awake();
            watchButton.onClick.AddListener(OnClickWatch);
        }

        public void Setup(Action onClosed)
        {
            _onClosed = onClosed;
            RefreshMeterDisplay();
        }

        private void RefreshMeterDisplay()
        {
            var playerData = DataManager.Instance?.PlayerData;
            if (playerData == null) return;

            var watched = Mathf.Clamp(playerData.VideoMeterAdsWatchedTowardBatch, 0, AdsPerBatch);

            RefreshFillBar(watched);
            RefreshStepNodes(watched);
            RefreshNoAdsNode(playerData.VideoMeterSecondsRemaining);
        }

        private void RefreshFillBar(int watched)
        {
            if (meterFillImage == null) return;
            meterFillImage.fillAmount = (float)watched / AdsPerBatch;
        }

        private void RefreshStepNodes(int watched)
        {
            for (int i = 0; i < StepNodes.Length; i++)
            {
                var node = StepNodes[i];
                if (node == null) continue;

                var stepNumber = i + 1;
                var isCompleted = watched >= stepNumber;
                var isCurrent = !isCompleted && stepNumber == watched + 1;
                var isLocked = !isCompleted && !isCurrent;

                if (node.lockedObject != null) node.lockedObject.SetActive(isLocked);
                if (node.currentObject != null) node.currentObject.SetActive(isCurrent);
                if (node.completedObject != null) node.completedObject.SetActive(isCompleted);
                if (node.numberText != null) node.numberText.gameObject.SetActive(!isCompleted);
            }
        }

        private void RefreshNoAdsNode(double secondsRemaining)
        {
            if (noAdsNode == null) return;

            var isActive = secondsRemaining > 0;
            var isMaxed = secondsRemaining >= MaxSeconds;

            if (noAdsNode.maxedBadge != null) noAdsNode.maxedBadge.SetActive(isMaxed);

            if (noAdsNode.countdownText != null)
            {
                noAdsNode.countdownText.gameObject.SetActive(isActive);
                if (isActive) noAdsNode.countdownText.SetText(FormatTime(secondsRemaining));
            }
        }

        private static string FormatTime(double seconds)
        {
            var span = TimeSpan.FromSeconds(seconds);
            return ZString.Format("{0:00}:{1:00}", (int)span.TotalMinutes, span.Seconds);
        }

        private void OnClickWatch()
        {
            if (!_canClick) return;
            if (ManagerAds.ins == null) return;

            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxButton);

            ManagerAds.ins.ShowRewarded(success =>
            {
                if (!success) return;

                DataManager.Instance?.RegisterVideoMeterAdWatched();
                RefreshMeterDisplay();
            }, "VIDEO_METER_NO_ADS");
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

        protected override void OnDestroy()
        {
            base.OnDestroy();
            watchButton.onClick.RemoveListener(OnClickWatch);
        }
    }
}