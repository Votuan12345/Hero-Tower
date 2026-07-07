using TMPro;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class OffscreenIndicatorItem : MonoBehaviour
    {
        [SerializeField] private RectTransform rectTransform;
        [SerializeField] private Image iconImage;
        [SerializeField] private TextMeshProUGUI powerText;
        [SerializeField, Range(0f, 1f)] private float blinkMinAlpha = 0.35f;
        [SerializeField, Min(0.05f)] private float blinkHalfDuration = 0.75f;

        private Tween _blinkTween;

        public RectTransform RectTransform
        {
            get
            {
                if (rectTransform == null)
                    rectTransform = transform as RectTransform;
                return rectTransform;
            }
        }

        private void Reset()
        {
            rectTransform = transform as RectTransform;
            iconImage = GetComponentInChildren<Image>(true);
            powerText = GetComponentInChildren<TextMeshProUGUI>(true);
        }

        private void OnDisable()
        {
            StopBlink();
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
                    StartBlink();
                else
                    StopBlink();
            }

            if (powerText != null)
                powerText.SetText(power > 0 ? power.ToString() : string.Empty);
        }

        public void SetAnchoredPosition(Vector2 position)
        {
            RectTransform.anchoredPosition = position;
        }

        private void StartBlink()
        {
            if (iconImage == null || (_blinkTween != null && _blinkTween.IsActive()))
                return;

            SetIconAlpha(1f);
            _blinkTween = iconImage
                .DOFade(blinkMinAlpha, blinkHalfDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true);
        }

        private void StopBlink()
        {
            _blinkTween?.Kill();
            _blinkTween = null;
            SetIconAlpha(1f);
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
