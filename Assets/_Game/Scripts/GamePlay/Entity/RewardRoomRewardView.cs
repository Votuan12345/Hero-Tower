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
        [SerializeField] private float moveUpDistance = 0.8f;
        [SerializeField] private float showDuration = 0.25f;
        [SerializeField] private float holdDuration = 0.25f;
        [SerializeField] private float hideDuration = 0.2f;

        private Vector3 _startLocalPosition;
        private Sequence _sequence;

        private void Awake()
        {
            _startLocalPosition = transform.localPosition;
            HideImmediate();

            var render = text.GetComponent<MeshRenderer>();

            if (render != null)
            {
                render.sortingLayerName = iconRenderer.sortingLayerName;
                render.sortingOrder = iconRenderer.sortingOrder + 1;
            }
        }

        public void Setup(Sprite icon, string label)
        {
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
