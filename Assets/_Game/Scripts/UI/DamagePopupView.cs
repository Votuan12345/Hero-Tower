using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace HeroTower.UI
{
    public class DamagePopupView : MonoBehaviour
    {
        [SerializeField] private TextMeshPro text;

        [Header("Motion")]
        [SerializeField] private float riseDistance = 1f;
        [SerializeField] private float duration = 1f;
        [SerializeField] private Ease moveEase = Ease.OutCubic;

        [Header("Fade")]
        [Tooltip("Ti le thoi gian (0-1) cua duration truoc khi bat dau fade. 0.3 = giu ro net 30% thoi gian dau roi moi mo dan.")]
        [SerializeField, Range(0f, 1f)] private float fadeStartRatio = 0.3f;

        [Header("Color")]
        [SerializeField] private Color damageColor = new(1f, 0.25f, 0.2f, 1f);

        private Sequence _sequence;
        private float _baseFontSize;

        public void Play(int amount, Vector3 worldPosition, Action onComplete, float sizeMultiplier = 1f) =>
            PlayText("-" + amount, damageColor, worldPosition, onComplete, sizeMultiplier);

        public void PlayText(string content, Color color, Vector3 worldPosition, Action onComplete, float sizeMultiplier = 1f)
        {
            _sequence?.Kill();

            transform.position = worldPosition;
            gameObject.SetActive(true);

            if (text != null)
            {
                // Popup lấy từ pool: luôn tính từ cỡ gốc của prefab để không phình dần.
                if (_baseFontSize <= 0f) _baseFontSize = text.fontSize;
                text.fontSize = _baseFontSize * sizeMultiplier;
                text.text = content;
                text.color = color;
            }

            var startPos = transform.position;
            var endPos = startPos + Vector3.up * riseDistance;

            _sequence = DOTween.Sequence()
                .Append(transform.DOMove(endPos, duration).SetEase(moveEase));

            if (text != null)
            {
                _sequence.Join(
                    text.DOFade(0f, duration * (1f - fadeStartRatio))
                        .SetDelay(duration * fadeStartRatio));
            }

            _sequence.OnComplete(() =>
            {
                gameObject.SetActive(false);
                onComplete?.Invoke();
            });
        }

        private void OnDisable()
        {
            _sequence?.Kill();
        }
    }
}