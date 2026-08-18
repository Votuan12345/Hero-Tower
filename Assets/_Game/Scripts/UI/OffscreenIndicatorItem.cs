using DG.Tweening;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class OffscreenIndicatorItem : MonoBehaviour
    {
        [SerializeField] private RectTransform rectTransform;
        [SerializeField] private Image iconImage;
        [SerializeField] private TextMeshProUGUI powerText;
        [SerializeField] private IndicatorEffectMode effectMode = IndicatorEffectMode.Blink;
        [SerializeField] private Graphic tweenTarget;

        [SerializeField, ShowIf(nameof(effectMode), IndicatorEffectMode.Blink), Range(0f, 1f)]
        private float blinkMinAlpha = 0.35f;
        [SerializeField, ShowIf(nameof(effectMode), IndicatorEffectMode.Blink), Min(0.05f)]
        private float blinkHalfDuration = 0.75f;

        [SerializeField, ShowIf(nameof(effectMode), IndicatorEffectMode.Scale), Range(0.1f, 1f)]
        private float scaleMinMultiplier = 0.85f;
        [SerializeField, ShowIf(nameof(effectMode), IndicatorEffectMode.Scale), Min(0.05f)]
        private float scaleHalfDuration = 0.75f;

        private Tween _effectTween;
        private Vector3 _baseScale;
        private bool _hasCachedBaseScale;

        private Tween _blinkTween;
        public enum IndicatorEffectMode { Blink, Scale }

        public RectTransform RectTransform
        {
            get
            {
                if (rectTransform == null)
                    rectTransform = transform as RectTransform;
                return rectTransform;
            }
        }

        private void CacheBaseScaleIfNeeded()
        {
            if (_hasCachedBaseScale || tweenTarget == null) return;
            _baseScale = tweenTarget.rectTransform.localScale;
            _hasCachedBaseScale = true;
        }

        private void Reset()
        {
            rectTransform = transform as RectTransform;
            iconImage = GetComponentInChildren<Image>(true);
            powerText = GetComponentInChildren<TextMeshProUGUI>(true);
            tweenTarget = iconImage; 
        }

        private void OnDisable()
        {
            StopEffect();
        }

        public void Setup(Sprite icon, Sprite fallbackIcon, int power)
        {
            if (iconImage != null)
            {
                var nextSprite = icon != null ? icon : fallbackIcon;
                if (nextSprite != null)
                    iconImage.sprite = nextSprite;

                iconImage.enabled = iconImage.sprite != null;

                if (iconImage.enabled)
                    StartEffect();
                else
                    StopEffect();
            }

            if (powerText != null)
                powerText.SetText(power > 0 ? power.ToString() : string.Empty);
        }

        public void SetAnchoredPosition(Vector2 position)
        {
            RectTransform.anchoredPosition = position;
        }

        private void StartEffect()
        {
            if (tweenTarget == null || (_effectTween != null && _effectTween.IsActive()))
                return;

            switch (effectMode)
            {
                case IndicatorEffectMode.Blink:
                    SetTweenAlpha(1f);
                    _effectTween = tweenTarget
                        .DOFade(blinkMinAlpha, blinkHalfDuration)
                        .SetEase(Ease.InOutSine)
                        .SetLoops(-1, LoopType.Yoyo)
                        .SetUpdate(true);
                    break;

                case IndicatorEffectMode.Scale:
                    CacheBaseScaleIfNeeded();
                    tweenTarget.rectTransform.localScale = _baseScale;
                    _effectTween = tweenTarget.rectTransform
                        .DOScale(_baseScale * scaleMinMultiplier, scaleHalfDuration)
                        .SetEase(Ease.InOutSine)
                        .SetLoops(-1, LoopType.Yoyo)
                        .SetUpdate(true);
                    break;
            }
        }

        private void StopEffect()
        {
            _effectTween?.Kill();
            _effectTween = null;

            if (tweenTarget == null) return;

            SetTweenAlpha(1f);
            if (_hasCachedBaseScale)
                tweenTarget.rectTransform.localScale = _baseScale;
        }

        private void SetTweenAlpha(float alpha)
        {
            if (tweenTarget == null) return;
            var color = tweenTarget.color;
            color.a = alpha;
            tweenTarget.color = color;
        }

        private void SetIconAlpha(float alpha)
        {
            if (iconImage == null)
                return;

            var color = iconImage.color;
            color.a = alpha;
            iconImage.color = color;
        }
    }
}
