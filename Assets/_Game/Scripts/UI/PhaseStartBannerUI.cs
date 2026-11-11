using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Level;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class PhaseStartBannerUI : MonoBehaviour, IPhaseBannerPresenter
    {
        [Serializable]
        private struct PhaseDot
        {
            public RectTransform root;
            public GameObject onRoot;
        }

        [Tooltip("Object con chứa toàn bộ text/ảnh: bật khi chạy, tắt khi xong. Root giữ script luôn active.")]
        [SerializeField] private GameObject contentRoot;
        [Tooltip("Tuỳ chọn: gán thì fade in/out, bỏ trống thì bật/tắt ngay.")]
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private Image sliderImage;
        [Tooltip("Vùng đặt điểm: điểm i nằm ở (i+1)/N theo chiều ngang. Thường là RectTransform của sliderImage (hoặc nền thanh).")]
        [SerializeField] private RectTransform dotTrack;
        [SerializeField] private List<PhaseDot> dots = new();

        [Header("Text")]
        [SerializeField] private string phaseFormat = "Phase {0}/{1}";
        [SerializeField] private string finalPhaseText = "FINAL PHASE";

        [Header("Timing (unscaled)")]
        [SerializeField, Min(0f)] private float fadeInDuration = 0.15f;
        [SerializeField, Min(0f)] private float fillDuration = 0.3f;
        [SerializeField, Min(0f)] private float dotPunchDuration = 0.2f;
        [SerializeField, Min(0f)] private float holdDuration = 0.45f;
        [SerializeField, Min(0f)] private float fadeOutDuration = 0.15f;
        [SerializeField] private float dotPunchScale = 0.3f;

        private Sequence _sequence;

        public bool IsPlaying { get; private set; }

        private void Awake() => SetHidden();

        private void OnDisable()
        {
            KillSequence();
            SetHidden();
        }

        public async UniTask PlayAsync(int phaseIndex, int phaseCount, CancellationToken token)
        {
            if (contentRoot == null || phaseCount <= 1) return;

            KillSequence();
            Setup(phaseIndex, phaseCount);

            var fromValue = (float)phaseIndex / phaseCount;
            var toValue = (float)(phaseIndex + 1) / phaseCount;
            var currentDot = phaseIndex < dots.Count ? dots[phaseIndex] : default;

            if (sliderImage != null) sliderImage.fillAmount = fromValue;
            if (group != null) group.alpha = 0f;
            contentRoot.SetActive(true);
            IsPlaying = true;

            var sequence = DOTween.Sequence().SetUpdate(true);
            if (group != null)
                _=sequence.Append(group.DOFade(1f, fadeInDuration));

            if (sliderImage != null)
                _=sequence.Append(DOTween.To(() => sliderImage.fillAmount, v => sliderImage.fillAmount = v, toValue, fillDuration)
                    .SetEase(Ease.OutQuad));

            _=sequence.AppendCallback(() =>
            {
                if (currentDot.onRoot != null) currentDot.onRoot.SetActive(true);
            });

            if (currentDot.root != null && dotPunchDuration > 0f)
                _=sequence.Append(currentDot.root.DOPunchScale(Vector3.one * dotPunchScale, dotPunchDuration, 1, 0f));

            _=sequence.AppendInterval(holdDuration);
            if (group != null)
                _=sequence.Append(group.DOFade(0f, fadeOutDuration));
            _sequence = sequence;

            try
            {
                await sequence.ToUniTask(TweenCancelBehaviour.KillAndCancelAwait, token);
            }
            finally
            {
                if (_sequence == sequence) _sequence = null;
                SetHidden();
            }
        }

        private void Setup(int phaseIndex, int phaseCount)
        {
            var isFinal = phaseIndex >= phaseCount - 1;
            if (label != null)
                label.SetText(isFinal ? finalPhaseText : string.Format(phaseFormat, phaseIndex + 1, phaseCount));

            if (sliderImage != null)
            {
                sliderImage.type = Image.Type.Filled;
                sliderImage.fillMethod = Image.FillMethod.Horizontal;
                sliderImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            }

            for (int i = 0; i < dots.Count; i++)
            {
                var dot = dots[i];
                var used = i < phaseCount;

                if (dot.root == null) continue;

                dot.root.gameObject.SetActive(used);
                dot.root.localScale = Vector3.one;
                if (!used) continue;

                if (dotTrack != null && dot.root.parent == dotTrack)
                {
                    var x = (float)(i + 1) / phaseCount;
                    dot.root.anchorMin = new Vector2(x, dot.root.anchorMin.y);
                    dot.root.anchorMax = new Vector2(x, dot.root.anchorMax.y);
                    dot.root.anchoredPosition = new Vector2(0f, dot.root.anchoredPosition.y);
                }

                // Phase trước đã sáng; điểm phase hiện tại bật khi thanh fill chạy tới.
                if (dot.onRoot != null) dot.onRoot.SetActive(i < phaseIndex);
            }

        }

        private void KillSequence()
        {
            _sequence?.Kill();
            _sequence = null;
        }

        private void SetHidden()
        {
            IsPlaying = false;
            if (contentRoot != null) contentRoot.SetActive(false);
        }
    }
}
