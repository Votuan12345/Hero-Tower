using System.Collections.Generic;
using System.Threading;
using Cinemachine;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Player;
using Lean.Touch;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Camera
{
    public class CameraController : MonoBehaviour
    {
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
        [SerializeField] private PlayerController player;

        [Header("Pan")]
        [SerializeField] private float panSensitivity = 0.01f;
        [SerializeField] private float returnDuration = 0.2f;
        [SerializeField] private bool returnOnRelease;
        [SerializeField] private float dragThreshold = 10f;
        [SerializeField] private bool invertPan = true;
        [SerializeField] private bool blockPanOverGui;
        [SerializeField] private float maxPanDistance;

        [Header("Pan Bounds")]
        [SerializeField] private bool usePanBounds;
        [SerializeField] private Rect panBoundsWorld = new(-5f, -5f, 10f, 10f);

        [Header("Zoom")]
        [SerializeField] private bool enablePinchZoom = true;
        [SerializeField] private float minOrthographicSize = 4f;
        [SerializeField] private float maxOrthographicSize = 8f;
        [SerializeField] private float defaultOrthographicSize;
        [SerializeField, Range(0.1f, 3f)] private float zoomSensitivity = 1f;
        [SerializeField] private float mouseWheelZoomSensitivity = 0.1f;

        [Header("Focus")]
        [SerializeField] private CameraMoveFocusMode moveFocusMode = CameraMoveFocusMode.KeepOffset;
        [SerializeField] private float focusDuration = 0.25f;
        [SerializeField] private Ease focusEase = Ease.OutCubic;

        [Header("Intro")]
        [SerializeField] private float introMoveSpeed = 0.65f;
        [SerializeField] private PathType introPathType = PathType.CatmullRom;
        [SerializeField] private Ease introEase = Ease.InOutCubic;

        [Header("VFX")] 
        [SerializeField] private ParticleSystem touchVFX;
        
        private CameraState _state = CameraState.Following;
        private LeanFinger _activeFinger;
        private float _accumulatedDrag;
        private Tween _returnTween;
        private UnityEngine.Camera _mainCamera;
        private bool _inputEnabled = true;
        private Vector3 _followLocalPosition;
        
        private Transform Anchor => cameraAnchor != null ? cameraAnchor : transform;
        private const float DefaultPanSensitivity = 0.01f;

        private void Awake()
        {
            _mainCamera = UnityEngine.Camera.main;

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
            NormalizeZoomLimits();
            
            if(touchVFX != null && touchVFX.isPlaying) touchVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void OnEnable()
        {
            LeanTouch.OnFingerDown += HandleFingerDown;
            LeanTouch.OnFingerUpdate += HandleFingerUpdate;
            LeanTouch.OnFingerUp += HandleFingerUp;

            SubscribePlayerEvents();
        }

        private void OnDisable()
        {
            LeanTouch.OnFingerDown -= HandleFingerDown;
            LeanTouch.OnFingerUpdate -= HandleFingerUpdate;
            LeanTouch.OnFingerUp -= HandleFingerUp;
            UnsubscribePlayerEvents();

            _returnTween?.Kill();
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
            if (!_inputEnabled) return;
            if (_activeFinger != null) return;
            if (blockPanOverGui && (finger.StartedOverGui || finger.IsOverGui)) return;

            Vector3 wp = finger.GetWorldPosition(10f, _mainCamera);
            if (touchVFX != null)
            {
                if(touchVFX.isPlaying) touchVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                
                touchVFX.transform.position = wp;
                touchVFX.Play(true);
            }
            
            _activeFinger = finger;
            _accumulatedDrag = 0f;
            
            if (_state == CameraState.Returning)
            {
                _returnTween?.Kill();
                _state = CameraState.Following;
            }
        }

        private void HandleFingerUpdate(LeanFinger finger)
        {
            if (!_inputEnabled) return;
            if (finger != _activeFinger) return;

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
                _returnTween?.Kill();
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
            ApplyPanClamp();
        }

        private void HandleFingerUp(LeanFinger finger)
        {
            if (!_inputEnabled) return;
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
        }

        private void HandleZoom()
        {
            if (!_inputEnabled) return;
            if (!enablePinchZoom || virtualCamera == null) return;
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
            var size = virtualCamera.m_Lens.OrthographicSize * zoomRatio;
            virtualCamera.m_Lens.OrthographicSize = Mathf.Clamp(size, minOrthographicSize, maxOrthographicSize);
            virtualCamera.PreviousStateIsValid = false;
        }

        private void StartFocusTween(float duration)
        {
            _returnTween?.Kill();
            _state = CameraState.Returning;

            if (duration <= 0f)
            {
                Anchor.localPosition = _followLocalPosition;
                _state = CameraState.Following;
                InvalidateVirtualCamera();
                return;
            }

            _returnTween = Anchor
                .DOLocalMove(_followLocalPosition, duration)
                .SetEase(focusEase)
                .OnComplete(() =>
                {
                    _state = CameraState.Following;
                    InvalidateVirtualCamera();
                });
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

        private void ApplyPanClamp()
        {
            if (usePanBounds)
            {
                var worldPosition = Anchor.position;
                var clampedWorldPosition = new Vector3(
                    Mathf.Clamp(worldPosition.x, panBoundsWorld.xMin, panBoundsWorld.xMax),
                    Mathf.Clamp(worldPosition.y, panBoundsWorld.yMin, panBoundsWorld.yMax),
                    worldPosition.z);

                if ((worldPosition - clampedWorldPosition).sqrMagnitude > 0.000001f)
                {
                    Anchor.position = clampedWorldPosition;
                    InvalidateVirtualCamera();
                }

                return;
            }

            if (maxPanDistance <= 0f) return;

            var localPosition = Anchor.localPosition;
            var offset = localPosition - _followLocalPosition;
            var flat = new Vector2(offset.x, offset.y);
            if (flat.sqrMagnitude <= maxPanDistance * maxPanDistance) return;

            flat = flat.normalized * maxPanDistance;
            Anchor.localPosition = new Vector3(
                _followLocalPosition.x + flat.x,
                _followLocalPosition.y + flat.y,
                localPosition.z);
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

        private void InvalidateVirtualCamera()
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
        public void PlayShake(float force = 1f)
        {
            if (impulseSource == null)
                return;

            impulseSource.GenerateImpulse(force);
        }

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
            if (enabled) return;

            CancelActivePan();
        }

        public void SetPanBounds(bool enabled, Rect bounds)
        {
            usePanBounds = enabled;
            panBoundsWorld = NormalizeRect(bounds);

            if (usePanBounds)
                ApplyPanClamp();
        }

        public async UniTask PlayIntroPathAsync(IReadOnlyList<Transform> targets, CancellationToken token)
        {
            _activeFinger = null;
            _returnTween?.Kill();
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

            await _returnTween.ToUniTask(cancellationToken: token);
            _state = CameraState.Following;

            InvalidateVirtualCamera();
        }

        [Button("Focus Player")]
        public void FocusPlayer()
        {
            _returnTween?.Kill();
            _activeFinger = null;
            StartFocusTween(focusDuration);
        }

        [Button("Reset Camera")]
        public void ResetCamera()
        {
            _returnTween?.Kill();
            _activeFinger = null;
            _state = CameraState.Following;
            Anchor.localPosition = _followLocalPosition;
            ApplyPanClamp();

            if (virtualCamera != null)
            {
                virtualCamera.m_Lens.OrthographicSize = GetDefaultOrthographicSize();
                virtualCamera.PreviousStateIsValid = false;
            }
        }

        public void SnapToFollowTarget()
        {
            _returnTween?.Kill();
            _activeFinger = null;
            StartFocusTween(0f);
        }

        public void NotifyPlayerMoveStarted()
        {
            if (moveFocusMode == CameraMoveFocusMode.FocusOnMoveStart)
                FocusPlayer();
        }

        public void NotifyPlayerMoveCompleted()
        {
            if (moveFocusMode == CameraMoveFocusMode.FocusOnMoveEnd)
                FocusPlayer();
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
