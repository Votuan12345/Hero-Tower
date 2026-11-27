using Spine;
using Spine.Unity;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Dieu khien bone AimTarget cua 1 IK constraint (single-bone aim) theo 1 vi tri world.
    /// IK mix do animation key (setup = 0, clip attack key len 1) - component nay chi dat vi tri AimTarget.
    /// Goc aim duoc clamp quanh phuong ngang theo huong nhan vat dang quay mat; projectile khong phu thuoc goc nay.
    /// </summary>
    public class SpineAimController : MonoBehaviour
    {
        public enum AimMode
        {
            IkTarget,
            RotateBone
        }

        [SerializeField] private SkeletonAnimation skeletonAnimation;

        [Tooltip("IkTarget = dat bone AimTarget cua IK. RotateBone = xoay cong them 1 bone (vd. bone sung) de truc cua no huong ve target, anim van chay.")]
        [SerializeField] private AimMode aimMode = AimMode.IkTarget;

        [Tooltip("RotateBone: ten bone duoc xoay (truc X cua bone + muzzleAngleOffset = huong nong).")]
        [SerializeField] private string rotateBoneName;

        [Tooltip("Ten IK constraint aim (hoac ten bone target cua no) trong Spine. Target = bone AimTarget (phai la con truc tiep cua root), " +
                 "bone dau tien cua constraint = goc do goc aim.")]
        [SerializeField] private string aimIkConstraintName = "AimTarget";

        [Tooltip("Bone mui ten (bone ma idleArrow BoneFollower dang follow). Co gia tri = ngam sao cho duong thang mui ten " +
                 "di qua target; de trong = ngam theo truc X cua bone IK (goc).")]
        [SerializeField] private string aimMuzzleBoneName;

        [Tooltip("Do lech (do) giua huong mui ten nhin thay va truc X cua bone mui ten. Duong = xoay len.")]
        [SerializeField] private float muzzleAngleOffset;

        [Tooltip("Setup pose cua skeleton quay mat sang phai? (hero/demon_lv4 hien tai quay trai = false)")]
        [SerializeField] private bool setupFacesRight;

        [Tooltip("Gioi han goc cua huong mui ten so voi phuong ngang.")]
        [SerializeField, Range(0f, 89f)] private float maxUpAngle = 55f;
        [SerializeField, Range(0f, 89f)] private float maxDownAngle = 50f;

        [Header("Gizmo (chon object de xem)")]
        [SerializeField] private bool drawAngleGizmos = true;
        [SerializeField, Min(1f)] private float gizmoAngleStep = 15f;
        [SerializeField, Min(0.1f)] private float gizmoLength = 3f;
        [Tooltip("Ve them 1 tia mau vang tai goc nay (VD de so voi fixedAimAngle cua step).")]
        [SerializeField, Range(-89f, 89f)] private float gizmoPreviewAngle = 55f;

        private const float FixedAimDistance = 10f;

        private Skeleton _cachedSkeleton;
        private IkConstraint _aimConstraint;
        private Bone _aimTargetBone;
        private Bone _aimOriginBone;
        private Bone _aimMuzzleBone;
        private bool _hasLoggedMissing;

        private Skeleton _rotateSkeleton;
        private Bone _rotateBone;
        private float _rotateDelta;
        private float _lastAppliedRotation;
        private bool _hasAppliedRotation;
        private bool _isHeld;

        private bool _isAiming;
        private bool _isSuppressed;
        private bool _isFixedAngle;
        private float _fixedAngleDeg;
        private Vector3 _aimWorldPosition;

        public bool IsAiming => _isAiming;
        public float MaxUpAngle => maxUpAngle;
        public float MaxDownAngle => maxDownAngle;

        private void Reset()
        {
            skeletonAnimation = GetComponentInChildren<SkeletonAnimation>();
        }

        private void OnEnable()
        {
            if (skeletonAnimation != null)
                skeletonAnimation.UpdateLocal += HandleUpdateLocal;
        }

        private void OnDisable()
        {
            if (skeletonAnimation != null)
                skeletonAnimation.UpdateLocal -= HandleUpdateLocal;

            EndAim();
        }

        public void BeginAim(Vector3 worldAimPosition)
        {
            _aimWorldPosition = worldAimPosition;
            _isAiming = true;
            _isFixedAngle = false;
            _isSuppressed = false;
            _isHeld = false;
        }

        /// <summary>RotateBone: giu nguyen goc da tinh (vd. luc nha dan) de doan anim sau (giat sung) chay tuong doi theo goc do.</summary>
        public void HoldAim()
        {
            if (_isAiming) _isHeld = true;
        }

        /// <summary>
        /// Aim co dinh: mui ten huong theo angleDeg so voi phuong ngang (duong = ngang len), khong phu thuoc target
        /// va khong bi clamp boi maxUp/maxDown (VD mua ten).
        /// </summary>
        public void BeginFixedAngleAim(float angleDeg)
        {
            _fixedAngleDeg = Mathf.Clamp(angleDeg, -89f, 89f);
            _isAiming = true;
            _isFixedAngle = true;
            _isSuppressed = false;
        }

        /// <summary>
        /// Tat han IK aim: moi frame ep mix = 0 (ghi de key mix cua clip) -> pose dung animation goc.
        /// Dung cho step khong aim (VD mua ten). Goi EndAim() de tra quyen mix lai cho animation.
        /// </summary>
        public void SuppressAim()
        {
            EndAim();
            _isSuppressed = true;
        }

        /// <summary>
        /// Ve mac dinh: khong aim, khong ep mix, AimTarget ve setup pose. Bat buoc reset: animation khong key AimTarget
        /// nen Spine khong tu reset, clip co IK mix > 0 se van ngam vao vi tri cu.
        /// </summary>
        public void EndAim()
        {
            _isAiming = false;
            _isFixedAngle = false;
            _isSuppressed = false;
            _isHeld = false;

            if (aimMode == AimMode.RotateBone)
            {
                RemoveStaleRotation();
                return;
            }

            if (TryResolveBones())
                _aimTargetBone.SetToSetupPose();
        }

        private void HandleUpdateLocal(ISkeletonAnimation animated)
        {
            if (aimMode == AimMode.RotateBone)
            {
                UpdateRotateBone();
                return;
            }

            if (_isSuppressed)
            {
                // Chay sau khi animation da apply mix, truoc khi IK tinh -> ghi de duoc key cua clip.
                if (TryResolveBones())
                    _aimConstraint.Mix = 0f;
                return;
            }

            if (!_isAiming || !TryResolveBones()) return;

            var skeleton = _cachedSkeleton;

            // Tinh trong khong gian "da chuan hoa huong": nhan x voi forwardSign, y voi verticalSign de huong nhin luon la +X.
            var forwardSign = (setupFacesRight ? 1f : -1f) * Mathf.Sign(skeleton.ScaleX);
            var verticalSign = Mathf.Sign(skeleton.ScaleY);

            // World transform cua bone la cua frame truoc (UpdateLocal chay truoc UpdateWorldTransform) - lech 1 frame chap nhan duoc.
            var originX = _aimOriginBone.WorldX;
            var originY = _aimOriginBone.WorldY;
            ResolveMuzzleOffset(forwardSign, verticalSign, out var muzzleAngle, out var muzzleLocal);

            float theta;
            float distance;

            if (_isFixedAngle)
            {
                // IK 1 bone chi can huong, khoang cach bat ky > 0.
                distance = FixedAimDistance;
                theta = _fixedAngleDeg * Mathf.Deg2Rad - muzzleAngle;
            }
            else
            {
                var target = skeletonAnimation.transform.InverseTransformPoint(_aimWorldPosition);
                var toTarget = new Vector2((target.x - originX) * forwardSign, (target.y - originY) * verticalSign);

                distance = toTarget.magnitude;
                if (distance < 0.0001f) return;

                var targetAngle = Mathf.Atan2(toTarget.y, toTarget.x);

                // Goc xoay bone IK (theta) sao cho duong thang mui ten di qua target:
                // mui ten o vi tri R(theta)*muzzleLocal, huong theta + muzzleAngle
                // => sin(targetAngle - theta - muzzleAngle) = k / distance.
                var k = Mathf.Cos(muzzleAngle) * muzzleLocal.y - Mathf.Sin(muzzleAngle) * muzzleLocal.x;
                var ratio = k / distance;
                theta = Mathf.Abs(ratio) < 0.99f
                    ? targetAngle - muzzleAngle - Mathf.Asin(ratio)
                    : targetAngle - muzzleAngle; // target qua gan: chi can mui ten song song huong toi target

                // Clamp theo huong mui ten thuc te.
                var arrowAngleDeg = Mathf.DeltaAngle(0f, (theta + muzzleAngle) * Mathf.Rad2Deg);
                arrowAngleDeg = Mathf.Clamp(arrowAngleDeg, -maxDownAngle, maxUpAngle);
                theta = arrowAngleDeg * Mathf.Deg2Rad - muzzleAngle;
            }

            var aimX = originX + Mathf.Cos(theta) * distance * forwardSign;
            var aimY = originY + Mathf.Sin(theta) * distance * verticalSign;

            var parent = _aimTargetBone.Parent;
            if (parent != null)
            {
                parent.WorldToLocal(aimX, aimY, out var localX, out var localY);
                _aimTargetBone.X = localX;
                _aimTargetBone.Y = localY;
            }
            else
            {
                _aimTargetBone.X = aimX;
                _aimTargetBone.Y = aimY;
            }
        }

        // Chay sau khi anim apply, truoc UpdateWorldTransform. Neu anim khong key rotation cua bone o frame nay thi
        // gia tri cu (da cong delta) van con → tru delta cu truoc, tranh cong don moi frame.
        private void UpdateRotateBone()
        {
            if (!TryResolveRotateBone()) return;

            RemoveStaleRotation();
            if (!_isAiming) return;

            if (!_isHeld)
                _rotateDelta = ComputeRotateDelta(_rotateBone);

            _rotateBone.Rotation += _rotateDelta;
            _lastAppliedRotation = _rotateBone.Rotation;
            _hasAppliedRotation = true;
        }

        private void RemoveStaleRotation()
        {
            if (_hasAppliedRotation && _rotateBone != null && Mathf.Approximately(_rotateBone.Rotation, _lastAppliedRotation))
                _rotateBone.Rotation -= _rotateDelta;

            _hasAppliedRotation = false;
        }

        private float ComputeRotateDelta(Bone bone)
        {
            var parent = bone.Parent;
            if (parent == null) return 0f;

            var skeleton = _rotateSkeleton;
            var forwardSign = (setupFacesRight ? 1f : -1f) * Mathf.Sign(skeleton.ScaleX);
            var verticalSign = Mathf.Sign(skeleton.ScaleY);

            // Bone world (vi tri, ma tran parent) la cua frame truoc - lech 1 frame chap nhan duoc.
            var target = skeletonAnimation.transform.InverseTransformPoint(_aimWorldPosition);
            var toTargetX = (target.x - bone.WorldX) * forwardSign;
            var toTargetY = (target.y - bone.WorldY) * verticalSign;
            if (toTargetX * toTargetX + toTargetY * toTargetY < 0.0001f) return 0f;

            var targetNorm = Mathf.Atan2(toTargetY, toTargetX) * Mathf.Rad2Deg;
            var desiredNorm = Mathf.Clamp(Mathf.DeltaAngle(0f, targetNorm), -maxDownAngle, maxUpAngle);

            var animWorld = LocalToWorldAngle(parent, bone.Rotation);
            var animNorm = ToNormalizedAngle(animWorld, forwardSign, verticalSign);
            var deltaNorm = Mathf.DeltaAngle(animNorm + muzzleAngleOffset, desiredNorm);

            var desiredWorld = ToNormalizedAngle(animNorm + deltaNorm, forwardSign, verticalSign);
            var desiredLocal = WorldToLocalAngle(parent, desiredWorld);
            return Mathf.DeltaAngle(bone.Rotation, desiredLocal);
        }

        // Doi goc giua he world skeleton va he "da chuan hoa huong" (lat x theo forwardSign, y theo verticalSign) - phep doi xung nen 2 chieu nhu nhau.
        private static float ToNormalizedAngle(float angleDeg, float forwardSign, float verticalSign)
        {
            var rad = angleDeg * Mathf.Deg2Rad;
            return Mathf.Atan2(Mathf.Sin(rad) * verticalSign, Mathf.Cos(rad) * forwardSign) * Mathf.Rad2Deg;
        }

        private static float LocalToWorldAngle(Bone parent, float localDeg)
        {
            var rad = localDeg * Mathf.Deg2Rad;
            var x = Mathf.Cos(rad);
            var y = Mathf.Sin(rad);
            return Mathf.Atan2(parent.C * x + parent.D * y, parent.A * x + parent.B * y) * Mathf.Rad2Deg;
        }

        private static float WorldToLocalAngle(Bone parent, float worldDeg)
        {
            var rad = worldDeg * Mathf.Deg2Rad;
            var x = Mathf.Cos(rad);
            var y = Mathf.Sin(rad);
            var det = parent.A * parent.D - parent.B * parent.C;
            if (Mathf.Abs(det) < 0.0001f) return worldDeg;
            var localX = (parent.D * x - parent.B * y) / det;
            var localY = (-parent.C * x + parent.A * y) / det;
            return Mathf.Atan2(localY, localX) * Mathf.Rad2Deg;
        }

        private bool TryResolveRotateBone()
        {
            var skeleton = skeletonAnimation != null ? skeletonAnimation.Skeleton : null;
            if (skeleton == null) return false;
            if (skeleton == _rotateSkeleton) return _rotateBone != null;

            _rotateSkeleton = skeleton;
            _rotateBone = string.IsNullOrEmpty(rotateBoneName) ? null : skeleton.FindBone(rotateBoneName);
            _hasAppliedRotation = false;

            if (_rotateBone == null && !_hasLoggedMissing)
            {
                _hasLoggedMissing = true;
                Debug.LogWarning($"[SpineAimController] '{name}': khong tim thay bone '{rotateBoneName}' - bo qua aim.", this);
            }

            return _rotateBone != null;
        }

        /// <summary>
        /// Huong va vi tri cua mui ten so voi bone IK (trong he truc cua bone IK, khong gian da chuan hoa huong).
        /// La gia tri tuong doi nen khong phu thuoc IK dang xoay bao nhieu. Khong co muzzle = (0, 0).
        /// </summary>
        private void ResolveMuzzleOffset(float forwardSign, float verticalSign, out float muzzleAngle, out Vector2 muzzleLocal)
        {
            muzzleAngle = 0f;
            muzzleLocal = Vector2.zero;
            if (_aimMuzzleBone == null) return;

            var originAngle = Mathf.Atan2(_aimOriginBone.C * verticalSign, _aimOriginBone.A * forwardSign);
            var muzzleWorldAngle = Mathf.Atan2(_aimMuzzleBone.C * verticalSign, _aimMuzzleBone.A * forwardSign);

            muzzleAngle = Mathf.DeltaAngle(0f,
                (muzzleWorldAngle - originAngle) * Mathf.Rad2Deg + muzzleAngleOffset) * Mathf.Deg2Rad;

            var offset = new Vector2(
                (_aimMuzzleBone.WorldX - _aimOriginBone.WorldX) * forwardSign,
                (_aimMuzzleBone.WorldY - _aimOriginBone.WorldY) * verticalSign);

            var cos = Mathf.Cos(-originAngle);
            var sin = Mathf.Sin(-originAngle);
            muzzleLocal = new Vector2(cos * offset.x - sin * offset.y, sin * offset.x + cos * offset.y);
        }

#if UNITY_EDITOR
        /// <summary>
        /// Ve tia huong mui ten theo cac goc chan (cung he quy chieu voi clamp/fixedAimAngle), goc tai muzzle bone
        /// (khong co thi bone IK). 0 do = trang, gioi han maxUp/maxDown = do, gizmoPreviewAngle = vang.
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            if (!drawAngleGizmos || skeletonAnimation == null || !TryResolveBones()) return;

            var skeleton = _cachedSkeleton;
            var bone = _aimMuzzleBone ?? _aimOriginBone;
            var skeletonTransform = skeletonAnimation.transform;
            var origin = skeletonTransform.TransformPoint(bone.WorldX, bone.WorldY, 0f);

            var forwardSign = (setupFacesRight ? 1f : -1f) * Mathf.Sign(skeleton.ScaleX);
            var verticalSign = Mathf.Sign(skeleton.ScaleY);

            void DrawRay(float angleDeg, Color color, float lengthScale)
            {
                var rad = angleDeg * Mathf.Deg2Rad;
                var local = new Vector3(Mathf.Cos(rad) * forwardSign, Mathf.Sin(rad) * verticalSign, 0f);
                var dir = skeletonTransform.TransformVector(local).normalized;
                var end = origin + dir * gizmoLength * lengthScale;

                Gizmos.color = color;
                Gizmos.DrawLine(origin, end);
                UnityEditor.Handles.color = color;
                UnityEditor.Handles.Label(end, $"{angleDeg:0}°");
            }

            var start = Mathf.Ceil(-maxDownAngle / gizmoAngleStep) * gizmoAngleStep;
            for (var angle = start; angle <= maxUpAngle; angle += gizmoAngleStep)
                DrawRay(angle, Mathf.Approximately(angle, 0f) ? Color.white : new Color(1f, 1f, 1f, 0.35f), 0.85f);

            DrawRay(maxUpAngle, Color.red, 1f);
            DrawRay(-maxDownAngle, Color.red, 1f);
            DrawRay(gizmoPreviewAngle, Color.yellow, 1.1f);
        }
