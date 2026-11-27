using Cinemachine;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Player;
using HeroTower.Shared;
using Lean.Touch;
using Sirenix.OdinInspector;
using Sirenix.Utilities;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace HeroTower.Camera
{
    public class CameraController : MonoBehaviour
    {
        public enum CameraInputMode
        {
            Disabled,
            PanOnly,
            ZoomOnly,
            PanAndZoom
        }

        public enum CameraMoveFocusMode
        {
            KeepOffset,
            FocusOnMoveStart,
            FocusOnMoveEnd
        }

        private enum CameraState
        {
            Following,
            Panning,
            Returning
        }

        [Header("References")]
        [SerializeField] private Transform cameraAnchor;
        [SerializeField] private CinemachineVirtualCamera virtualCamera;
        [SerializeField] private CinemachineImpulseSource impulseSource;
        [SerializeField] private CameraShakeProfileDatabaseSO shakeProfileDatabase;
        [SerializeField] private PlayerController player;

        [Header("Pan")]
        [SerializeField] private float panSensitivity = 0.01f;
        [SerializeField] private float returnDuration = 0.2f;
        [SerializeField] private bool returnOnRelease;
        [SerializeField] private float dragThreshold = 10f;
        [SerializeField] private bool invertPan = true;
        [SerializeField] private bool blockPanOverGui;

        [Header("Pan Bounds")]
        [SerializeField] private float limitX = 100f;
        [SerializeField] private float limitY = 80f;

        [Header("Zoom")]
        [SerializeField] private bool enablePinchZoom = true;
        [SerializeField] private bool zoomToPinchPoint = true;
        [SerializeField] private float minOrthographicSize = 4f;
        [SerializeField] private float maxOrthographicSize = 8f;
        [SerializeField] private float defaultOrthographicSize;
        [SerializeField, Range(0.1f, 3f)] private float zoomSensitivity = 1f;
        [SerializeField] private float mouseWheelZoomSensitivity = 0.1f;

        [Header("Focus")]
        [SerializeField] private CameraMoveFocusMode moveFocusMode = CameraMoveFocusMode.KeepOffset;
        [SerializeField] private float focusMoveSpeed = 20f;
        [SerializeField] private Ease focusEase = Ease.OutCubic;

        [Header("Intro")]
        [SerializeField] private float introMoveSpeed = 0.65f;
        [SerializeField] private PathType introPathType = PathType.CatmullRom;
        [SerializeField] private Ease introEase = Ease.InOutCubic;

        [Header("Intro Zoom")]
        [SerializeField] private bool introZoomEnabled = true;
        [SerializeField, Min(1f)] private float introZoomOutMultiplier = 1.3f;
        [SerializeField, Min(0f)] private float introZoomOutDuration = 0.35f;
        [SerializeField, Min(0f)] private float introZoomInDuration = 0.5f;
        [SerializeField] private Ease introZoomOutEase = Ease.OutSine;
        [SerializeField] private Ease introZoomInEase = Ease.InOutSine;

        [Header("Trigger Focus (Lever -> Door/Fog)")]
        [SerializeField] private float triggerFocusDuration = 0.4f;
        [SerializeField] private float triggerReturnDuration = 0.3f;

        [Header("Goal Zoom (End node / Win)")]
        [SerializeField, Range(0.3f, 1f)] private float endNodeZoomMultiplier = 0.8f;
        [SerializeField, Min(0f)] private float endNodeZoomDuration = 0.6f;
        [SerializeField] private Ease endNodeZoomEase = Ease.OutCubic;
        [SerializeField, Range(0.3f, 1f)] private float winZoomMultiplier = 0.65f;
        [SerializeField, Min(0f)] private float winZoomDuration = 1.2f;
        [SerializeField] private Ease winZoomEase = Ease.InOutSine;
        [SerializeField, Min(0f)] private float goalZoomRestoreDuration = 0.4f;
        [SerializeField] private Ease goalZoomRestoreEase = Ease.InOutSine;

        [Header("Input Lock")]
        [Tooltip("Khoá pan/pinch cả khi camera tự bám player lúc bắt đầu di chuyển (FocusOnMoveStart).")]
        [SerializeField] private bool lockInputDuringFollowTween = true;

        [Header("Teleport")]
        [SerializeField] private bool useTeleportCameraPan = false; 
        [SerializeField] private float teleportPanDuration = 0.5f;

        [Header("VFX")]
        [SerializeField] private ParticleSystem touchVFX;

        public event System.Action<float> PanApplied;
        public event System.Action<float> ZoomApplied;

        private CameraState _state = CameraState.Following;
        private LeanFinger _activeFinger;
        private float _accumulatedDrag;
        private Tween _returnTween;
        private Tween _zoomTween;
        private UnityEngine.Camera _mainCamera;
        private CameraInputMode _inputMode = CameraInputMode.PanAndZoom;
        private Vector3 _followLocalPosition;
        private float _halfScreenHeight;
        private float _halfScreenWidth;
        private float _anchorLimtX = 0f;
        private float _anchorLimitY = 0f;
        private CinemachineFramingTransposer _framingTransposer;
        private Vector3 _originalTrackedObjectOffset;
        private bool _returnTweenIsAutoFollow;
        private float _goalZoomBaseSize;
        private float _skillZoomBaseSize;

        private Transform Anchor => cameraAnchor != null ? cameraAnchor : transform;
        private const float DefaultPanSensitivity = 0.01f;
        private bool CanPan => _inputMode is CameraInputMode.PanOnly or CameraInputMode.PanAndZoom;
        private bool CanZoom => _inputMode is CameraInputMode.ZoomOnly or CameraInputMode.PanAndZoom;
        private bool IsUserControllingCamera =>
            _activeFinger != null || GetActiveTouchFingerCount() >= 2;

        // Camera đang tự chạy tween (focus / zoom / intro) → bỏ qua pan/pinch để chạm màn hình không cắt ngang tween.
        private bool IsInputBlockedByTween =>
            (_zoomTween != null && _zoomTween.IsActive())
            || (_returnTween != null && _returnTween.IsActive()
                && (!_returnTweenIsAutoFollow || lockInputDuringFollowTween));

        private const float IntroSnapDistanceEpsilon = 0.01f;

        public Vector3 AnchorWorldPosition => Anchor.position;
        public Vector3 ViewCenter => _mainCamera != null ? _mainCamera.transform.position : Anchor.position;

        private void Awake()
        {
            _mainCamera = UnityEngine.Camera.main;

            UpdateAnchorLimits(_mainCamera?.orthographicSize ?? 60);

            if (cameraAnchor == null)
            {
                var childAnchor = transform.Find("CameraAnchor");
                if (childAnchor != null)
                    cameraAnchor = childAnchor;
            }

            if (virtualCamera == null)
                virtualCamera = FindFirstObjectByType<CinemachineVirtualCamera>();

            if (player == null)
                player = GetComponentInParent<PlayerController>();

            _followLocalPosition = Anchor.localPosition;
            _framingTransposer = virtualCamera.GetCinemachineComponent<CinemachineFramingTransposer>();

            _originalTrackedObjectOffset = _framingTransposer.m_TrackedObjectOffset;

            NormalizeZoomLimits();

            if (touchVFX != null && touchVFX.isPlaying) touchVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void OnEnable()
        {
            LeanTouch.OnFingerDown += HandleFingerDown;
            LeanTouch.OnFingerUpdate += HandleFingerUpdate;
            LeanTouch.OnFingerUp += HandleFingerUp;
            EventBus<CameraShakeRequestedEvent>.Subscribe(HandleShakeRequested);

            SubscribePlayerEvents();
        }

        private void HandleShakeRequested(CameraShakeRequestedEvent evt) => PlayShake(evt.Type);

        private void OnDisable()
        {
            LeanTouch.OnFingerDown -= HandleFingerDown;
            LeanTouch.OnFingerUpdate -= HandleFingerUpdate;
            LeanTouch.OnFingerUp -= HandleFingerUp;
            EventBus<CameraShakeRequestedEvent>.Unsubscribe(HandleShakeRequested);
            UnsubscribePlayerEvents();

            KillReturnTween();
            _activeFinger = null;
        }

        private void SubscribePlayerEvents()
        {
            if (player == null) return;

            player.MovementStarted += NotifyPlayerMoveStarted;
            player.MovementCompleted += NotifyPlayerMoveCompleted;
        }

        private void UnsubscribePlayerEvents()
        {
            if (player == null) return;

            player.MovementStarted -= NotifyPlayerMoveStarted;
            player.MovementCompleted -= NotifyPlayerMoveCompleted;
        }

        private void LateUpdate()
        {
            HandleZoom();
        }

        private void HandleFingerDown(LeanFinger finger)
        {
            if (!CanPan) return;
            if (_activeFinger != null) return;
            if (blockPanOverGui && (finger.StartedOverGui || finger.IsOverGui)) return;

            Vector3 wp = finger.GetWorldPosition(10f, _mainCamera);
            if (touchVFX != null)
            {
                if (touchVFX.isPlaying) touchVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                touchVFX.transform.position = wp;
                touchVFX.Play(true);
            }

            if (IsInputBlockedByTween) return;

            _activeFinger = finger;
            _accumulatedDrag = 0f;

            if (_state == CameraState.Returning)
            {
                KillReturnTween();
                _state = CameraState.Following;
            }
        }

        private void HandleFingerUpdate(LeanFinger finger)
        {
            if (!CanPan) return;
            if (finger != _activeFinger) return;
            if (IsInputBlockedByTween)
            {
                CancelActivePan();
                return;
            }

            if (HasOtherActiveFinger(finger))
            {
                CancelActivePan();
                return;
            }

            var frameDelta = finger.ScreenDelta;
            _accumulatedDrag += frameDelta.magnitude;
            if (_state == CameraState.Following && _accumulatedDrag <= dragThreshold)
                return;

            if (_state != CameraState.Panning)
            {
                KillReturnTween();
                _state = CameraState.Panning;
            }

            var direction = invertPan ? -1f : 1f;
            if (_mainCamera == null)
                _mainCamera = UnityEngine.Camera.main;

            if (_mainCamera == null) return;

            float pixelToWorld = (_mainCamera.orthographicSize * 2f) / Screen.height;
            float sensitivityMultiplier = panSensitivity / DefaultPanSensitivity;
            var panDelta = new Vector3(frameDelta.x, frameDelta.y, 0f) * pixelToWorld * sensitivityMultiplier * direction;

            Anchor.localPosition += panDelta;
            PanAnchor();
            PanApplied?.Invoke(frameDelta.magnitude);
        }

        private void HandleFingerUp(LeanFinger finger)
        {
            if (!CanPan) return;
            if (finger != _activeFinger) return;

            _activeFinger = null;

            if (_state != CameraState.Panning)
                return;

            if (!returnOnRelease)
            {
                _state = CameraState.Following;
                return;
            }

            StartFocusTween(returnDuration);
            _returnTweenIsAutoFollow = true;
        }

        public void PanAnchor()
        {
            var offset = _framingTransposer != null ? _framingTransposer.m_TrackedObjectOffset : Vector3.zero;
            Vector3 framedPos = Anchor.position + offset;

            framedPos.x = Mathf.Clamp(framedPos.x, -_anchorLimtX, _anchorLimtX);
            framedPos.y = Mathf.Clamp(framedPos.y, -_anchorLimitY, _anchorLimitY);

            Anchor.position = framedPos - offset;
        }

        private void ApplyZoomPivotOffset(Vector2 pivotScreen, float oldSize, float newSize)
        {
            if (oldSize <= 0f || Screen.height <= 0) return;

            if (_state == CameraState.Returning)
            {
                KillReturnTween();
                _state = CameraState.Following;
            }

            var screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var unitsPerPixel = (oldSize * 2f) / Screen.height;
            var pivotOffsetWorld = (Vector3)((pivotScreen - screenCenter) * unitsPerPixel);

            Anchor.position += pivotOffsetWorld * (1f - newSize / oldSize);
        }

        private void HandleZoom()
        {
            if (!CanZoom) return;
            if (!enablePinchZoom || virtualCamera == null) return;
            if (IsInputBlockedByTween) return;
            NormalizeZoomLimits();

            var touchFingerCount = GetActiveTouchFingerCount();
            var hasMultiTouch = touchFingerCount >= 2;
            var hasMouseWheel = Mathf.Abs(Input.mouseScrollDelta.y) > 0f;
            if (!hasMultiTouch && !hasMouseWheel) return;

            if (hasMultiTouch)
                CancelActivePan();

            var pinchRatio = LeanGesture.GetPinchRatio(mouseWheelZoomSensitivity);
            if (Mathf.Approximately(pinchRatio, 1f)) return;

            var zoomRatio = Mathf.Lerp(1f, pinchRatio, zoomSensitivity);
            var oldSize = virtualCamera.m_Lens.OrthographicSize;
            var size = oldSize * zoomRatio;
            var newSize = Mathf.Clamp(size, minOrthographicSize, maxOrthographicSize);
            if (Mathf.Approximately(oldSize, newSize)) return;

            virtualCamera.m_Lens.OrthographicSize = newSize;
            virtualCamera.PreviousStateIsValid = false;
            ZoomApplied?.Invoke(Mathf.Abs(newSize - oldSize));

            UpdateAnchorLimits(newSize);

            if (zoomToPinchPoint)
            {
                var pivotScreen = hasMultiTouch ? LeanGesture.GetScreenCenter() : (Vector2)Input.mousePosition;
                ApplyZoomPivotOffset(pivotScreen, oldSize, newSize);
            }

            if (_state != CameraState.Returning)
                PanAnchor();
        }

        private void UpdateAnchorLimits(float orthographicSize)
        {
            _halfScreenHeight = orthographicSize;
            _halfScreenWidth = orthographicSize * _mainCamera.aspect;

            _anchorLimtX = limitX - _halfScreenWidth;
            _anchorLimitY = limitY - _halfScreenHeight;
        }

        private void StartFocusTweenSpeedBased(float speed)
        {
            KillReturnTween();
            _state = CameraState.Returning;

            if (speed <= 0f || Anchor.localPosition == _followLocalPosition)
            {
                Anchor.localPosition = _followLocalPosition;
                _state = CameraState.Following;
                InvalidateVirtualCamera();
                PanAnchor();
                return;
            }

            _returnTween = Anchor
                .DOLocalMove(_followLocalPosition, speed)
                .SetSpeedBased()
                .SetEase(focusEase)
                .OnComplete(() =>
                {
                    _returnTween = null;
                    _state = CameraState.Following;
                    InvalidateVirtualCamera();
                    PanAnchor();
                });
        }

        private void StartFocusTween(float duration)
        {
            KillReturnTween();
            _state = CameraState.Returning;

            if (duration <= 0f)
            {
                Anchor.localPosition = _followLocalPosition;
                _state = CameraState.Following;
                InvalidateVirtualCamera();
                PanAnchor();
                return;
            }

            _returnTween = Anchor
                .DOLocalMove(_followLocalPosition, duration)
                .SetEase(focusEase)
                .OnComplete(() =>
                {
                    _returnTween = null;
                    _state = CameraState.Following;
                    InvalidateVirtualCamera();
                    PanAnchor();
                });
        }

        private void KillReturnTween()
        {
            if (_returnTween != null && _returnTween.IsActive())
                _returnTween.Kill();

            _returnTween = null;
            _returnTweenIsAutoFollow = false;
        }

        private async UniTask TweenOrthographicSizeAsync(float targetSize, float duration, float delay, Ease ease, CancellationToken token)
        {
            KillZoomTween();

            if (duration <= 0f && delay <= 0f)
            {
                ApplyOrthographicSize(targetSize);
                return;
            }

            _zoomTween = DOTween.To(
                    () => virtualCamera.m_Lens.OrthographicSize,
                    size => virtualCamera.m_Lens.OrthographicSize = size,
                    targetSize,
                    duration)
                .SetDelay(delay)
                .SetEase(ease);

            await _zoomTween.ToUniTask(TweenCancelBehaviour.CancelAwait, cancellationToken: token);
            _zoomTween = null;
        }

        private void ApplyOrthographicSize(float size)
        {
            if (virtualCamera == null) return;

            virtualCamera.m_Lens.OrthographicSize = size;
            UpdateAnchorLimits(size);
        }

        private void KillZoomTween()
        {
            if (_zoomTween != null && _zoomTween.IsActive())
                _zoomTween.Kill();

            _zoomTween = null;
        }

        private void CancelActivePan()
        {
            _activeFinger = null;
            if (_state == CameraState.Panning)
                _state = CameraState.Following;
        }

        private static bool HasOtherActiveFinger(LeanFinger activeFinger)
        {
            if (activeFinger == null || activeFinger.Index < 0)
                return false;

            foreach (var finger in LeanTouch.Fingers)
            {
                if (finger == null) continue;
                if (finger == activeFinger) continue;
                if (finger.Index < 0) continue;
                if (!finger.Set) continue;
                if (finger.StartedOverGui) continue;

                return true;
            }

            return false;
        }

        private static int GetActiveTouchFingerCount()
        {
            var count = 0;
            foreach (var finger in LeanTouch.Fingers)
            {
                if (finger == null) continue;
                if (finger.Index < 0) continue;
                if (!finger.Set) continue;
                if (finger.StartedOverGui) continue;

                count++;
            }

            return count;
        }

        private void NormalizeZoomLimits()
        {
            if (minOrthographicSize <= 0f)
                minOrthographicSize = 0.1f;

            if (maxOrthographicSize < minOrthographicSize)
                maxOrthographicSize = minOrthographicSize;
        }

        private float GetDefaultOrthographicSize()
        {
            NormalizeZoomLimits();
            return defaultOrthographicSize > 0f
                ? Mathf.Clamp(defaultOrthographicSize, minOrthographicSize, maxOrthographicSize)
                : minOrthographicSize;
        }

        public void InvalidateVirtualCamera()
        {
            if (virtualCamera != null)
                virtualCamera.PreviousStateIsValid = false;
        }

        private Vector3 GetAnchorLocalPositionForWorld(Vector3 worldPosition)
        {
            var parent = Anchor.parent != null ? Anchor.parent : player != null ? player.transform : null;
            var local = parent != null
                ? parent.InverseTransformPoint(worldPosition)
                : worldPosition;
            local += _followLocalPosition;
            local.z = _followLocalPosition.z;
            return local;
        }

        [Button("Play Shake")]
        public void PlayShake(CameraShakeType shakeType)
        {
            if (shakeType == CameraShakeType.None) return;
            if (impulseSource == null) return;

            var profile = shakeProfileDatabase != null ? shakeProfileDatabase.GetProfile(shakeType) : null;
            if (profile == null) return;

            impulseSource.m_ImpulseDefinition.m_ImpulseShape = profile.shape;
            impulseSource.m_ImpulseDefinition.m_ImpulseDuration = profile.duration;
            impulseSource.GenerateImpulseWithVelocity(profile.velocity);
        }

        public void SetInputEnabled(bool enabled)
        {
            SetInputMode(enabled ? CameraInputMode.PanAndZoom : CameraInputMode.Disabled);
        }

        public void SetInputMode(CameraInputMode inputMode)
        {
            _inputMode = inputMode;
            if (inputMode is CameraInputMode.PanOnly or CameraInputMode.PanAndZoom) return;

            CancelActivePan();
        }

        public async UniTask PlayIntroPathAsync(IReadOnlyList<Transform> targets, CancellationToken token)
        {
            _activeFinger = null;
            KillReturnTween();
            _state = CameraState.Returning;

            var path = new List<Vector3>();
            if (targets != null)
            {
                foreach (var target in targets)
                {
                    if (target == null) continue;

                    path.Add(GetAnchorLocalPositionForWorld(target.position));
                }
            }

            if (path.Count == 0)
            {
                _state = CameraState.Following;
                return;
            }

            InvalidateVirtualCamera();

            if (path.Count == 1 && Vector3.Distance(Anchor.localPosition, path[0]) <= IntroSnapDistanceEpsilon)
            {
                Anchor.localPosition = path[0];
                _state = CameraState.Following;
                InvalidateVirtualCamera();
                return;
            }

            if (path.Count == 1)
            {
                _returnTween = Anchor
                    .DOLocalMove(path[0], introMoveSpeed)
                    .SetSpeedBased()
                    .SetEase(introEase);
            }
            else
            {
                _returnTween = Anchor
                    .DOLocalPath(path.ToArray(), introMoveSpeed, introPathType)
                    .SetSpeedBased()
                    .SetEase(introEase);
            }

            await _returnTween.ToUniTask(
                TweenCancelBehaviour.CancelAwait,
                cancellationToken: token);
            _returnTween = null;
            _state = CameraState.Following;

            InvalidateVirtualCamera();
        }

        public async UniTask PlayIntroReturnToFollowTargetAsync(CancellationToken token)
        {
            _activeFinger = null;
            KillReturnTween();
            KillZoomTween();
            _state = CameraState.Returning;

            InvalidateVirtualCamera();

            var useZoom = introZoomEnabled && virtualCamera != null;
            var baseSize = useZoom ? virtualCamera.m_Lens.OrthographicSize : 0f;

            try
            {
                if (useZoom && introZoomOutMultiplier > 1f)
                    await TweenOrthographicSizeAsync(baseSize * introZoomOutMultiplier, introZoomOutDuration, 0f, introZoomOutEase, token);

                var distance = Vector3.Distance(Anchor.localPosition, _followLocalPosition);
                var moveDuration = introMoveSpeed > 0f ? distance / introMoveSpeed : 0f; 

                UniTask moveTask;
                if (moveDuration <= 0f)
                {
                    Anchor.localPosition = _followLocalPosition;
                    moveTask = UniTask.CompletedTask;
                }
                else
                {
                    _returnTween = Anchor
                        .DOLocalMove(_followLocalPosition, moveDuration)
                        .SetEase(introEase);
                    moveTask = _returnTween.ToUniTask(TweenCancelBehaviour.CancelAwait, cancellationToken: token);
                }

                var zoomInTask = UniTask.CompletedTask;
                if (useZoom)
                {
                    var zoomInDelay = Mathf.Max(0f, moveDuration - introZoomInDuration); 
                    zoomInTask = TweenOrthographicSizeAsync(baseSize, introZoomInDuration, zoomInDelay, introZoomInEase, token);
                }

                await UniTask.WhenAll(moveTask, zoomInTask);
            }
            catch (OperationCanceledException)
            {
                if (useZoom)
                {
                    KillZoomTween();
                    ApplyOrthographicSize(baseSize);
                }
                throw;
            }

            _returnTween = null;
            _zoomTween = null;
            _state = CameraState.Following;

            if (useZoom)
                ApplyOrthographicSize(baseSize);

            InvalidateVirtualCamera();
        }

        public UniTask FocusWorldPositionAsync(Vector3 worldPosition, float duration, CancellationToken token) =>
            FocusWorldPositionAsync(worldPosition, duration, focusEase, token);

        public async UniTask FocusWorldPositionAsync(Vector3 worldPosition, float duration, Ease ease, CancellationToken token)
        {
            _activeFinger = null;
            KillReturnTween();
            _state = CameraState.Returning;

            var targetLocalPosition = GetAnchorLocalPositionForWorld(worldPosition);
            if (duration <= 0f)
            {
                Anchor.localPosition = targetLocalPosition;
                _state = CameraState.Following;
                InvalidateVirtualCamera();
                return;
            }

            InvalidateVirtualCamera();

            _returnTween = Anchor
                .DOLocalMove(targetLocalPosition, duration)
                .SetEase(ease);

            await _returnTween.ToUniTask(
                TweenCancelBehaviour.CancelAwait,
                cancellationToken: token);
            _returnTween = null;
            _state = CameraState.Following;

            InvalidateVirtualCamera();
        }

        public UniTask FocusWorldPositionAsync(Vector3 worldPosition, CancellationToken token) =>
            FocusWorldPositionAsync(worldPosition, triggerFocusDuration, token);

        public UniTask ReturnToFollowAsync(float duration, CancellationToken token) =>
            ReturnToFollowAsync(duration, focusEase, token);

        public async UniTask ReturnToFollowAsync(float duration, Ease ease, CancellationToken token)
        {
            _activeFinger = null;
            KillReturnTween();
            _state = CameraState.Returning;

            if (duration <= 0f)
            {
                Anchor.localPosition = _followLocalPosition;
                _state = CameraState.Following;
                InvalidateVirtualCamera();
                return;
            }

            InvalidateVirtualCamera();

            _returnTween = Anchor
                .DOLocalMove(_followLocalPosition, duration)
                .SetEase(ease);

            await _returnTween.ToUniTask(
                TweenCancelBehaviour.CancelAwait,
                cancellationToken: token);
            _returnTween = null;
            _state = CameraState.Following;

            InvalidateVirtualCamera();
        }

        public UniTask ReturnToFollowAsync(CancellationToken token) =>
            ReturnToFollowAsync(triggerReturnDuration, token);

        // Zoom tạm cho skill (pet...): multiplier so với size lúc bắt đầu zoom; RestoreZoomAsync trả về size đó.
        public async UniTask ZoomToAsync(float multiplier, float duration, Ease ease, CancellationToken token)
        {
            if (virtualCamera == null) return;

            if (_skillZoomBaseSize <= 0f)
                _skillZoomBaseSize = virtualCamera.m_Lens.OrthographicSize;

            var targetSize = _skillZoomBaseSize * multiplier;
            await TweenOrthographicSizeAsync(targetSize, duration, 0f, ease, token);
            ApplyOrthographicSize(targetSize);
        }

        public async UniTask RestoreZoomAsync(float duration, Ease ease, CancellationToken token)
        {
            if (_skillZoomBaseSize <= 0f || virtualCamera == null) return;

            var baseSize = _skillZoomBaseSize;
            await TweenOrthographicSizeAsync(baseSize, duration, 0f, ease, token);
            ApplyOrthographicSize(baseSize);
            _skillZoomBaseSize = 0f;
        }

        public UniTask PlayGoalNodeZoomAsync(Vector3 focusWorldPosition, CancellationToken token) =>
            GoalZoomAsync(GetAnchorLocalPositionForWorld(focusWorldPosition), endNodeZoomMultiplier,
                endNodeZoomDuration, endNodeZoomEase, token);

        public UniTask PlayWinZoomAsync(CancellationToken token) =>
            GoalZoomAsync(_followLocalPosition, winZoomMultiplier, winZoomDuration, winZoomEase, token);

        // Chỉ trả size; vị trí do flow focus chạy song song (vd. lia tới cửa thoát phase) tự lo.
        public async UniTask RestoreGoalZoomAsync(CancellationToken token)
        {
            if (_goalZoomBaseSize <= 0f || virtualCamera == null) return;

            var baseSize = _goalZoomBaseSize;
            await TweenOrthographicSizeAsync(baseSize, goalZoomRestoreDuration, 0f, goalZoomRestoreEase, token);
            ApplyOrthographicSize(baseSize);
            _goalZoomBaseSize = 0f;
            InvalidateVirtualCamera();
        }

        // Đích zoom tính theo minOrthographicSize (mức gần nhất người chơi pinch được) để mọi người thấy cùng khung hình;
        // _goalZoomBaseSize giữ size người chơi đang để, chỉ dùng khi Restore.
        private async UniTask GoalZoomAsync(Vector3 targetLocalPosition, float multiplier, float duration, Ease ease,
            CancellationToken token)
        {
            if (virtualCamera == null) return;

            _activeFinger = null;
            KillReturnTween();
            _state = CameraState.Returning;

            if (_goalZoomBaseSize <= 0f)
                _goalZoomBaseSize = virtualCamera.m_Lens.OrthographicSize;

            NormalizeZoomLimits();
            var targetSize = minOrthographicSize * multiplier;
            InvalidateVirtualCamera();

            try
            {
                if (duration <= 0f)
                {
                    Anchor.localPosition = targetLocalPosition;
                    ApplyOrthographicSize(targetSize);
                    return;
                }

                _returnTween = Anchor
                    .DOLocalMove(targetLocalPosition, duration)
                    .SetEase(ease);

                await UniTask.WhenAll(
                    _returnTween.ToUniTask(TweenCancelBehaviour.KillAndCancelAwait, cancellationToken: token),
                    TweenOrthographicSizeAsync(targetSize, duration, 0f, ease, token));

                ApplyOrthographicSize(targetSize);
            }
            finally
            {
                _returnTween = null;
                _state = CameraState.Following;
                InvalidateVirtualCamera();
            }
        }

        [Button("Focus Player")]
        public void FocusPlayer()
        {
            KillReturnTween();
            _activeFinger = null;
            StartFocusTweenSpeedBased(focusMoveSpeed);
        }

        [Button("Reset Camera")]
        public void ResetCamera()
        {
            KillReturnTween();
            KillZoomTween();
            _goalZoomBaseSize = 0f;
            _skillZoomBaseSize = 0f;
            _activeFinger = null;
            _state = CameraState.Following;
            Anchor.localPosition = _followLocalPosition;

            if (virtualCamera != null)
            {
                var size = GetDefaultOrthographicSize();
                virtualCamera.m_Lens.OrthographicSize = size;
                virtualCamera.PreviousStateIsValid = false;
                UpdateAnchorLimits(size);
            }

            if (_framingTransposer != null)
            {
                _framingTransposer.m_TrackedObjectOffset = _originalTrackedObjectOffset;
            }
        }

        public void ResetCameraToWorldPosition(Vector3 worldPosition)
        {
            ResetCamera();
            Anchor.localPosition = GetAnchorLocalPositionForWorld(worldPosition);
            InvalidateVirtualCamera();
        }

        public void SnapToFollowTarget()
        {
            KillReturnTween();
            _activeFinger = null;
            StartFocusTween(0f);
        }

        public void NotifyPlayerMoveStarted()
        {
            if (moveFocusMode == CameraMoveFocusMode.FocusOnMoveStart)
                TryAutoFocusPlayer();
        }

        public void NotifyPlayerMoveCompleted()
        {
            if (moveFocusMode == CameraMoveFocusMode.FocusOnMoveEnd)
                TryAutoFocusPlayer();
        }

        private void TryAutoFocusPlayer()
        {
            if (IsUserControllingCamera) return;

            StartFocusTweenSpeedBased(focusMoveSpeed);
            _returnTweenIsAutoFollow = true;
        }

        public void NotifyTargetWarped(Vector3 delta)
        {
            virtualCamera?.OnTargetObjectWarped(cameraAnchor, delta);
        }

        public void HandleTeleportCameraTransition(Vector3 fromWorldPosition, CancellationToken token)
        {
            if (useTeleportCameraPan)
                PlayTeleportPanAsync(fromWorldPosition, teleportPanDuration, token).Forget();
            else
                InvalidateVirtualCamera(); 
        }

        private async UniTaskVoid PlayTeleportPanAsync(Vector3 fromWorldPosition, float duration, CancellationToken token)
        {
            _activeFinger = null;
            KillReturnTween();

            Anchor.localPosition = GetAnchorLocalPositionForWorld(fromWorldPosition);
            _state = CameraState.Returning;

            if (duration <= 0f)
            {
                Anchor.localPosition = _followLocalPosition;
                _state = CameraState.Following;
                InvalidateVirtualCamera();
                PanAnchor();
                return;
            }

            _returnTween = Anchor
                .DOLocalMove(_followLocalPosition, duration)
                .SetEase(focusEase);

            try
            {
                await _returnTween.ToUniTask(TweenCancelBehaviour.CancelAwait, cancellationToken: token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            _returnTween = null;
            _state = CameraState.Following;
            InvalidateVirtualCamera();
            PanAnchor();
        }

        [Button]
        private void CheckAnchor()
        {
            Debug.Log($"Anchor: {Anchor}, LocalPosition: {Anchor.localPosition}");
        }

        private static Rect NormalizeRect(Rect rect)
        {
            if (rect.width < 0f)
            {
                rect.x += rect.width;
                rect.width = -rect.width;
            }

            if (rect.height < 0f)
            {
                rect.y += rect.height;
                rect.height = -rect.height;
            }

            return rect;
        }
    }
}
