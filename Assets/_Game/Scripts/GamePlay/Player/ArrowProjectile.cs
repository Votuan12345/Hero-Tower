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

        private float _tipSign = 1f;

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
            CacheTipSign(targetPos - startPos);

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
                FaceWorldDirection(targetPos - startPos);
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
                    FaceWorldDirection(new Vector3(dx, dy, 0f));
                })
                .SetEase(Ease.Linear)
                .WithCancellation(ct);
        }

        // scale.x của mũi tên luôn dương, bất kể cha (model) âm hay dương.
        private void ApplyParentFlipCompensation()
        {
            if (!compensateParentFlipX) return;

            var scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x);
            transform.localScale = scale;
        }
        
        // Lúc thả, hướng mũi tên đang đúng (đã chỉ về phía target) → ghi nhận đầu mũi tên là +X hay -X local,
        // vì art và scale âm của model khiến không thể giả định đầu mũi tên luôn là +X thế giới.
        private void CacheTipSign(Vector3 worldDirToTarget)
        {
            worldDirToTarget.z = 0f;
            var localPlusXInWorld = transform.TransformVector(Vector3.right);
            _tipSign = Vector3.Dot(localPlusXInWorld, worldDirToTarget) >= 0f ? 1f : -1f;
        }

        // Xoay trong không gian local của cha (đã tính scale âm của model) thay vì gán rotation thế giới,
        // tránh trường hợp góc nhảy 0° → 180° làm mũi tên bị lộn ngược.
        private void FaceWorldDirection(Vector3 worldDir)
        {
            worldDir.z = 0f;
            if (worldDir.sqrMagnitude < 0.000001f) return;

            var parent = transform.parent;
            var dir = parent != null ? parent.InverseTransformVector(worldDir) : worldDir;
            dir *= _tipSign * Mathf.Sign(transform.localScale.x);

            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            transform.localRotation = Quaternion.AngleAxis(angle, Vector3.forward);
        }

        private void ApplyLateralOffset(float lateralOffset)
        {
            float releaseAngleRad = transform.eulerAngles.z * Mathf.Deg2Rad;
            Vector3 perpendicular = new Vector3(-Mathf.Sin(releaseAngleRad), Mathf.Cos(releaseAngleRad), 0f);
            transform.position += perpendicular * lateralOffset;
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