#endif

        /// <summary>Tim theo ten constraint, khong co thi tim constraint co bone target trung ten (rig dat ten constraint khong thong nhat).</summary>
        private static IkConstraint FindAimConstraint(Skeleton skeleton, string name)
        {
            var constraint = skeleton.FindIkConstraint(name);
            if (constraint != null) return constraint;

            var constraints = skeleton.IkConstraints;
            for (var i = 0; i < constraints.Count; i++)
            {
                var item = constraints.Items[i];
                if (item.Target != null && item.Target.Data.Name == name)
                    return item;
            }

            return null;
        }

        private bool TryResolveBones()
        {
            var skeleton = skeletonAnimation != null ? skeletonAnimation.Skeleton : null;
            if (skeleton == null) return false;

            if (skeleton == _cachedSkeleton)
                return _aimTargetBone != null && _aimOriginBone != null;

            _cachedSkeleton = skeleton;
            _aimConstraint = null;
            _aimTargetBone = null;
            _aimOriginBone = null;
            _aimMuzzleBone = null;

            var constraint = FindAimConstraint(skeleton, aimIkConstraintName);
            if (constraint != null && constraint.Bones.Count > 0)
            {
                _aimConstraint = constraint;
                _aimTargetBone = constraint.Target;
                _aimOriginBone = constraint.Bones.Items[0];
            }

            if (!string.IsNullOrEmpty(aimMuzzleBoneName))
            {
                _aimMuzzleBone = skeleton.FindBone(aimMuzzleBoneName);
                if (_aimMuzzleBone == null)
                    Debug.LogWarning($"[SpineAimController] '{name}': khong tim thay muzzle bone '{aimMuzzleBoneName}' - ngam theo bone IK.", this);
            }

            if (_aimTargetBone == null || _aimOriginBone == null)
            {
                if (!_hasLoggedMissing)
                {
                    _hasLoggedMissing = true;
                    Debug.LogWarning($"[SpineAimController] '{name}': khong tim thay IK constraint '{aimIkConstraintName}' - bo qua aim.", this);
                }

                return false;
            }

            return true;
        }
    }
}
