using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Player
{
    public class ArrowProjectile : MonoBehaviour
    {
        [SerializeField] private float flySpeed = 18f;
        [SerializeField] private bool compensateParentFlipX = true;

        [Header("Arc Settings")]
        [Tooltip("Độ cao đỉnh vòng cung (world units). 0 = bay thẳng như cũ.")]
        [SerializeField] private float arcHeight = 1.2f;
        [SerializeField] private Transform visualRoot;

        [Tooltip("Nếu khoảng cách tới mục tiêu <= giá trị này, mũi tên bay thẳng vào mục tiêu (không bo cong). Xa hơn thì bay theo vòng cung như bình thường.")]
        [SerializeField] private float straightFlightDistance = 3f;
        
        private Vector3 _defaultLocalScale;
        private Vector3 _visualDefaultLocalPos;
        private bool _hasSeparateVisualRoot;

        private void Awake()
        {
            _defaultLocalScale = transform.localScale;

            _hasSeparateVisualRoot = visualRoot != null && visualRoot != transform;
            if (visualRoot == null) visualRoot = transform;

            _visualDefaultLocalPos = visualRoot.localPosition;
        }

        // ─── Public API ──────────────────────────────────────────────────────────

        [Button]
        public async UniTask FlyToAsync(Vector3 targetPos, ProjectileTrajectoryType type, CancellationToken ct, System.Action callback = null)
        {
            gameObject.SetActive(true);
            ApplyParentFlipCompensation();

            if (_hasSeparateVisualRoot)
                visualRoot.localPosition = _visualDefaultLocalPos;

            Vector3 startPos = transform.position;
            float distance = Vector2.Distance(startPos, targetPos);
            float duration = distance / flySpeed;

            if (duration <= 0f)
            {
                gameObject.SetActive(false);
                return;
            }

            switch (type)
            {
                case ProjectileTrajectoryType.Straight:
                    await FlyStraightAsync(startPos, targetPos, duration, ct);
                    break;
                case ProjectileTrajectoryType.Arc:
                    await FlyArcAsync(startPos, targetPos, duration, ct);
                    break;
            }

            gameObject.SetActive(false);
            
            callback?.Invoke();
        }
        
        private async UniTask FlyStraightAsync(Vector3 startPos, Vector3 targetPos, float duration, CancellationToken ct)
        {
            // Facing angle is constant for a straight line, so set it once up front.
            float dx = targetPos.x - startPos.x;
            float dy = targetPos.y - startPos.y;
            float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            visualRoot.rotation = Quaternion.AngleAxis(angle, Vector3.forward);

            await DOVirtual.Float(0f, 1f, duration, t =>
                {
                    transform.position = Vector3.Lerp(startPos, targetPos, t);
                })
                .SetEase(Ease.Linear)
                .WithCancellation(ct);
        }

        private async UniTask FlyArcAsync(Vector3 startPos, Vector3 targetPos, float duration, CancellationToken ct)
        {
            await DOVirtual.Float(0f, 1f, duration, t =>
                {
                    transform.position = Vector3.Lerp(startPos, targetPos, t);

                    float height = arcHeight * Mathf.Sin(t * Mathf.PI);

                    if (_hasSeparateVisualRoot)
                    {
                        Vector3 localPos = _visualDefaultLocalPos;
                        localPos.y += height;
                        visualRoot.localPosition = localPos;
                    }
                    else
                    {
                        Vector3 pos = transform.position;
                        pos.y += height;
                        transform.position = pos;
                    }

                    float dx = targetPos.x - startPos.x;
                    float dy = (targetPos.y - startPos.y) + arcHeight * Mathf.PI * Mathf.Cos(t * Mathf.PI);
                    float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    visualRoot.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
                })
                .SetEase(Ease.Linear)
                .WithCancellation(ct);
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
        
        public float GetFlightDuration(Vector3 targetPos)
        {
            float distance = Vector2.Distance(transform.position, targetPos);
            return flySpeed > 0f ? distance / flySpeed : 0f;
        }
    }
}