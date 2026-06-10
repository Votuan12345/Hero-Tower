using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HeroTower.Entities
{
    public class SpriteSwapItemInteractVisual : MonoBehaviour, IItemInteractVisual
    {
        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite triggeredSprite;
        [SerializeField] private float holdDuration = 0.35f;

        private Sprite _initialSprite;

        private void Awake()
        {
            if (targetRenderer != null)
                _initialSprite = targetRenderer.sprite;
        }

        public void ResetInteractVisual()
        {
            if (targetRenderer == null) return;
            targetRenderer.sprite = idleSprite != null ? idleSprite : _initialSprite;
        }

        public async UniTask PlayInteractVisualAsync(CancellationToken ct)
        {
            if (targetRenderer != null && triggeredSprite != null)
                targetRenderer.sprite = triggeredSprite;

            if (holdDuration > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(holdDuration), cancellationToken: ct);
        }
    }
}
