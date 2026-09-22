using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class BlinkEffect : MonoBehaviour
    {
        public enum BlinkTargetType
        {
            UI,
            SpriteRenderer,
            TextMeshPro
        }

        [SerializeField] private BlinkTargetType targetType;

        [SerializeField] private Graphic uiTarget;
        [SerializeField] private SpriteRenderer spriteRendererTarget;
        [SerializeField] private TMP_Text textMeshProTarget;

        [SerializeField, Range(0f, 1f)]
        private float minAlpha = 0.35f;

        [SerializeField, Min(0.05f)]
        private float halfDuration = 0.75f;

        [SerializeField]
        private bool ignoreTimeScale = true;

        private Tween _blinkTween;

        private MaterialPropertyBlock _propertyBlock;

        private static readonly int ColorProperty = Shader.PropertyToID("_Color");

        private void OnEnable()
        {
            StartBlink();
        }

        private void OnDisable()
        {
            StopBlink();
        }

        private void StartBlink()
        {
            StopBlink();

            switch (targetType)
            {
                case BlinkTargetType.UI:
                    StartUIBlink();
                    break;

                case BlinkTargetType.SpriteRenderer:
                    StartSpriteBlink();
                    break;

                case BlinkTargetType.TextMeshPro:
                    StartTextMeshProBlink();
                    break;
            }
        }

        private void StopBlink()
        {
            _blinkTween?.Kill();
            _blinkTween = null;

            switch (targetType)
            {
                case BlinkTargetType.UI:
                    if (uiTarget != null)
                    {
                        var color = uiTarget.color;
                        color.a = 1f;
                        uiTarget.color = color;
                    }
                    break;

                case BlinkTargetType.SpriteRenderer:
                    if (spriteRendererTarget != null)
                        SetSpriteAlpha(1f);
                    break;

                case BlinkTargetType.TextMeshPro:
                    if (textMeshProTarget != null)
                        textMeshProTarget.alpha = 1f;
                    break;
            }
        }

        private void StartUIBlink()
        {
            if (uiTarget == null)
                return;

            var color = uiTarget.color;
            color.a = 1f;
            uiTarget.color = color;

            _blinkTween = DOTween
                .To(
                    () => uiTarget.color.a,
                    value =>
                    {
                        var c = uiTarget.color;
                        c.a = value;
                        uiTarget.color = c;
                    },
                    minAlpha,
                    halfDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(ignoreTimeScale);
        }

        private void StartSpriteBlink()
        {
            if (spriteRendererTarget == null)
                return;

            SetSpriteAlpha(1f);

            _blinkTween = DOTween
                .To(
                    GetSpriteAlpha,
                    SetSpriteAlpha,
                    minAlpha,
                    halfDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(ignoreTimeScale);
        }

        private void StartTextMeshProBlink()
        {
            if (textMeshProTarget == null)
                return;

            textMeshProTarget.alpha = 1f;

            _blinkTween = DOTween
                .To(
                    () => textMeshProTarget.alpha,
                    value => textMeshProTarget.alpha = value,
                    minAlpha,
                    halfDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(ignoreTimeScale);
        }

        private float GetSpriteAlpha()
        {
            if (spriteRendererTarget == null)
                return 1f;

            var color = spriteRendererTarget.color;
            return color.a;
        }

        private void SetSpriteAlpha(float alpha)
        {
            if (spriteRendererTarget == null)
                return;

            var color = spriteRendererTarget.color;
            color.a = alpha;
            spriteRendererTarget.color = color;
        }
    }
}