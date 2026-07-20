using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Player
{
    public class ArrowProjectile : MonoBehaviour
    {
        [SerializeField] private float flySpeed = 18f;
        [SerializeField] private bool compensateParentFlipX = true;

        private Vector3 _defaultLocalScale;

        private void Awake()
        {
            _defaultLocalScale = transform.localScale;
        }

        // ─── Public API ──────────────────────────────────────────────────────────
        
        [Button]
        public async UniTask FlyToAsync(Vector3 targetPos, CancellationToken ct)
        {
            gameObject.SetActive(true);
            ApplyParentFlipCompensation();
            
            var dir   = (targetPos - transform.position).normalized;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);

            float duration = Vector2.Distance(transform.position, targetPos) / flySpeed;

            await transform
                .DOMove(targetPos, duration)
                .SetEase(Ease.Linear)
                .WithCancellation(ct);

            gameObject.SetActive(false);
        }

        private void ApplyParentFlipCompensation()
        {
            var scale = _defaultLocalScale;

            if (compensateParentFlipX && IsParentFlippedX())
                scale.x = -scale.x;

            transform.localScale = scale;
        }

        private bool IsParentFlippedX()
        {
            return transform.parent != null && transform.parent.lossyScale.x < 0f;
        }
    }
}
