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
        [SerializeField] private SkeletonAnimation skeletonAnimation;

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

        private Skeleton _cachedSkeleton;
        private Bone _aimTargetBone;
        private Bone _aimOriginBone;
        private Bone _aimMuzzleBone;
        private bool _hasLoggedMissing;

        private bool _isAiming;
        private Vector3 _aimWorldPosition;

        public bool IsAiming => _isAiming;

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
        }

        /// <summary>
        /// Ngung aim va tra AimTarget ve setup pose. Bat buoc: animation khong key AimTarget nen Spine khong tu reset,
        /// clip co IK mix > 0 (VD mua ten) se van ngam vao vi tri cu neu khong reset.
        /// </summary>
        public void EndAim()
        {
            _isAiming = false;

            if (TryResolveBones())
                _aimTargetBone.SetToSetupPose();
        }

        private void HandleUpdateLocal(ISkeletonAnimation animated)
        {
            if (!_isAiming || !TryResolveBones()) return;

            var skeleton = _cachedSkeleton;
            var target = skeletonAnimation.transform.InverseTransformPoint(_aimWorldPosition);

            // Tinh trong khong gian "da chuan hoa huong": nhan x voi forwardSign, y voi verticalSign de huong nhin luon la +X.
            var forwardSign = (setupFacesRight ? 1f : -1f) * Mathf.Sign(skeleton.ScaleX);
            var verticalSign = Mathf.Sign(skeleton.ScaleY);

            // World transform cua bone la cua frame truoc (UpdateLocal chay truoc UpdateWorldTransform) - lech 1 frame chap nhan duoc.
            var originX = _aimOriginBone.WorldX;
            var originY = _aimOriginBone.WorldY;
            var toTarget = new Vector2((target.x - originX) * forwardSign, (target.y - originY) * verticalSign);

            var distance = toTarget.magnitude;
            if (distance < 0.0001f) return;

            var targetAngle = Mathf.Atan2(toTarget.y, toTarget.x);
            ResolveMuzzleOffset(forwardSign, verticalSign, out var muzzleAngle, out var muzzleLocal);

            // Goc xoay bone IK (theta) sao cho duong thang mui ten di qua target:
            // mui ten o vi tri R(theta)*muzzleLocal, huong theta + muzzleAngle
            // => sin(targetAngle - theta - muzzleAngle) = k / distance.
            var k = Mathf.Cos(muzzleAngle) * muzzleLocal.y - Mathf.Sin(muzzleAngle) * muzzleLocal.x;
            var ratio = k / distance;
            var theta = Mathf.Abs(ratio) < 0.99f
                ? targetAngle - muzzleAngle - Mathf.Asin(ratio)
                : targetAngle - muzzleAngle; // target qua gan: chi can mui ten song song huong toi target

            // Clamp theo huong mui ten thuc te.
            var arrowAngleDeg = Mathf.DeltaAngle(0f, (theta + muzzleAngle) * Mathf.Rad2Deg);
            arrowAngleDeg = Mathf.Clamp(arrowAngleDeg, -maxDownAngle, maxUpAngle);
            theta = arrowAngleDeg * Mathf.Deg2Rad - muzzleAngle;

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
            _aimTargetBone = null;
            _aimOriginBone = null;
            _aimMuzzleBone = null;

            var constraint = FindAimConstraint(skeleton, aimIkConstraintName);
            if (constraint != null && constraint.Bones.Count > 0)
            {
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
