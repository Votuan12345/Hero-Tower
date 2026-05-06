using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;

namespace Game.UI
{
    public class ScaleEffectButton : Button
    {
        [Header("Animation Settings")] 
        [SerializeField] private float scaleAmount = 1.2f;
        [SerializeField] private float scaleUpDuration = 0.15f;
        [SerializeField] private float scaleDownDuration = 0.12f;
        [SerializeField] private Ease scaleEase = Ease.OutBack;
        [SerializeField] private bool animateOnClick = true;

        private Vector3 _originalScale;
        private Tween _currentTween;

        protected override void Awake()
        {
            base.Awake();
            _originalScale = transform.localScale;
        }

        public override void OnPointerClick(PointerEventData eventData)
        {
            base.OnPointerClick(eventData);

            if (animateOnClick && interactable)
            {
                PlayClickAnimation();
            }
        }

        private void PlayClickAnimation()
        {
            _currentTween?.Kill();

            _currentTween = DOTween.Sequence()
                .SetTarget(this)
                .Append(
                    transform.DOScale(_originalScale * scaleAmount, scaleUpDuration)
                        .SetEase(scaleEase)
                )
                .Append(
                    transform.DOScale(_originalScale, scaleDownDuration)
                        .SetEase(Ease.OutQuad)
                );
        }

        protected override void OnDisable()
        {
            base.OnDisable();

            _currentTween?.Kill();
            transform.localScale = _originalScale;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();

            _currentTween?.Kill();
        }

        public void TriggerAnimation()
        {
            if (interactable)
            {
                PlayClickAnimation();
            }
        }

        public void UpdateOriginalScale()
        {
            _originalScale = transform.localScale;
        }
    }
}