using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Game.Core;
using HeroTower.Entities;
using HeroTower.Shared;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Player
{
    // Chạy sau BoneFollower để đọc tư thế idle arrow của frame hiện tại.
    [DefaultExecutionOrder(100)]
    public class PlayerSpineAnimator : MonoBehaviour
    {
        [SerializeField] private SkeletonAnimation skeletonAnimation;
        [SerializeField] private Transform modelMotionRoot;
        [SerializeField] private List<Renderer> renderers = new();

        [Header("Arrow")] [SerializeField] private GameObject idleArrow;
        [SerializeField] private GameObject moveArrow;
        [Tooltip("Điểm phóng mũi tên bay (tay kéo dây). Trống = vị trí idle arrow; anim cung tự cho bone arrow bay ra nên lúc thả idle arrow đã ở xa.")]
        [SerializeField] private Transform arrowLaunchPoint;
        [Tooltip("Bật = đạn luôn phóng từ arrowLaunchPoint (vị trí + hướng), bỏ qua tư thế mũi tên chờ. Dùng cho súng: đạn ra từ đầu nòng.")]
        [SerializeField] private bool alwaysLaunchFromLaunchPoint;
        [SerializeField, Range(0f, 1f)] private float arrowReleaseFraction = 0.75f;
        [Tooltip("Event Spine thả đạn của hero này (vd. súng Chrono Knight: stard_gun).")]
        [SerializeField] private string releaseEventName = "arrow_release";
        [SerializeField] private SpineAimController aimController;
        [SerializeField] private string arrowBoneName = "arrow";
        [Tooltip("Tốc độ bone arrow (đơn vị trong file Spine/giây) vượt ngưỡng này = anim đang cho mũi tên bay đi: ẩn idle arrow, giữ tư thế lắp tên cuối để phóng mũi tên bay.")]
        [SerializeField, Min(0f)] private float arrowBoneFlyingSpeed = 10000f;
        [Tooltip("Bone arrow cách tư thế trước lúc bay dưới khoảng này (đơn vị trong file Spine) = đã về dây.")]
        [SerializeField, Min(0f)] private float arrowBoneNockedRadius = 300f;

        [Header("Princess")]
        [Tooltip("Thời điểm (giây) trong anim unshackle bắt đầu cho dây công chúa rơi (rope_untie).")]
        [SerializeField, Min(0f)] private float unshackleRopeReleaseTime = 0.85f;

        [Header("Teleport VFX")] [SerializeField, Min(0f)]
        private float teleportOutDuration = 0.15f;

        [SerializeField, Min(0f)] private float teleportInDuration = 0.18f;

        private const string AnimIdle = "idle";
        private const string AnimMove = "move";
        private const string AnimUnshackle = "unshackle";
        private const string AnimHurt = "hurt";
        private const string AnimDie = "die";
        private const string AnimDanceWin = "dance_win";
        private const string AnimDanceReward = "dance_reward";
        private HeroTower.Hero.HeroLocomotionTable _locomotion;
        private string _baseIdle = AnimIdle;
        private string _baseMove = AnimMove;
        private string _idleOverride;
        private string _moveResumeAnimation;
        private string _activeResumeAnimation;
        private readonly HashSet<string> _missingAnimLogged = new();
        private Tween _activeMotionTween;
        private TrackEntry _pausedMotionTrack;
        private float _pausedMotionTrackTimeScale = 1f;
        private readonly SpineHitFlashState _hitFlashState = new();
        private Tween _teleportScaleTween;
        private Tween _motionFadeTween;
        private float _motionFadeInDuration;

        private Vector3 _teleportScale;

        private HeroTower.Hero.HeroLocomotionEntry _flight;
        private readonly HeroTower.Hero.IdleVariantScheduler _idleVariant = new(UnityEngine.Random.Range);
        private Tween _liftTween;
        private bool _airborne;
        private bool _landing;
        private UniTaskCompletionSource _landingTcs;
        private float _lift;
        private float _liftBaseLocalY = float.NaN;
        private readonly WeaponMountState _mountState = new();
        private Vector3? _attackTarget;
        private IReadOnlyList<Vector3> _attackPath;
        private float _attackStopDistance;
        private List<Vector3> _dashLocalPath;

        // Vật cưỡi (WeaponMountView) nghe 2 sự kiện này; gameplay không biết hình vật cưỡi.
        public event Action<bool> MountChanged;
        public event Action<bool> AirborneChanged;
        public bool IsMounted => _mountState.Mounted;

        private GameObject _currentIdleArrowInstance;
        private bool _hasNockedArrowPose;
        private Vector3 _nockedArrowPosition;
        private Quaternion _nockedArrowRotation;
        private Bone _arrowBone;
        private Skeleton _arrowBoneSkeleton;
        private Vector2 _lastArrowBoneLocal;
        private bool _hasLastArrowBoneLocal;
        private bool _arrowBoneFlying;
        private Vector2 _arrowBoneFlyStartLocal;
        private bool _arrowBoneMixing;
        private bool _reshowIdleArrowWhenNocked;
        private bool _idleArrowVisualPending;
        private ArrowIconTranform _reshowIdleArrowTransform;
        private string _weaponReleaseEvent;
        private BowLaunchOrigin _weaponLaunchOrigin;
        private Transform _shooterRoot;

        // Goc nguoi ban = root Player (Model co the bi dich khi step co motion).
        private Vector3 ShooterPosition
        {
            get
            {
                if (_shooterRoot == null)
                {
                    var controller = GetComponentInParent<PlayerController>();
                    _shooterRoot = controller != null ? controller.transform : transform;
                }

                return _shooterRoot.position;
            }
        }
        private readonly Dictionary<ArrowProjectile, ObjectPool<ArrowProjectile>> _flyArrowPoolsByPrefab = new();

#if UNITY_EDITOR
        public event Action<WeaponAttackStep, int> DebugStepStarted;
        public event Action<WeaponAttackStep, int> DebugStepEnded;
#endif

        public static string GetDefaultAttackAnim(WeaponType weapon, bool isA) => weapon switch
        {
            WeaponType.Unarmed => isA ? "unarmed-attacks_kick" : "unarmed-attacks_punch",
            WeaponType.Sword => isA ? "sword_attacks_1" : "sword_attacks_2",
            WeaponType.Bow => isA ? "bow-attacks_1" : "bow-attacks_2",
            _ => "unarmed-attacks_kick"
        };


        public bool TryGetAimAngleLimits(out float maxUp, out float maxDown)
        {
            maxUp = aimController != null ? aimController.MaxUpAngle : 89f;
            maxDown = aimController != null ? aimController.MaxDownAngle : 89f;
            return aimController != null;
        }

        public string ReleaseEventName => !string.IsNullOrEmpty(_weaponReleaseEvent) ? _weaponReleaseEvent
            : string.IsNullOrEmpty(releaseEventName) ? "arrow_release" : releaseEventName;

        private bool LaunchFromLaunchPoint => _weaponLaunchOrigin switch
        {
            BowLaunchOrigin.LaunchPoint => true,
            BowLaunchOrigin.NockedArrow => false,
            _ => alwaysLaunchFromLaunchPoint
        };

        private string CurrentIdleAnim =>!string.IsNullOrEmpty(_idleOverride) ? _idleOverride : _baseIdle;

        public void PlayIdle()
        {
            if (_airborne)
            {
                BeginLanding();
                return;
            }

            SpineAnimationUtility.TryPlayLoop(
                skeletonAnimation,
                CurrentIdleAnim);
        }

        public bool IsAirborne => _airborne;

        // Thân hero cao hơn tư thế đứng bao nhiêu (world unit): anim bay tự nâng flyAnimLift, cộng offset _lift.
        public float VisualLift => _airborne && _flight != null ? Mathf.Max(0f, _flight.flyAnimLift + _lift) : 0f;

        public event Action<float> VisualLiftChanged;
        private float _notifiedVisualLift;

        // Gọi sau mọi chỗ đổi _airborne / _lift (SetLift, ResetLift).
        private void NotifyVisualLift()
        {
            var lift = VisualLift;
            if (Mathf.Approximately(lift, _notifiedVisualLift)) return;
            _notifiedVisualLift = lift;
            VisualLiftChanged?.Invoke(lift);
        }

        // Hero đang bay: giữ anim bay, hạ chân chạm đất rồi mới về idle.
        public UniTask LandAsync()
        {
            if (!_airborne) return UniTask.CompletedTask;
            BeginLanding();
            return _landingTcs.Task;
        }

        public void FinishLandingNow()
        {
            if (!_landing) return;
            _liftTween?.Kill();
            FinishLanding();
        }

        public void SetLocomotion(HeroTower.Hero.HeroLocomotionTable table)
        {
            _locomotion = table;
            _baseIdle = AnimIdle;
            _baseMove = AnimMove;
            _flight = null;
            _idleVariant.Configure(null, Vector2.zero);
            ResetLift();
            ClearIdleOverride();
        }

        private void TakeOff()
        {
            if (_airborne && !_landing) return;

            var from = _landing ? _lift : _flight.GroundedOffset;
            if (_landing)
            {
                _liftTween?.Kill();
                _landing = false;
                CompleteLandingTcs();
            }

            var wasAirborne = _airborne;
            _airborne = true;
            if (_mountState.OnTakeOff()) MountChanged?.Invoke(true);
            if (!wasAirborne) AirborneChanged?.Invoke(true);
            SetLift(from);
            _liftTween = DOTween
                .To(() => _lift, SetLift, _flight.AirborneOffset, _flight.takeOffLandDuration)
                .SetEase(Ease.OutQuad)
                .SetLink(gameObject);
        }

        private void BeginLanding()
        {
            if (_landing) return;

            _landing = true;
            _landingTcs = new UniTaskCompletionSource();
            _liftTween?.Kill();
            var target = _flight != null ? _flight.GroundedOffset : 0f;
            var duration = _flight != null ? _flight.takeOffLandDuration : 0f;
            _liftTween = DOTween
                .To(() => _lift, SetLift, target, duration)
                .SetEase(Ease.OutSine)
                .SetLink(gameObject)
                .OnUpdate(() =>
                {
                    // Anim khác (đánh, trúng đòn...) chen vào giữa lúc hạ: đặt chân xuống đất ngay.
                    if (_landing && !IsPlayingMove())
                    {
                        _liftTween?.Kill();
                        FinishLanding();
                    }
                })
                .OnComplete(FinishLanding);
        }

        private void FinishLanding()
        {
            if (!_landing) return;

            var stillFlying = IsPlayingMove();
            _landing = false;
            _airborne = false;
            _liftTween = null;
            SetLift(0f);
            AirborneChanged?.Invoke(false);

            // Mix 0: offset đã về 0 trong 1 frame, trộn anim sẽ làm thân nhảy lên rồi rơi xuống.
            if (stillFlying && HasAnimationOrLog(CurrentIdleAnim))
                skeletonAnimation.AnimationState.SetAnimation(0, CurrentIdleAnim, loop: true).MixDuration = 0f;

            CompleteLandingTcs();
        }

        private void CompleteLandingTcs()
        {
            var tcs = _landingTcs;
            _landingTcs = null;
            tcs?.TrySetResult();
        }

        private void ResetLift()
        {
            _liftTween?.Kill();
            _liftTween = null;
            var wasAirborne = _airborne;
            _airborne = false;
            _landing = false;
            if (_lift != 0f) SetLift(0f);
            NotifyVisualLift();
            CompleteLandingTcs();
            if (wasAirborne) AirborneChanged?.Invoke(false);
        }

        private void SetLift(float worldOffset)
        {
            _lift = worldOffset;
            NotifyVisualLift();
            var target = skeletonAnimation != null ? skeletonAnimation.transform : null;
            if (target == null) return;

            if (float.IsNaN(_liftBaseLocalY))
                _liftBaseLocalY = target.localPosition.y;

            var parentScale = target.parent != null ? Mathf.Abs(target.parent.lossyScale.y) : 1f;
            var position = target.localPosition;
            position.y = _liftBaseLocalY + (parentScale > 1e-4f ? worldOffset / parentScale : worldOffset);
            target.localPosition = position;
        }

        // Gọi mỗi khi đổi đồ: idle sau đòn của đồ cũ không còn đúng nên bỏ luôn.
        public void RefreshLocomotion(ClothesType clothes, WeaponType weapon)
        {
            var previousIdle = CurrentIdleAnim;
            ClearIdleOverride();
            _baseIdle = AnimIdle;
            _baseMove = AnimMove;

            if (_locomotion != null && _locomotion.TryResolve(clothes, weapon, out var idle, out var moves))
            {
                if (HasAnimationOrLog(idle)) _baseIdle = idle;
                // Bảng vẫn là list (giữ data cũ) nhưng chỉ dùng move hợp lệ đầu tiên, không random.
                if (moves != null)
                    foreach (var move in moves)
                        if (HasAnimationOrLog(move)) { _baseMove = move; break; }
            }

            var entry = _locomotion?.Resolve(clothes, weapon);
            var variant = entry != null && HasAnimationOrLog(entry.idleVariant) ? entry.idleVariant : null;
            _idleVariant.Configure(variant, entry?.idleVariantInterval ?? Vector2.zero);

            var flight = entry != null && entry.Flies ? entry : null;
            if (flight != _flight)
            {
                ResetLift();
                _flight = flight;
            }

            if (_mountState.Reset()) MountChanged?.Invoke(true);

            if (CurrentIdleAnim != previousIdle && CurrentAnimationName() == previousIdle)
                PlayIdle();
        }

        public UniTask PlayEquipAnimationAsync(string animationName, CancellationToken ct)
        {
            if (string.IsNullOrEmpty(animationName) || !HasAnimationOrLog(animationName))
                return UniTask.CompletedTask;

            return SpineAnimationUtility.PlayOneShotAsync(skeletonAnimation, animationName, ct, CurrentIdleAnim);
        }

        private void ClearIdleOverride()
        {
            _idleOverride = null;
            _activeResumeAnimation = null;
            _moveResumeAnimation = null;
        }

        private string CurrentAnimationName() =>
            skeletonAnimation != null ? skeletonAnimation.AnimationState?.GetCurrent(0)?.Animation?.Name : null;

        private bool HasAnimationOrLog(string animName)
        {
            if (string.IsNullOrEmpty(animName)) return false;
            if (SpineAnimationUtility.HasAnimation(skeletonAnimation, animName)) return true;
            if (_missingAnimLogged.Add(animName))
                GameLogger.LogWarning($"[PlayerSpineAnimator] '{name}' thiếu anim '{animName}' → dùng mặc định.");
            return false;
        }

        public float UnshackleRopeReleaseTime => unshackleRopeReleaseTime;

        public void PlayMove()
        {
            var wasGrounded = !_airborne;
            if (_flight != null) TakeOff();
            if (IsPlayingMove()) return;

            var anim = _baseMove;
            var resume = _flight != null ? null : _moveResumeAnimation;
            ClearIdleOverride();

            if (_flight != null)
            {
                // Mix 0 cùng frame với offset xuống đất, nếu trộn thì chân lún xuống đất 0.2s.
                if (HasAnimationOrLog(anim) && skeletonAnimation?.AnimationState != null)
                {
                    var entry = skeletonAnimation.AnimationState.SetAnimation(0, anim, loop: true);
                    if (wasGrounded) entry.MixDuration = 0f;
                }
                return;
            }

            if (!string.IsNullOrEmpty(resume) && HasAnimationOrLog(resume) && skeletonAnimation?.AnimationState != null)
            {
                _activeResumeAnimation = resume;
                skeletonAnimation.AnimationState.SetAnimation(0, resume, loop: false);
                skeletonAnimation.AnimationState.AddAnimation(0, anim, loop: true, delay: 0f);
                return;
            }

            SpineAnimationUtility.TryPlayLoop(skeletonAnimation, anim);
        }

        private bool IsPlayingMove()
        {
            var name = CurrentAnimationName();
            return name != null && (name == _activeResumeAnimation || name == _baseMove);
        }

        public UniTask PlayUnshackleAsync(CancellationToken ct) =>
            SpineAnimationUtility.PlayOneShotAsync(skeletonAnimation, AnimUnshackle, ct, CurrentIdleAnim);

        public async UniTask PlayAttackAsync(
            WeaponDataSO weaponData,
            AttackVariant variant,
            CancellationToken ct,
            Action<WeaponAttackStep, CancellationToken> onStepStarted = null,
            Action<WeaponAttackStep> onStepEnded = null,
            Action<WeaponAttackStep, CancellationToken> onMotionStarted = null,
            Vector3? targetWorld = null,
            AttackApproach approach = default)
        {
            if (_airborne) ResetLift();
            _attackTarget = targetWorld;
            _attackPath = approach.Path;
            _attackStopDistance = approach.StopDistance;
            _dashLocalPath = null;
            var steps = GetAttackSteps(weaponData, variant);
            var motionRoot = GetModelMotionRoot();
            var originLocalPosition = motionRoot != null ? motionRoot.localPosition : Vector3.zero;
            var motionCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var motionTasks = new List<UniTask>();
            var stepIndex = 0;

            try
            {
                foreach (var step in steps)
                {
                    if (step == null) continue;

                    var hasMotion = step.motion != null && step.motion.enabled;
                    var waitBeforeAnimation = hasMotion && step.motion.waitBeforeAnimation;
                    var waitForMotion = hasMotion && step.motion.waitForComplete;
                    UniTask motionTask = default;

                    if (waitBeforeAnimation)
                    {
                        onMotionStarted?.Invoke(step, motionCts.Token);
                        await PlayStepMotionBeforeAnimationAsync(step, originLocalPosition, motionCts.Token);
                    }
                    else if (hasMotion)
                    {
                        onMotionStarted?.Invoke(step, motionCts.Token);
                        motionTask = PlayStepMotionAsync(step, originLocalPosition, motionCts.Token);
                        if (!waitForMotion)
                            motionTasks.Add(motionTask);
                    }

                    onStepStarted?.Invoke(step, ct);
                    if (step.mount == WeaponStepMount.Dismount)
                        DismountAfterAsync(step.mountDelay, motionCts.Token).Forget();
#if UNITY_EDITOR
                    DebugStepStarted?.Invoke(step, stepIndex);
#endif
                    await PlayOneShotAsync(step.animationName, ct, step.fallbackDuration, returnToIdle: false);
                    onStepEnded?.Invoke(step);
#if UNITY_EDITOR
                    DebugStepEnded?.Invoke(step, stepIndex);
#endif
                    if (!waitBeforeAnimation && waitForMotion)
                        await motionTask;
                }

                ApplyIdleAfterAttack(weaponData?.GetAttackSequence(variant));
                if (skeletonAnimation?.AnimationState != null)
                {
                    var idleEntry = skeletonAnimation.AnimationState.AddAnimation(0, CurrentIdleAnim, loop: true, delay: 0f);
                    // Model đang ẩn do motion fade: về idle ngay, không mix để thân không trượt về lúc hiện lại.
                    if (IsMotionFaded())
                        idleEntry.MixDuration = 0f;
                }
            }
            finally
            {
                motionCts.Cancel();
                if (motionTasks.Count > 0)
                    await UniTask.WhenAll(motionTasks);

                motionCts.Dispose();
                ResetAttackMotion(originLocalPosition);
            }
        }

        public void BindMotionRoot(Transform motionRoot) => modelMotionRoot = motionRoot;

        private async UniTaskVoid DismountAfterAsync(float delay, CancellationToken ct)
        {
            try
            {
                if (delay > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: ct);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (_mountState.Dismount()) MountChanged?.Invoke(false);
        }

        private Transform GetModelMotionRoot()
        {
            if (modelMotionRoot != null) return modelMotionRoot;
            return skeletonAnimation != null ? skeletonAnimation.transform : null;
        }

        private async UniTask PlayStepMotionAsync(
            WeaponAttackStep step,
            Vector3 originLocalPosition,
            CancellationToken ct)
        {
            try
            {
                var motion = step.motion;
                if (motion == null || !motion.enabled) return;

                var motionRoot = GetModelMotionRoot();
                if (motionRoot == null) return;

                if (motion.delay > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(motion.delay), cancellationToken: ct);

                ct.ThrowIfCancellationRequested();

                if (motion.mode == WeaponAttackMotionMode.Stop)
                {
                    await PlayStopMotionAsync(motion.stopDuration, ct);
                    return;
                }

                _activeMotionTween?.Kill();
                var targetPosition = originLocalPosition + motion.localPosition;

                var pos = targetPosition;
                if (motionRoot.localScale.x >= 0)
                {
                    pos.x = targetPosition.x;
                }
                else pos.x = -targetPosition.x;

                List<Vector3> localPath = null;
                if (motion.mode == WeaponAttackMotionMode.ToTarget)
                {
                    var stopDistance = Mathf.Max(0f, _attackStopDistance - motion.closerBy);
                    if (_attackPath != null && _attackPath.Count >= 2)
                    {
                        localPath = BuildDashLocalPath(motionRoot, originLocalPosition, stopDistance);
                        _dashLocalPath = localPath;
                        pos = localPath[^1];
                    }
                    else pos = ResolveToTargetLocal(motionRoot, originLocalPosition, stopDistance);
                }
                else if (motion.mode == WeaponAttackMotionMode.ReturnToOrigin)
                {
                    pos = originLocalPosition;
                    if (_dashLocalPath != null && _dashLocalPath.Count >= 2)
                    {
                        localPath = new List<Vector3>(_dashLocalPath);
                        localPath.Reverse();
                        localPath[0] = motionRoot.localPosition;
                        _dashLocalPath = null;
                    }
                }

                if (motion.mode == WeaponAttackMotionMode.Teleport)
                {
                    if (motion.fade)
                        await PlayFadeTeleportMotionAsync(motionRoot, pos, motion, ct);
                    else
                        await PlayTeleportMotionAsync(motionRoot, pos, motion.hiddenDuration, ct);
                    return;
                }

                if (motion.duration <= 0f)
                {
                    motionRoot.localPosition = pos;
                    return;
                }

                if (localPath != null && localPath.Count >= 2)
                {
                    var parentScaleY = motionRoot.parent != null ? Mathf.Abs(motionRoot.parent.lossyScale.y) : 1f;
                    var arcLocal = parentScaleY > 1e-4f ? motion.arcHeight / parentScaleY : motion.arcHeight;
                    _activeMotionTween = DOVirtual.Float(0f, 1f, motion.duration, t =>
                    {
                        var p = AttackMotionMath.Evaluate(localPath, DOVirtual.EasedValue(0f, 1f, t, motion.ease));
                        p.y += AttackMotionMath.ArcOffset(t, arcLocal);
                        motionRoot.localPosition = p;
                    }).SetEase(Ease.Linear).SetLink(gameObject);
                }
                else if (motion.arcHeight > 0f)
                {
                    var from = motionRoot.localPosition;
                    var parentScaleY = motionRoot.parent != null ? Mathf.Abs(motionRoot.parent.lossyScale.y) : 1f;
                    var arcLocal = parentScaleY > 1e-4f ? motion.arcHeight / parentScaleY : motion.arcHeight;
                    _activeMotionTween = DOVirtual.Float(0f, 1f, motion.duration, t =>
                    {
                        var eased = DOVirtual.EasedValue(0f, 1f, t, motion.ease);
                        var p = Vector3.LerpUnclamped(from, pos, eased);
                        p.y += AttackMotionMath.ArcOffset(t, arcLocal);
                        motionRoot.localPosition = p;
                    }).SetEase(Ease.Linear).SetLink(gameObject);
                }
                else
                {
                    _activeMotionTween = motionRoot
                        .DOLocalMove(pos, motion.duration)
                        .SetEase(motion.ease);
                }

                await _activeMotionTween.ToUniTask(cancellationToken: ct);
            }
            catch (OperationCanceledException)
            {
            }
        }

        // Path world (từ chỗ đứng) → local của motionRoot, cắt stopDistance cuối theo đường đi.
        private List<Vector3> BuildDashLocalPath(Transform motionRoot, Vector3 originLocalPosition, float stopDistance)
        {
            var parent = motionRoot.parent;
            var start = _attackPath[0];
            var trimmed = AttackMotionMath.TrimEnd(_attackPath, stopDistance);
            for (var i = 0; i < trimmed.Count; i++)
            {
                var delta = trimmed[i] - start;
                var local = originLocalPosition + (parent != null ? parent.InverseTransformVector(delta) : delta);
                local.z = originLocalPosition.z;
                trimmed[i] = local;
            }
            return trimmed;
        }

        private Vector3 ResolveToTargetLocal(Transform motionRoot, Vector3 originLocalPosition, float stopDistance)
        {
            if (!_attackTarget.HasValue)
            {
                if (_missingAnimLogged.Add("__motion_no_target"))
                    GameLogger.LogWarning($"[PlayerSpineAnimator] '{name}' motion ToTarget không có mục tiêu → đứng yên.");
                return originLocalPosition;
            }

            var parent = motionRoot.parent;
            var targetLocal = parent != null ? parent.InverseTransformPoint(_attackTarget.Value) : _attackTarget.Value;
            var parentScaleX = parent != null ? Mathf.Abs(parent.lossyScale.x) : 1f;
            var stopLocal = parentScaleX > 1e-4f ? stopDistance / parentScaleX : stopDistance;

            var result = originLocalPosition;
            result.x = AttackMotionMath.ToTargetX(originLocalPosition.x, targetLocal.x, stopLocal);
            return result;
        }

        private async UniTask PlayStepMotionBeforeAnimationAsync(
            WeaponAttackStep step,
            Vector3 originLocalPosition,
            CancellationToken ct)
        {
            PauseCurrentAnimationForMotion();

            try
            {
                await PlayStepMotionAsync(step, originLocalPosition, ct);
            }
            finally
            {
                RestorePausedMotionAnimation();
            }
        }

        private async UniTask PlayTeleportMotionAsync(
            Transform motionRoot,
            Vector3 targetPosition,
            float hiddenDuration,
            CancellationToken ct)
        {
            if (motionRoot == null)
                return;

            var rendererStates = SetRenderersEnabled(false);

            try
            {
                if (hiddenDuration > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(hiddenDuration), cancellationToken: ct);

                ct.ThrowIfCancellationRequested();

                motionRoot.localPosition = targetPosition;
            }
            finally
            {
                RestoreRendererStates(rendererStates);
            }
        }

        private async UniTask PlayFadeTeleportMotionAsync(
            Transform motionRoot,
            Vector3 targetPosition,
            WeaponAttackMotion motion,
            CancellationToken ct)
        {
            _motionFadeInDuration = motion.fadeDuration;
            await FadeSkeletonAsync(0f, motion.fadeDuration, ct);

            if (motion.hiddenDuration > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(motion.hiddenDuration), cancellationToken: ct);

            ct.ThrowIfCancellationRequested();
            motionRoot.localPosition = targetPosition;
            await FadeSkeletonAsync(1f, motion.fadeDuration, ct);
        }

        private async UniTask FadeSkeletonAsync(float target, float duration, CancellationToken ct)
        {
            var skeleton = skeletonAnimation?.Skeleton;
            if (skeleton == null) return;

            _motionFadeTween?.Kill();
            _motionFadeTween = null;
            if (duration <= 0f)
            {
                skeleton.A = target;
                return;
            }

            _motionFadeTween = DOVirtual.Float(skeleton.A, target, duration, a => skeleton.A = a);
            await _motionFadeTween.ToUniTask(cancellationToken: ct);
        }

        private bool IsMotionFaded()
        {
            var skeleton = skeletonAnimation?.Skeleton;
            return skeleton != null && skeleton.A < 1f && _motionFadeInDuration > 0f;
        }

        private void FadeInAfterMotion()
        {
            var skeleton = skeletonAnimation?.Skeleton;
            if (skeleton == null || _motionFadeInDuration <= 0f) return;

            var duration = _motionFadeInDuration;
            _motionFadeInDuration = 0f;
            _motionFadeTween?.Kill();
            _motionFadeTween = null;
            if (skeleton.A >= 1f) return;

            _motionFadeTween = DOVirtual.Float(skeleton.A, 1f, duration, a => skeleton.A = a)
                .OnKill(() => skeleton.A = 1f);
        }

        private async UniTask PlayStopMotionAsync(float stopDuration, CancellationToken ct)
        {
            PauseCurrentAnimationForMotion();

            try
            {
                if (stopDuration > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(stopDuration), cancellationToken: ct);

                ct.ThrowIfCancellationRequested();
            }
            finally
            {
                RestorePausedMotionAnimation();
            }
        }

        private bool[] SetRenderersEnabled(bool enabled)
        {
            if (renderers == null)
                return Array.Empty<bool>();

            var states = new bool[renderers.Count];

            for (var i = 0; i < renderers.Count; i++)
            {
                var renderer = renderers[i];
                if (renderer != null)
                {
                    states[i] = renderer.enabled;
                    renderer.enabled = enabled;
                }
            }

            return states;
        }

        private void RestoreRendererStates(IReadOnlyList<bool> states)
        {
            if (renderers == null || states == null)
                return;

            var count = Mathf.Min(renderers.Count, states.Count);
            for (var i = 0; i < count; i++)
            {
                if (renderers[i] != null)
                    renderers[i].enabled = states[i];
            }
        }

        private void ResetAttackMotion(Vector3 originLocalPosition)
        {
            _activeMotionTween?.Kill();
            _activeMotionTween = null;
            RestorePausedMotionAnimation();

            var motionRoot = GetModelMotionRoot();
            if (motionRoot != null)
                motionRoot.localPosition = originLocalPosition;

            FadeInAfterMotion();
        }

        private void PauseCurrentAnimationForMotion()
        {
            RestorePausedMotionAnimation();

            var animationState = skeletonAnimation != null ? skeletonAnimation.AnimationState : null;
            var currentTrack = animationState?.GetCurrent(0);
            if (currentTrack == null)
                return;

            _pausedMotionTrack = currentTrack;
            _pausedMotionTrackTimeScale = currentTrack.TimeScale;
            currentTrack.TimeScale = 0f;
        }

        public Renderer MainRenderer => skeletonAnimation != null ? skeletonAnimation.GetComponent<MeshRenderer>() : null;

        public void SyncMoveTimeScale(float scale)
        {
            if (!IsPlayingMove()) return;

            var track = skeletonAnimation.AnimationState.GetCurrent(0);
            if (track != null && track != _pausedMotionTrack)
                track.TimeScale = scale;
        }

        public void SetTimeScale(float scale)
        {
            if (skeletonAnimation != null)
                skeletonAnimation.timeScale = scale;
        }

        private void RestorePausedMotionAnimation()
        {
            if (_pausedMotionTrack != null)
                _pausedMotionTrack.TimeScale = _pausedMotionTrackTimeScale;

            _pausedMotionTrack = null;
            _pausedMotionTrackTimeScale = 1f;
        }

        public UniTask PlayHurtAsync(
            CancellationToken ct,
            bool returnToIdle = true)
        {
            return SpineAnimationUtility.PlayOneShotAsync(
                skeletonAnimation,
                AnimHurt,
                ct,
                nextAnimation: returnToIdle ? CurrentIdleAnim : null);
        }

        public UniTask PlayHitFlashAsync(
            Color flashColor,
            float duration,
            CancellationToken ct)
        {
            return SpineAnimationUtility.PlayHitFlashAsync(
                _hitFlashState,
                skeletonAnimation,
                flashColor,
                duration,
                ct);
        }

        public async UniTask PlayTeleportOutAsync(CancellationToken ct)
        {
            _motionFadeTween?.Kill();
            _motionFadeTween = null;
            var motionRoot = GetModelMotionRoot();
            _teleportScale = motionRoot != null ? motionRoot.localScale : Vector3.one;

            _teleportScaleTween?.Kill();
            _teleportScaleTween = DOVirtual.Float(1f, 0f, teleportOutDuration,
                    t => ApplyTeleportVisualState(t, _teleportScale, motionRoot))
                .SetEase(Ease.InSine);

            try
            {
                await _teleportScaleTween.ToUniTask(cancellationToken: ct);
            }
            catch (OperationCanceledException)
            {
            }
        }

        public async UniTask PlayTeleportInAsync(CancellationToken ct)
        {
            var motionRoot = GetModelMotionRoot();

            if (motionRoot.localScale != Vector3.zero) motionRoot.localScale = Vector3.zero;

            _teleportScaleTween?.Kill();
            _teleportScaleTween = DOVirtual.Float(0f, 1f, teleportInDuration,
                    t => ApplyTeleportVisualState(t, _teleportScale, motionRoot))
                .SetEase(Ease.OutSine);

            try
            {
                await _teleportScaleTween.ToUniTask(cancellationToken: ct);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                motionRoot.localScale = _teleportScale;
                var skeleton = skeletonAnimation?.Skeleton;
                if (skeleton != null)
                    skeleton.A = 1;
            }
        }

        private void ApplyTeleportVisualState(float t, Vector3 baseScale, Transform motionRoot)
        {
            if (motionRoot != null)
                motionRoot.localScale = baseScale * Mathf.Max(0f, t);

            var skeleton = skeletonAnimation?.Skeleton;
            if (skeleton != null)
                skeleton.A = Mathf.Clamp01(t);
        }

        public UniTask PlayDieAsync(CancellationToken ct)
        {
            return SpineAnimationUtility.PlayOneShotAsync(
                skeletonAnimation,
                AnimDie,
                ct);
        }

        public async UniTask PlayBowAttackAsync(
            WeaponDataSO weaponData,
            AttackVariant variant,
            IReadOnlyList<BowStepShotPlan> stepPlans,
            Vector3 durationReferencePosition,
            ProjectileTrajectoryType arrowType,
            CancellationToken ct,
            Action<WeaponAttackStep, CancellationToken> onStepStarted = null,
            Action<WeaponAttackStep> onStepEnded = null,
            Action<WeaponAttackStep, CancellationToken> onMotionStarted = null,
            Action<int, bool, float, CancellationToken> onArrowReleased = null,
            Action<WeaponAttackStep, bool, CancellationToken> onRelease = null,
            AttackApproach approach = default)
        {
            ShowIdleArrow(false);
            ShowFlyArrow(false);
            _hasNockedArrowPose = false;
            _reshowIdleArrowWhenNocked = false;
            _arrowBoneFlying = false;

            var currentStepIndex = -1;
            var releaseIndex = 0;
            WeaponAttackStep currentStep = null;

            var pendingReleases = new List<UniTask>();

            void OnStepStartedWithIndex(WeaponAttackStep step, CancellationToken token)
            {
                currentStepIndex++;
                releaseIndex = 0;
                currentStep = step;
                ApplyStepAim(stepPlans, currentStepIndex);
                onStepStarted?.Invoke(step, token);

                if (stepPlans != null && currentStepIndex < stepPlans.Count
                    && stepPlans[currentStepIndex].Delivery == BowStepDelivery.CastProjectile)
                    pendingReleases.Add(ReleaseAfterDelayAsync(currentStepIndex, step, stepPlans[currentStepIndex].ReleaseDelay, token));
            }

            async UniTask ReleaseAfterDelayAsync(int stepIndex, WeaponAttackStep step, float delay, CancellationToken token)
            {
                if (delay > 0f && await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: token).SuppressCancellationThrow())
                    return;
                if (token.IsCancellationRequested) return;

                HandleRelease(stepIndex, step, null, 0f);
            }

            void HandleRelease(int stepIndex, WeaponAttackStep step, Spine.Animation animation, float eventTime)
            {
                if (stepPlans == null || stepIndex < 0 || stepIndex >= stepPlans.Count)
                    return;

                var plan = stepPlans[stepIndex];
                var isCast = plan.Delivery == BowStepDelivery.CastProjectile;
                var isFinal = plan.IsFinalRelease(releaseIndex++);
                var shots = isFinal ? plan.FinalShots : plan.Shots;
                var shotHit = isFinal ? plan.FinalHitEvent : plan.HitEvent;
                var pool = GetOrCreateFlyArrowPool(isFinal ? plan.FinalFlyArrowPrefab : plan.FlyArrowPrefab);

                onRelease?.Invoke(step, isFinal, ct);

                if (moveArrow == null || (idleArrow == null && !isCast) || pool == null
                    || shots == null || shots.Count == 0)
                {
                    // Phép không có đạn vẫn phải ra hit, không thì quái không chết.
                    if (isCast)
                        onArrowReleased?.Invoke(stepIndex, isFinal, 0f, ct);
                    return;
                }

                ShowIdleArrow(false);
                ShowFlyArrow(true);

                if (isCast)
                {
                    var origin = arrowLaunchPoint != null ? arrowLaunchPoint
                        : idleArrow != null ? idleArrow.transform : transform;
                    moveArrow.transform.SetPositionAndRotation(origin.position, Quaternion.identity);
                    moveArrow.transform.localScale = Vector3.one;
                }
                else
                {
                    // Bắn liên thanh không có arrow_appear giữa các phát: hiện lại idle arrow khi bone đã về dây.
                    if (!isFinal && NextArrowEventName(animation, eventTime) == ReleaseEventName)
                    {
                        _reshowIdleArrowWhenNocked = true;
                        _reshowIdleArrowTransform = plan.IdleArrowTransform;
                    }

                    if (LaunchFromLaunchPoint && arrowLaunchPoint != null)
                    {
                        moveArrow.transform.position = arrowLaunchPoint.position;
                        moveArrow.transform.rotation = arrowLaunchPoint.rotation;
                    }
                    else
                    {
                        moveArrow.transform.position = _hasNockedArrowPose ? _nockedArrowPosition
                            : arrowLaunchPoint != null && _weaponLaunchOrigin != BowLaunchOrigin.NockedArrow ? arrowLaunchPoint.position
                            : idleArrow.transform.position;
                        moveArrow.transform.rotation = _hasNockedArrowPose ? _nockedArrowRotation : idleArrow.transform.rotation;
                    }
                    moveArrow.transform.localScale = idleArrow.transform.localScale;
                }

                var firstArrow = pool.Get();

                firstArrow.transform.localPosition = Vector3.zero;
                firstArrow.transform.localScale = Vector3.one;
                firstArrow.transform.localRotation = Quaternion.identity;

                ApplyArrowTransform(firstArrow.transform, plan.FlyArrowTransform);
                var baseDuration = Math.Min(0.5f, firstArrow.GetFlightDuration(durationReferencePosition));

                var flyToRealTarget = plan.AimEnabled || isCast;
                var parallelVolley = !flyToRealTarget && shotHit?.shotMode == BowShotMode.ConvergingVolley;
                FireArrowVolleyAsync(pool, firstArrow, shots, baseDuration, arrowType, plan.FlyArrowTransform,
                    flyToRealTarget, parallelVolley,
                    (duration, token) => onArrowReleased?.Invoke(stepIndex, isFinal, duration, token), ct);
            }

            void OnSpineEvent(TrackEntry entry, Spine.Event e)
            {
                if (e.Data.Name.StartsWith("arrow_"))
                    _reshowIdleArrowWhenNocked = false;

                if (e.Data.Name == "arrow_appear")
                {
                    _hasNockedArrowPose = false;
                    var idleTransform = stepPlans != null && currentStepIndex >= 0 && currentStepIndex < stepPlans.Count
                        ? stepPlans[currentStepIndex].IdleArrowTransform
                        : null;

                    ApplyArrowTransform(_currentIdleArrowInstance?.transform, idleTransform);
                    ShowIdleArrow(true);
                }
                else if (e.Data.Name == "arrow_disappear")
                {
                    ShowIdleArrow(false);
                }
                else if (e.Data.Name == ReleaseEventName)
                {
                    var isCastStep = stepPlans != null && currentStepIndex >= 0 && currentStepIndex < stepPlans.Count
                        && stepPlans[currentStepIndex].Delivery == BowStepDelivery.CastProjectile;
                    if (!isCastStep)
                        HandleRelease(currentStepIndex, currentStep, entry.Animation, e.Time);
                }
            }

            if (skeletonAnimation?.AnimationState == null)
            {
                await PlayAttackAsync(weaponData, variant, ct, onStepStarted, onStepEnded, onMotionStarted, durationReferencePosition, approach);
                return;
            }

            skeletonAnimation.AnimationState.Event += OnSpineEvent;

            try
            {
                await PlayAttackAsync(weaponData, variant, ct, OnStepStartedWithIndex, onStepEnded, onMotionStarted, durationReferencePosition, approach);
                // releaseDelay dài hơn anim: chờ nhả xong để hit kịp vào hitTasks trước khi pipeline await.
                await UniTask.WhenAll(pendingReleases);
            }
            finally
            {
                skeletonAnimation.AnimationState.Event -= OnSpineEvent;
                aimController?.EndAim();
                _reshowIdleArrowWhenNocked = false;
                ShowIdleArrow(false);
            }
        }

        private string NextArrowEventName(Spine.Animation animation, float time)
        {
            string next = null;
            var nextTime = float.MaxValue;
            if (animation == null) return null;

            foreach (var timeline in animation.Timelines)
            {
                if (timeline is not EventTimeline eventTimeline) continue;
                foreach (var e in eventTimeline.Events)
                {
                    if (e.Time > time && e.Time < nextTime
                        && (e.Data.Name.StartsWith("arrow_") || e.Data.Name == ReleaseEventName))
                    {
                        nextTime = e.Time;
                        next = e.Data.Name;
                    }
                }
            }

            return next;
        }

        private void ApplyStepAim(IReadOnlyList<BowStepShotPlan> stepPlans, int stepIndex)
        {
            if (aimController == null) return;

            if (stepPlans == null || stepIndex < 0 || stepIndex >= stepPlans.Count)
            {
                aimController.SuppressAim();
                return;
            }

            var plan = stepPlans[stepIndex];
            if (plan.AimEnabled)
                aimController.BeginAim(plan.AimPosition);
            else if (plan.FixedAimAngle.HasValue)
                aimController.BeginFixedAngleAim(plan.FixedAimAngle.Value);
            else
                aimController.SuppressAim();
        }

        private void FireArrowVolleyAsync(
            ObjectPool<ArrowProjectile> pool,
            ArrowProjectile firstArrow,
            IReadOnlyList<ArrowShotTarget> shots,
            float baseDuration,
            ProjectileTrajectoryType arrowType,
            ArrowIconTranform flyArrowTransform,
            bool flyToRealTarget,
            bool parallelVolley,
            Action<float, CancellationToken> onArrowReleased,
            CancellationToken ct)
        {
            for (var i = 0; i < shots.Count; i++)
            {
                var shot = shots[i];
                var arrow = i == 0 ? firstArrow : pool.Get();

                if (i > 0)
                    ApplyArrowTransform(arrow.transform, flyArrowTransform);

                // Qua sat: bo duong bay, hit ngay luc tha (idle arrow da the hien du).
                if (flyToRealTarget && arrow.IsPointBlank(ShooterPosition, shot.Position))
                {
                    pool.Release(arrow);
                    if (shot.TriggersHit)
                        onArrowReleased?.Invoke(0f, ct);
                    continue;
                }

                var duration = baseDuration * Mathf.Max(0.01f, shot.DurationMultiplier);

                FlyAndReleaseAsync(pool, arrow, shot.Position, duration, arrowType, shot.LateralOffset,
                    ignoreTargetHeight: !flyToRealTarget, parallelVolley, ct).Forget();

                if (shot.TriggersHit)
                    onArrowReleased?.Invoke(duration, ct);
            }
        }

        private async UniTaskVoid FlyAndReleaseAsync(
            ObjectPool<ArrowProjectile> pool,
            ArrowProjectile arrow,
            Vector3 targetPos,
            float duration,
            ProjectileTrajectoryType type,
            float lateralOffset,
            bool ignoreTargetHeight,
            bool keepLateralOffsetParallel,
            CancellationToken ct)
        {
            try
            {
                arrow.gameObject.SetActive(true);
                await arrow.FlyToAsync(targetPos, type, duration, ct,
                    ignoreTargetHeightOnStraightFlight: ignoreTargetHeight,
                    lateralOffset: lateralOffset,
                    keepLateralOffsetParallel: keepLateralOffsetParallel);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                pool?.Release(arrow);
            }
        }

        public SkeletonAnimation SkeletonAnimation => skeletonAnimation;

        public float GetAnimationDuration(string animName)
        {
            var animation = skeletonAnimation?.Skeleton?.Data?.FindAnimation(animName);
            return animation != null ? animation.Duration : -1f;
        }

        public int CountAnimationEvents(string animName, string eventName)
        {
            var animation = skeletonAnimation?.Skeleton?.Data?.FindAnimation(animName);
            if (animation == null) return 0;

            var count = 0;
            foreach (var timeline in animation.Timelines)
            {
                if (timeline is not EventTimeline eventTimeline) continue;
                foreach (var e in eventTimeline.Events)
                {
                    if (e.Data.Name == eventName)
                        count++;
                }
            }

            return count;
        }

        public void PlayDanceWinLoop()
        {
            SpineAnimationUtility.TryPlayLoop(
                skeletonAnimation,
                AnimDanceWin);
        }

        public void PlayDanceLoop(string animName)
        {
            SpineAnimationUtility.TryPlayLoop(
                skeletonAnimation,
                animName);
        }

        public void ShowIdleArrow(bool show)
        {
            if (idleArrow == null) return;

            idleArrow.SetActive(show);

            // BoneFollower vừa bật còn giữ vị trí cũ tới LateUpdate của nó → hiện clone mũi tên sau khi follower cập nhật.
            _idleArrowVisualPending = show && _currentIdleArrowInstance != null;
            if (_idleArrowVisualPending)
                _currentIdleArrowInstance.SetActive(false);
        }

        public void ShowFlyArrow(bool show)
        {
            if (moveArrow != null)
                moveArrow.SetActive(show);
        }


        public async UniTask ShowIdleArrowAync(CancellationToken ct)
        {
            ShowIdleArrow(true);
            await UniTask.Delay(TimeSpan.FromSeconds(arrowReleaseFraction), cancellationToken: ct);
            ShowIdleArrow(false);
        }

        public UniTask PlayDanceRewardAsync(CancellationToken ct)
        {
            return SpineAnimationUtility.PlayOneShotAsync(
                skeletonAnimation,
                AnimDanceReward,
                ct,
                CurrentIdleAnim);
        }

        private void PlayLoop(string animName)
        {
            skeletonAnimation.AnimationState.SetAnimation(0, animName, loop: true);
        }

        private async UniTask PlayOneShotAsync(
            string animName,
            CancellationToken ct,
            float fallbackDuration = 0.4f,
            bool returnToIdle = true)
        {
            if (!SpineAnimationUtility.HasAnimation(skeletonAnimation, animName))
            {
                if (!string.IsNullOrEmpty(animName)) HasAnimationOrLog(animName);
                await UniTask.Delay(
                    TimeSpan.FromSeconds(fallbackDuration),
                    cancellationToken: ct);

                return;
            }

            await SpineAnimationUtility.PlayOneShotAsync(
                skeletonAnimation,
                animName,
                ct,
                nextAnimation: returnToIdle ? CurrentIdleAnim : null);
        }

        public void SetWeaponArrowVisual(WeaponDataSO weaponData)
        {
            DestroyIdleArrowInstance();
            DisposeAllFlyArrowPools();
            _weaponReleaseEvent = weaponData != null ? weaponData.releaseEventOverride : null;
            _weaponLaunchOrigin = weaponData != null ? weaponData.launchOrigin : BowLaunchOrigin.HeroDefault;

            if (weaponData == null || weaponData.weaponType != WeaponType.Bow)
                return;

            if (weaponData.idleArrowPrefab != null && idleArrow != null)
            {
                _currentIdleArrowInstance = Instantiate(weaponData.idleArrowPrefab, idleArrow.transform);
                ApplyArrowTransform(_currentIdleArrowInstance.transform, weaponData.idleArrowTransform);
            }

            moveArrow?.SetActive(false);
        }

        private void DestroyIdleArrowInstance()
        {
            if (_currentIdleArrowInstance != null)
                Destroy(_currentIdleArrowInstance);
            _currentIdleArrowInstance = null;

            // Clone mồ côi (không còn tham chiếu) vẫn bám BoneFollower và hiện lệch vị trí → dọn hết.
            if (idleArrow == null) return;
            foreach (Transform child in idleArrow.transform)
            {
                if (child.name.EndsWith("(Clone)"))
                    Destroy(child.gameObject);
            }
        }

        private void DisposeAllFlyArrowPools()
        {
            foreach (var pool in _flyArrowPoolsByPrefab.Values)
                pool?.Dispose();
            _flyArrowPoolsByPrefab.Clear();
        }

        private ObjectPool<ArrowProjectile> GetOrCreateFlyArrowPool(ArrowProjectile prefab)
        {
            if (prefab == null) return null;

            if (_flyArrowPoolsByPrefab.TryGetValue(prefab, out var pool) && pool != null)
                return pool;

            pool = new ObjectPool<ArrowProjectile>(prefab, moveArrow != null ? moveArrow.transform : transform,
                prewarm: 2);
            _flyArrowPoolsByPrefab[prefab] = pool;
            return pool;
        }

        private static void ApplyArrowTransform(Transform target, ArrowIconTranform data)
        {
            if (target == null) return;

            if (data != null)
            {
                target.localPosition = data.localPosition;
                target.localRotation = Quaternion.Euler(data.localRotation);
                target.localScale = data.localScale;
            }
            else
            {
                target.localPosition = Vector3.zero;
                target.localRotation = Quaternion.identity;
                target.localScale = Vector3.one;
            }
        }

        public void Dispose()
        {
            ResetLift();
            DestroyIdleArrowInstance();
            DisposeAllFlyArrowPools();
        }

        private void ResetHitFlash()
        {
            SpineAnimationUtility.ResetHitFlash(_hitFlashState);
        }

        private void ApplyIdleAfterAttack(WeaponAttackSequence sequence)
        {
            if (sequence == null || string.IsNullOrEmpty(sequence.idleAfterAttack)) return;
            if (!HasAnimationOrLog(sequence.idleAfterAttack)) return;

            _idleOverride = sequence.idleAfterAttack;
            _moveResumeAnimation = sequence.moveResumeAnimation;
        }

        public void ResetForReuse()
        {
            ClearIdleOverride();
            ResetLift();
            SpineAnimationUtility.ResetForReuse(skeletonAnimation);
        }

        private void Update()
        {
            bool isIdle = !_airborne && skeletonAnimation != null && CurrentAnimationName() == CurrentIdleAnim;
            if (!_idleVariant.Tick(Time.deltaTime, isIdle)) return;

            skeletonAnimation.AnimationState.SetAnimation(0, _idleVariant.Variant, loop: false);
            skeletonAnimation.AnimationState.AddAnimation(0, CurrentIdleAnim, loop: true, delay: 0f);
        }

        private void LateUpdate()
        {
            UpdateArrowBoneFlying();
            if (idleArrow == null) return;

            if (_arrowBoneFlying)
            {
                // Chỉ ẩn clone; idle arrow vẫn "đang bật" để tự hiện lại khi bone về dây.
                if (idleArrow.activeSelf && _currentIdleArrowInstance != null && _currentIdleArrowInstance.activeSelf)
                {
                    _currentIdleArrowInstance.SetActive(false);
                    _idleArrowVisualPending = true;
                }
                return;
            }

            if (!idleArrow.activeSelf && _reshowIdleArrowWhenNocked)
            {
                _reshowIdleArrowWhenNocked = false;
                ApplyArrowTransform(_currentIdleArrowInstance?.transform, _reshowIdleArrowTransform);
                ShowIdleArrow(true);
                return;
            }

            if (!idleArrow.activeInHierarchy) return;

            if (_idleArrowVisualPending)
            {
                _idleArrowVisualPending = false;
                _currentIdleArrowInstance?.SetActive(true);
            }

            _hasNockedArrowPose = true;
            _nockedArrowPosition = idleArrow.transform.position;
            _nockedArrowRotation = idleArrow.transform.rotation;
        }

        private void UpdateArrowBoneFlying()
        {
            var skeleton = skeletonAnimation != null ? skeletonAnimation.Skeleton : null;
            if (skeleton == null || string.IsNullOrEmpty(arrowBoneName))
            {
                _arrowBoneFlying = false;
                return;
            }

            if (skeleton != _arrowBoneSkeleton)
            {
                _arrowBoneSkeleton = skeleton;
                _arrowBone = skeleton.FindBone(arrowBoneName);
                _hasLastArrowBoneLocal = false;
            }

            if (_arrowBone == null)
            {
                _arrowBoneFlying = false;
                return;
            }

            // Đang mix giữa 2 anim: bone bị blend từ tư thế anim trước → coi như đang bay, mix xong thì bắt đầu đo lại.
            var entry = skeletonAnimation.AnimationState?.GetCurrent(0);
            if (entry != null && entry.MixingFrom != null)
            {
                _arrowBoneMixing = true;
                _arrowBoneFlying = true;
                _hasLastArrowBoneLocal = false;
                return;
            }

            if (_arrowBoneMixing)
            {
                _arrowBoneMixing = false;
                _arrowBoneFlying = false;
            }

            var local = new Vector2(_arrowBone.X, _arrowBone.Y);
            var animDelta = Time.deltaTime * skeletonAnimation.timeScale;
            var dataScale = skeletonAnimation.skeletonDataAsset != null && skeletonAnimation.skeletonDataAsset.scale > 0f
                ? skeletonAnimation.skeletonDataAsset.scale
                : 1f;
            if (_hasLastArrowBoneLocal && animDelta > 0.0001f)
            {
                var fast = (local - _lastArrowBoneLocal).magnitude / dataScale / animDelta > arrowBoneFlyingSpeed;
                if (!_arrowBoneFlying && fast)
                {
                    _arrowBoneFlying = true;
                    _arrowBoneFlyStartLocal = _lastArrowBoneLocal;
                }
                // Quanh đỉnh đường bay tốc độ có thể ~0: chỉ coi là đã về dây khi bone gần lại tư thế trước lúc bay.
                else if (_arrowBoneFlying && !fast
                         && (local - _arrowBoneFlyStartLocal).magnitude / dataScale < arrowBoneNockedRadius)
                {
                    _arrowBoneFlying = false;
                }
            }

            _lastArrowBoneLocal = local;
            _hasLastArrowBoneLocal = true;
        }

        private void OnDisable()
        {
            ResetLift();
            _activeMotionTween?.Kill();
            _activeMotionTween = null;
            RestorePausedMotionAnimation();
            ResetHitFlash();

            _teleportScaleTween?.Kill();
            _teleportScaleTween = null;
            _motionFadeTween?.Kill();
            _motionFadeTween = null;
            _motionFadeInDuration = 0f;

            var skeleton = skeletonAnimation?.Skeleton;
            if (skeleton != null)
                skeleton.A = 1f;
        }

        private static IReadOnlyList<WeaponAttackStep> GetAttackSteps(WeaponDataSO weaponData, AttackVariant variant)
        {
            var sequence = weaponData?.GetAttackSequence(variant);
            if (sequence != null && sequence.HasSteps)
                return sequence.steps;

            var weaponType = weaponData != null ? weaponData.weaponType : WeaponType.Unarmed;
            return new[]
            {
                new WeaponAttackStep
                {
                    animationName = GetDefaultAttackAnim(weaponType, variant != AttackVariant.B && variant != AttackVariant.Trap)
                }
            };
        }
    }
}