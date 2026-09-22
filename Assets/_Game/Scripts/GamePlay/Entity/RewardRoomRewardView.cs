using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace HeroTower.Entities
{
    public class RewardRoomRewardView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer iconRenderer;
        [SerializeField] private TextMeshPro text;
        [SerializeField] private GameObject glowObj;

        [SerializeField] private float moveUpDistance = 0.8f;
        [SerializeField] private float showDuration = 0.25f;
        [SerializeField] private float holdDuration = 0.25f;
        [SerializeField] private float hideDuration = 0.2f;

        private Vector3 _startLocalPosition;
        private Vector3 _iconDefaultLocalPosition;
        private Vector3 _iconDefaultLocalScale;
        private Vector3 _textDefaultLocalPosition;
        private Sequence _sequence;

        private void Awake()
        {
            _startLocalPosition = transform.localPosition;
            CacheDefaultLayout();
            HideImmediate();

            var render = text != null ? text.GetComponent<MeshRenderer>() : null;

            if (render != null && iconRenderer != null)
            {
                render.sortingLayerName = iconRenderer.sortingLayerName;
                render.sortingOrder = iconRenderer.sortingOrder + 1;
            }
        }

        public void Setup(Sprite icon, string label, RewardRoomRewardViewLayout layout = null)
        {
            ApplyLayout(layout);

            if (iconRenderer != null)
            {
                iconRenderer.sprite = icon;
                SetRendererAlpha(iconRenderer, 0f);
            }

            if (text != null)
            {
                text.SetText(label);
                SetTextAlpha(0f);
            }

            transform.localPosition = _startLocalPosition;
            gameObject.SetActive(true);
        }

        private void CacheDefaultLayout()
        {
            if (iconRenderer != null)
            {
                _iconDefaultLocalPosition = iconRenderer.transform.localPosition;
                _iconDefaultLocalScale = iconRenderer.transform.localScale;
            }

            if (text != null)
                _textDefaultLocalPosition = text.transform.localPosition;
        }

        private void ApplyLayout(RewardRoomRewardViewLayout layout)
        {
            if (iconRenderer != null)
            {
                iconRenderer.transform.localPosition = layout != null && layout.overrideIconLocalPosition
                    ? layout.iconLocalPosition
                    : _iconDefaultLocalPosition;

                iconRenderer.transform.localScale = layout != null && layout.overrideIconScale
                    ? layout.iconLocalScale
                    : _iconDefaultLocalScale;
            }

            if (text != null)
            {
                text.transform.localPosition = layout != null && layout.overrideLabelLocalPosition
                    ? layout.labelLocalPosition
                    : _textDefaultLocalPosition;
            }

            if (glowObj != null) glowObj.SetActive(layout.isGlow);
        }

        public async UniTask PlayAsync()
        {
            _sequence?.Kill();
            transform.localPosition = _startLocalPosition; 
            
            _sequence = DOTween.Sequence()
                .SetLink(gameObject)
                .Join(transform.DOLocalMoveY(_startLocalPosition.y + moveUpDistance, showDuration).SetEase(Ease.OutCubic))
                .Join(FadeTween(1f, showDuration))
                .AppendInterval(holdDuration)
                .Append(FadeTween(0f, hideDuration))
                .OnComplete(HideImmediate);

            await _sequence.AsyncWaitForCompletion();
        }

        public void HideImmediate()
        {
            _sequence?.Kill();
            transform.localPosition = _startLocalPosition;
            if (iconRenderer != null) SetRendererAlpha(iconRenderer, 0f);
            if (text != null) SetTextAlpha(0f);
            gameObject.SetActive(false);
        }

        private Tween FadeTween(float alpha, float duration)
        {
            var sequence = DOTween.Sequence();
            if (iconRenderer != null)
                sequence.Join(iconRenderer.DOFade(alpha, duration));
            if (text != null)
                sequence.Join(text.DOFade(alpha, duration));
            return sequence;
        }

        private static void SetRendererAlpha(SpriteRenderer renderer, float alpha)
        {
            var color = renderer.color;
            color.a = alpha;
            renderer.color = color;
        }

        private void SetTextAlpha(float alpha)
        {
            var color = text.color;
            color.a = alpha;
            text.color = color;
        }
    }
}
