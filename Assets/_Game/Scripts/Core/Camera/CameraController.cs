using Cinemachine;
using DG.Tweening;
using Lean.Touch;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Camera
{
    public class CameraController : MonoBehaviour
    {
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

        [Header("Pan")]
        [SerializeField] private float panSensitivity = 0.01f;
        [SerializeField] private float returnDuration = 0.2f;
        [SerializeField] private float dragThreshold = 10f;
        [SerializeField] private bool invertPan = true;
        
        private CameraState _state = CameraState.Following;
        private LeanFinger _activeFinger;
        private Vector2 _startScreenPosition;
        private Vector2 _lastScreenPosition;
        private float _accumulatedDrag;
        private Tween _returnTween;
        private UnityEngine.Camera _mainCamera;
        
        private Transform Anchor => cameraAnchor != null ? cameraAnchor : transform;
        private const float DefaultPanSensitivity = 0.01f;

        private void Awake()
        {
            if (cameraAnchor == null)
            {
                var childAnchor = transform.Find("CameraAnchor");
                if (childAnchor != null)
                    cameraAnchor = childAnchor;
            }

            if (virtualCamera == null)
                virtualCamera = FindFirstObjectByType<CinemachineVirtualCamera>();
        }

        private void OnEnable()
        {
            LeanTouch.OnFingerDown += HandleFingerDown;
            LeanTouch.OnFingerUpdate += HandleFingerUpdate;
            LeanTouch.OnFingerUp += HandleFingerUp;
        }

        private void OnDisable()
        {
            LeanTouch.OnFingerDown -= HandleFingerDown;
            LeanTouch.OnFingerUpdate -= HandleFingerUpdate;
            LeanTouch.OnFingerUp -= HandleFingerUp;

            _returnTween?.Kill();
            _activeFinger = null;
        }

        private void LateUpdate()
        {
            if (_state == CameraState.Following)
                Anchor.localPosition = Vector3.zero;
        }

        private void HandleFingerDown(LeanFinger finger)
        {
            if (_activeFinger != null || finger.IsOverGui) return;
            
            _activeFinger = finger;
            _startScreenPosition = finger.ScreenPosition;
            _lastScreenPosition = finger.ScreenPosition;
            _accumulatedDrag = 0f;
            
            if (_state == CameraState.Returning)
            {
                _returnTween?.Kill();
                _state = CameraState.Following;
            }
        }

        private void HandleFingerUpdate(LeanFinger finger)
        {
            if (finger != _activeFinger) return;

            var currentPosition = finger.ScreenPosition;
            var frameDelta = currentPosition - _lastScreenPosition;
            _lastScreenPosition = currentPosition;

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
        }

        private void HandleFingerUp(LeanFinger finger)
        {
            if (finger != _activeFinger) return;

            _activeFinger = null;

            if (_state != CameraState.Panning)
                return;

            _returnTween?.Kill();
            _state = CameraState.Returning;
            _returnTween = Anchor
                .DOLocalMove(Vector3.zero, returnDuration)
                .SetEase(Ease.OutCubic)
                .OnComplete(() =>
                {
                    _state = CameraState.Following;
                });
        }
        
        
        [Button("Play Shake")]
        public void PlayShake(float force = 1f)
        {
            if (impulseSource == null)
                return;

            impulseSource.GenerateImpulse(force);
        }

        public void SnapToFollowTarget()
        {
            _returnTween?.Kill();
            _activeFinger = null;
            _state = CameraState.Following;
            Anchor.localPosition = Vector3.zero;

            if (virtualCamera != null)
                virtualCamera.PreviousStateIsValid = false;
        }
    }
}
