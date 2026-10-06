using DG.Tweening;
using TMPro;
using UnityEngine;

namespace HeroTower.UI
{
    // Nhãn "Phase x/N" hiện lúc fade-in khi chuyển phase. Đặt trên canvas phía trên FadeUI, luôn active;
    // ẩn/hiện bằng alpha của CanvasGroup.
    public class PhaseLabelUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField, Min(0f)] private float holdDuration = 0.8f;
        [SerializeField, Min(0f)] private float fadeDuration = 0.2f;

        private Sequence _sequence;

        private void Awake() => SetHidden();

        private void OnDisable()
        {
            _sequence?.Kill();
            _sequence = null;
            SetHidden();
        }

        public void Show(int phaseNumber, int phaseCount)
        {
            if (group == null) return;

            _sequence?.Kill();
            if (label != null) label.SetText($"Phase {phaseNumber}/{phaseCount}");

            group.alpha = 0f;
            _sequence = DOTween.Sequence()
                .SetUpdate(true)
                .Append(group.DOFade(1f, fadeDuration))
                .AppendInterval(holdDuration)
                .Append(group.DOFade(0f, fadeDuration))
                .OnComplete(() => _sequence = null);
        }

        private void SetHidden()
        {
            if (group == null) return;

            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
        }
    }
}
