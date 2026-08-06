using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Shared;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Player
{
    public class PlayerSpineAnimator : MonoBehaviour
    {
        [SerializeField] private SkeletonAnimation skeletonAnimation;
        [SerializeField] private Transform modelMotionRoot;
        [SerializeField] private List<Renderer> renderers = new();

        [Header("Arrow")] [SerializeField] private GameObject idleArrow;
        [SerializeField] private GameObject moveArrow;
        [SerializeField, Range(0f, 1f)] private float arrowReleaseFraction = 0.75f;
        [SerializeField] private int extraArrowPoolMaxSize = 2;
        [SerializeField] private int extraArrowPoolPrewarm = 2;

        [Header("Teleport VFX")] [SerializeField, Min(0f)]
        private float teleportOutDuration = 0.15f;

        [SerializeField, Min(0f)] private float teleportInDuration = 0.18f;

        private const string AnimIdle = "idle";
        private const string AnimMove = "move";
        private const string AnimHurt = "hurt";
        private const string AnimDie = "die";
        private const string AnimDanceWin = "dance_win";
        private const string AnimDanceReward = "dance_reward";
        private Tween _activeMotionTween;
        private TrackEntry _pausedMotionTrack;
        private float _pausedMotionTrackTimeScale = 1f;
        private int _flashVersion;
        private bool _hasFlashRestoreColor;
        private Color _flashRestoreColor;
        private Tween _teleportScaleTween;

        private Vector3 _teleportScale;

        private GameObject _currentIdleArrowInstance;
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


        public void PlayIdle() => PlayLoop(AnimIdle);
        public void PlayMove() => PlayLoop(AnimMove);

        public async UniTask PlayAttackAsync(
            WeaponDataSO weaponData,
            AttackVariant variant,
            CancellationToken ct,
            Action<WeaponAttackStep, CancellationToken> onStepStarted = null,
            Action<WeaponAttackStep> onStepEnded = null,
            Action<WeaponAttackStep, CancellationToken> onMotionStarted = null)
        {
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

                if (skeletonAnimation?.AnimationState != null)
                    skeletonAnimation.AnimationState.AddAnimation(0, AnimIdle, loop: true, delay: 0f);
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

                if (motion.mode == WeaponAttackMotionMode.Teleport)
                {
                    await PlayTeleportMotionAsync(motionRoot, pos, motion.hiddenDuration, ct);
                    return;
                }

                if (motion.duration <= 0f)
                {
                    motionRoot.localPosition = pos;
                    return;
                }

                _activeMotionTween = motionRoot
                    .DOLocalMove(pos, motion.duration)
                    .SetEase(motion.ease);

                await _activeMotionTween.ToUniTask(cancellationToken: ct);
            }
            catch (OperationCanceledException)
            {
            }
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

        private async UniTask PlayStopMotionAsync(float stopDuration, CancellationToken ct)
        {
            PauseCurrentAnimationForMotion();

            try
            {
                Debug.Log("Stop motion");
                if (stopDuration > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(stopDuration), cancellationToken: ct);

                Debug.Log("Resume motion");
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

        public UniTask PlayHurtAsync(CancellationToken ct, bool returnToIdle = true)
            => PlayOneShotAsync(AnimHurt, ct, returnToIdle: returnToIdle);

        public async UniTask PlayHitFlashAsync(Color flashColor, float duration, CancellationToken ct)
        {
            var skeleton = skeletonAnimation?.Skeleton;
            if (skeleton == null)
                return;

            var version = ++_flashVersion;
            if (!_hasFlashRestoreColor)
            {
                _flashRestoreColor = GetSkeletonColor(skeleton);
                _hasFlashRestoreColor = true;
            }

            SetSkeletonColor(skeleton, flashColor);

            try
            {
                if (duration > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(duration), cancellationToken: ct);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (_flashVersion == version && skeletonAnimation?.Skeleton != null)
                {
                    SetSkeletonColor(skeletonAnimation.Skeleton, _flashRestoreColor);
                    _hasFlashRestoreColor = false;
                }
            }
        }

        public async UniTask PlayTeleportOutAsync(CancellationToken ct)
        {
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

        public UniTask PlayDieAsync(CancellationToken ct) => PlayOneShotAsync(AnimDie, ct, returnToIdle: false);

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
            Action<int, float, CancellationToken> onArrowReleased = null)
        {
            ShowIdleArrow(false);
            ShowFlyArrow(false);

            var currentStepIndex = -1;

            void OnStepStartedWithIndex(WeaponAttackStep step, CancellationToken token)
            {
                currentStepIndex++;
                onStepStarted?.Invoke(step, token);
            }

            void OnSpineEvent(TrackEntry entry, Spine.Event e)
            {
                if (e.Data.Name == "arrow_appear")
                {
                    var idleTransform = stepPlans != null && currentStepIndex >= 0 && currentStepIndex < stepPlans.Count
                        ? stepPlans[currentStepIndex].IdleArrowTransform
                        : null;

                    ApplyArrowTransform(_currentIdleArrowInstance?.transform, idleTransform);
                    ShowIdleArrow(true);
                }
                else if (e.Data.Name == "arrow_release")
                {
                    var stepIndex = currentStepIndex;
                    if (stepPlans == null || stepIndex < 0 || stepIndex >= stepPlans.Count)
                        return;

                    var plan = stepPlans[stepIndex];
                    var shots = plan.Shots;
                    var pool = GetOrCreateFlyArrowPool(plan.FlyArrowPrefab);

                    if (moveArrow == null || idleArrow == null || pool == null
                        || shots == null || shots.Count == 0)
                        return;

                    ShowIdleArrow(false);
                    ShowFlyArrow(true);

                    moveArrow.transform.position = idleArrow.transform.position;
                    moveArrow.transform.rotation = idleArrow.transform.rotation;
                    moveArrow.transform.localScale = idleArrow.transform.localScale;

                    var firstArrow = pool.Get();
                    ApplyArrowTransform(firstArrow.transform, plan.FlyArrowTransform);
                    var baseDuration = Math.Min(0.5f, firstArrow.GetFlightDuration(durationReferencePosition));

                    FireArrowVolleyAsync(pool, firstArrow, shots, baseDuration, arrowType, plan.FlyArrowTransform,
                        (duration, token) => onArrowReleased?.Invoke(stepIndex, duration, token), ct).Forget();
                }
            }

            if (skeletonAnimation?.AnimationState == null)
            {
                await PlayAttackAsync(weaponData, variant, ct, onStepStarted, onStepEnded, onMotionStarted);
                return;
            }

            skeletonAnimation.AnimationState.Event += OnSpineEvent;

            try
            {
                await PlayAttackAsync(weaponData, variant, ct, OnStepStartedWithIndex, onStepEnded, onMotionStarted);
            }
            finally
            {
                skeletonAnimation.AnimationState.Event -= OnSpineEvent;
            }
        }

        private async UniTaskVoid FireArrowVolleyAsync(
            ObjectPool<ArrowProjectile> pool,
            ArrowProjectile firstArrow,
            IReadOnlyList<ArrowShotTarget> shots,
            float baseDuration,
            ProjectileTrajectoryType arrowType,
            ArrowIconTranform flyArrowTransform,
            Action<float, CancellationToken> onArrowReleased,
            CancellationToken ct)
        {
            for (var i = 0; i < shots.Count; i++)
            {
                var shot = shots[i];
                var arrow = i == 0 ? firstArrow : pool.Get();

                if (i > 0)
                    ApplyArrowTransform(arrow.transform, flyArrowTransform);

                var duration = baseDuration * Mathf.Max(0.01f, shot.DurationMultiplier);

                FlyAndReleaseAsync(pool, arrow, shot.Position, duration, arrowType, shot.LateralOffset, ct).Forget();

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
            CancellationToken ct)
        {
            try
            {
                arrow.gameObject.SetActive(true);
                await arrow.FlyToAsync(targetPos, type, duration, ct, ignoreTargetHeightOnStraightFlight: true,
                    lateralOffset: lateralOffset);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                pool?.Release(arrow);
            }
        }

        public void PlayDanceWinLoop()
        {
            skeletonAnimation.AnimationState.SetAnimation(0, AnimDanceWin, loop: true);
        }

        public void PlayDanceLoop(string animName)
        {
            skeletonAnimation.AnimationState.SetAnimation(0, animName, loop: true);
        }

        public void ShowIdleArrow(bool show)
        {
            if (idleArrow != null)
                idleArrow.SetActive(show);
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
            => PlayOneShotAsync(AnimDanceReward, ct);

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
            if (skeletonAnimation == null || skeletonAnimation.AnimationState == null)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(fallbackDuration), cancellationToken: ct);
                return;
            }

            if (string.IsNullOrWhiteSpace(animName) ||
                skeletonAnimation.Skeleton?.Data?.FindAnimation(animName) == null)
            {
                GameLogger.LogWarning($"[PlayerSpineAnimator] Animation not found: {animName}");
                await UniTask.Delay(TimeSpan.FromSeconds(fallbackDuration), cancellationToken: ct);
                return;
            }

            var tcs = new UniTaskCompletionSource();
            var trackEntry = skeletonAnimation.AnimationState.SetAnimation(0, animName, loop: false);

            trackEntry.Complete += _ => tcs.TrySetResult();
            trackEntry.Interrupt += _ => tcs.TrySetResult();

            await tcs.Task.AttachExternalCancellation(ct);

            if (returnToIdle && animName != AnimDie)
                skeletonAnimation.AnimationState.AddAnimation(0, AnimIdle, loop: true, delay: 0f);
        }

        public void SetWeaponArrowVisual(WeaponDataSO weaponData)
        {
            DestroyIdleArrowInstance();
            DisposeAllFlyArrowPools();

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
            DestroyIdleArrowInstance();
            DisposeAllFlyArrowPools();
        }

        private static Color GetSkeletonColor(Skeleton skeleton)
            => new(skeleton.R, skeleton.G, skeleton.B, skeleton.A);

        private static void SetSkeletonColor(Skeleton skeleton, Color color)
        {
            skeleton.R = color.r;
            skeleton.G = color.g;
            skeleton.B = color.b;
            skeleton.A = color.a;
        }

        private void ResetHitFlash()
        {
            _flashVersion++;

            if (_hasFlashRestoreColor && skeletonAnimation?.Skeleton != null)
                SetSkeletonColor(skeletonAnimation.Skeleton, _flashRestoreColor);

            _hasFlashRestoreColor = false;
        }

        private void OnDisable()
        {
            _activeMotionTween?.Kill();
            _activeMotionTween = null;
            RestorePausedMotionAnimation();
            ResetHitFlash();

            _teleportScaleTween?.Kill();
            _teleportScaleTween = null;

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
                    animationName = GetDefaultAttackAnim(weaponType, variant != AttackVariant.B)
                }
            };
        }
    }
}