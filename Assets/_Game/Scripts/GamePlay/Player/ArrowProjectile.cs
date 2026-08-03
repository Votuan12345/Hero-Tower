using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using System;
using System.Threading;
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
        
        // ─── Public API ──────────────────────────────────────────────────────────
        [Button]
        public async UniTask FlyToAsync(Vector3 targetPos, ProjectileTrajectoryType type, float duration, CancellationToken ct, System.Action callback = null)
        {
            StopTween();

            gameObject.SetActive(true);
            ApplyParentFlipCompensation();

            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;

            float durationFly = duration;
            
            if (durationFly <= 0f)
            {
                float distance = Vector2.Distance(startPos, targetPos);
                durationFly = distance / flySpeed;
            }

            if (durationFly <= 0f)
            {
                gameObject.SetActive(false);
                return;
            }

            try
            {
                switch (type)
                {
                    case ProjectileTrajectoryType.Straight:
                        await FlyStraightAsync(startPos, targetPos, duration, ct);
                        break;
                    case ProjectileTrajectoryType.Arc:
                        await FlyArcAsync(startPos, targetPos, duration, ct);
                        break;
                }

                if (!ct.IsCancellationRequested)
                    callback?.Invoke();
            }
            finally
            {
                gameObject.SetActive(false);
                transform.position = targetPos;
                transform.rotation = startRot;
            }
        }
        
        private async UniTask FlyStraightAsync(Vector3 startPos, Vector3 targetPos, float duration, CancellationToken ct)
        {
            // Facing angle is constant for a straight line, so set it once up front.
            float dx = targetPos.x - startPos.x;
            float dy = targetPos.y - startPos.y;
            float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);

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

                    Vector3 pos = transform.position;
                    pos.y += height;
                    transform.position = pos;

                    float dx = targetPos.x - startPos.x;
                    float dy = (targetPos.y - startPos.y) + arcHeight * Mathf.PI * Mathf.Cos(t * Mathf.PI);
                    float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
                })
                .SetEase(Ease.Linear)
                .WithCancellation(ct);
        }

        private void ApplyParentFlipCompensation()
        {
            var scale = transform.localScale;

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

        private void StopTween()
        {
            transform.DOKill();
        }

        private void OnDisable()
        {
            StopTween();
        }
    }
}