using DG.Tweening;
using HeroTower.Core;
using HeroTower.Events;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    // Nhận relic: icon hiện giữa màn hình rồi bay về tab Relic.
    public class RelicIconFlyView : MonoBehaviour
    {
        [SerializeField] private Image flyIcon;
        [SerializeField, Min(0f)] private float flyDuration = 0.6f;
        [SerializeField, Min(0f)] private float holdDuration = 0.25f;
        [SerializeField] private RelicTabButton target;

        private Sequence _sequence;
        private Vector3 _startPosition;
        private Vector3 _startScale;

        private void Awake()
        {
            if (flyIcon == null) return;

            _startPosition = flyIcon.rectTransform.position;
            _startScale = flyIcon.rectTransform.localScale;
            flyIcon.gameObject.SetActive(false);
        }

        private void OnEnable() => EventBus<RelicAcquiredEvent>.Subscribe(HandleRelicAcquired);

        private void OnDisable()
        {
            EventBus<RelicAcquiredEvent>.Unsubscribe(HandleRelicAcquired);
            KillSequence();
            if (flyIcon != null) flyIcon.gameObject.SetActive(false);
        }

        private void HandleRelicAcquired(RelicAcquiredEvent evt)
        {
            if (flyIcon == null || evt.Relic == null) return;

            KillSequence();

            var rect = flyIcon.rectTransform;
            flyIcon.sprite = evt.Relic.icon;
            rect.position = _startPosition;
            rect.localScale = _startScale;
            flyIcon.gameObject.SetActive(true);

            var targetPosition = target != null ? target.FlyTarget.position : _startPosition;

            _sequence = DOTween.Sequence()
                .SetUpdate(true)
                .AppendInterval(holdDuration)
                .Append(rect.DOMove(targetPosition, flyDuration).SetEase(Ease.InCubic))
                .Join(rect.DOScale(_startScale * 0.5f, flyDuration).SetEase(Ease.InCubic))
                .OnComplete(() =>
                {
                    flyIcon.gameObject.SetActive(false);
                    _sequence = null;
                });
        }

        private void KillSequence()
        {
            _sequence?.Kill();
            _sequence = null;
        }
    }
}
