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

        [Header("Point Blank")]
        [Tooltip("Khoảng cách (theo hướng nhìn) từ điểm thả tên tới target nhỏ hơn giá trị này = quá sát, " +
                 "bỏ qua đường bay và hit ngay (tránh mũi tên quay đầu bay ngược). 0 = chỉ khi target nằm sau điểm thả.")]
        [SerializeField, Min(0f)] private float pointBlankDistance = 0.3f;

        /// <summary>
        /// Gọi sau khi mũi tên đã đặt tại điểm thả. Hướng nhìn = từ gốc người bắn tới target (người bắn đã FaceTarget).
        /// </summary>
        public bool IsPointBlank(Vector3 shooterPosition, Vector3 targetPos)
        {
            var facing = targetPos.x - shooterPosition.x;
            if (Mathf.Abs(facing) < 0.0001f) return true;

            var forwardGap = (targetPos.x - transform.position.x) * Mathf.Sign(facing);
            return forwardGap < pointBlankDistance;
        }

        // ─── Public API ──────────────────────────────────────────────────────────
        [Button]
        public async UniTask FlyToAsync(
            Vector3 targetPos,
            ProjectileTrajectoryType type,
            float duration,
            CancellationToken ct,
            System.Action callback = null,
            bool ignoreTargetHeightOnStraightFlight = false,
            float lateralOffset = 0f,
            bool keepLateralOffsetParallel = false)
        {
            StopTween();

            gameObject.SetActive(true);
            ApplyParentFlipCompensation();

            if (lateralOffset != 0f)
            {
                var beforeOffset = transform.position;
                ApplyLateralOffset(lateralOffset);

                // Dich ca diem dich theo cung do lech -> cac mui trong loat bay song song, khong chum ve 1 diem.
                // Nhanh ignoreTargetHeight von da song song (bay theo goc tha) nen khong can.
                if (keepLateralOffsetParallel && !(type == ProjectileTrajectoryType.Straight && ignoreTargetHeightOnStraightFlight))
                    targetPos += transform.position - beforeOffset;
            }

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
                        await FlyStraightAsync(startPos, targetPos, durationFly, ct, ignoreTargetHeightOnStraightFlight);
                        break;
                    case ProjectileTrajectoryType.Arc:
                        await FlyArcAsync(startPos, targetPos, durationFly, ct);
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

        private async UniTask FlyStraightAsync(
            Vector3 startPos,
            Vector3 targetPos,
            float duration,
            CancellationToken ct,
            bool ignoreTargetHeight)
        {
            Vector3 endPos = targetPos;

            if (ignoreTargetHeight)
            {
                float releaseAngleDeg = transform.eulerAngles.z;
                float releaseAngleRad = releaseAngleDeg * Mathf.Deg2Rad;
                float cos = Mathf.Cos(releaseAngleRad);
                float dx = targetPos.x - startPos.x;

                const float MinCosThreshold = 0.05f;

                if (Mathf.Abs(cos) > MinCosThreshold)
                {
                    float totalDistance = dx / cos;
                    var direction = new Vector3(cos, Mathf.Sin(releaseAngleRad), 0f);
                    endPos = startPos + direction * totalDistance;
                }
            }
            else
            {
                float dx = targetPos.x - startPos.x;
                float dy = targetPos.y - startPos.y;
                float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
            }

            await DOVirtual.Float(0f, 1f, duration, t =>
            {
                transform.position = Vector3.Lerp(startPos, endPos, t);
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
        
        private void ApplyLateralOffset(float lateralOffset)
        {
            float releaseAngleRad = transform.eulerAngles.z * Mathf.Deg2Rad;
            Vector3 perpendicular = new Vector3(-Mathf.Sin(releaseAngleRad), Mathf.Cos(releaseAngleRad), 0f);
            transform.position += perpendicular * lateralOffset;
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