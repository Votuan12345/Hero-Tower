using Sirenix.OdinInspector;
using UnityEngine;
using Game.Input.Backends;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Game.Input
{
    public class PlayerInputHandler : MonoBehaviour
    {
        [Header("Character Input Values")]
        public Vector2 Move;
        public Vector2 Look;
        public float   Zoom;
        public bool    Jump;
        public bool    Attack;

        [Header("Look Sensitivity")]
        public float LookSensitivity = 0.22f;

        [Header("Zoom Sensitivity")]
        public float ZoomSensitivity = 0.01f;

        [Header("Swipe Backend")]
        [SerializeField, OnValueChanged("OnBackendChanged")]
        private bool _useLeanTouch =
        #if LEAN_TOUCH
            true;  
        #else
            false; 
        #endif
        
        [ShowInInspector, ReadOnly]
        private string _activeBackend => _useLeanTouch ? "LeanTouch" : "Input System";

        [Header("Input System Settings")]
        [ShowIf("@!_useLeanTouch"), Range(0f, 0.95f)]
        public float SmoothFactor = 0.3f;

        [ShowIf("@!_useLeanTouch")]
        public float MaxDeltaClamp = 50f;

        [ShowIf("@!_useLeanTouch")]
        public float ISScaleMultiplier = 3f;

        [Header("Movement Settings")]
        public bool AnalogMovement;
        
        [Header("Feature Flags")]
        public bool EnableSwipe = true;
        public bool EnableZoom  = true;
        
        [Header("Mobile UI References")]
        public Joystick MoveJoystick;
        
        [Header("Zoom Smoothing")]
        [Range(0f, 0.95f)]
        public float ZoomSmoothFactor = 0.3f;

        private float _smoothedZoom;
        
        [ShowInInspector, ReadOnly]
        private bool _isMobile;

        private ISwipeBackend _backend;

#if ENABLE_INPUT_SYSTEM
        private PlayerInputActions _actions;
#endif

        /* ================= LIFECYCLE ================= */

        private void Awake()
        {
            _isMobile = Application.isMobilePlatform;

#if ENABLE_INPUT_SYSTEM
            if (!_isMobile)
                _actions = new PlayerInputActions();
#endif
            _backend = CreateBackend(_useLeanTouch);
        }

        private void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            if (!_isMobile)
            {
                _actions.Enable();
                _actions.Player.Move.performed += OnMove;
                _actions.Player.Move.canceled  += OnMove;
                _actions.Player.Jump.performed += OnJump;
                _actions.Player.Jump.canceled  += OnJump;
            }
#endif
            BindBackend(_backend);
            _backend?.Enable();
        }

        private void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            if (!_isMobile && _actions != null)
            {
                _actions.Player.Move.performed -= OnMove;
                _actions.Player.Move.canceled  -= OnMove;
                _actions.Player.Jump.performed -= OnJump;
                _actions.Player.Jump.canceled  -= OnJump;
                _actions.Disable();
            }
#endif
            UnbindBackend(_backend);
            _backend?.Disable();
        }

        private void Update()
        {
            if (_isMobile && MoveJoystick != null)
                Move = MoveJoystick.Direction;
            
            if(_backend != null) _backend.Tick();
        }

        private void LateUpdate()
        {
            Look   = Vector2.zero;
            Zoom   = 0f;
            Jump   = false;
            Attack = false;
        }

        /* ================= BACKEND SWITCH ================= */

        public void SetSwipeBackend(bool useLean)
        {
            if (_useLeanTouch == useLean) return;

            UnbindBackend(_backend);
            _backend.Disable();
            _backend.ResetState();

            _useLeanTouch = useLean;
            _backend = CreateBackend(_useLeanTouch);

            BindBackend(_backend);
            _backend.Enable();
        }

        private void OnBackendChanged()
        {
            if (!Application.isPlaying) return;

            UnbindBackend(_backend);
            _backend?.Disable();
            _backend?.ResetState();

            _backend = CreateBackend(_useLeanTouch);
            BindBackend(_backend);
            _backend.Enable();
        }

        private ISwipeBackend CreateBackend(bool useLean)
        {
            
            if (!EnableSwipe && !EnableZoom) return null;
            
        #if LEAN_TOUCH
            if (useLean)
                return new LeanTouchSwipeBackend(LookSensitivity, ZoomSensitivity);
        #endif
            
            return new InputSystemSwipeBackend(
                isMobile:        _isMobile,
                lookSensitivity: LookSensitivity,
                zoomSensitivity: ZoomSensitivity,
                scaleMultiplier: ISScaleMultiplier,
                maxDeltaClamp:   MaxDeltaClamp,
                smoothFactor:    SmoothFactor);
        }

        private void BindBackend(ISwipeBackend backend)
        {
            if (backend == null) return;
            backend.OnLookDelta += OnLookDelta;
            backend.OnZoomDelta += OnZoomDelta;
        }

        private void UnbindBackend(ISwipeBackend backend)
        {
            if (backend == null) return;
            backend.OnLookDelta -= OnLookDelta;
            backend.OnZoomDelta -= OnZoomDelta;
        }

        /* ================= INPUT EVENTS ================= */

        private void OnLookDelta(Vector2 delta) => Look += delta;
        private void OnZoomDelta(float delta)
        {
            _smoothedZoom = Mathf.Lerp(_smoothedZoom, delta, 1f - ZoomSmoothFactor);
            Zoom = _smoothedZoom;
        }

#if ENABLE_INPUT_SYSTEM
        private void OnMove(InputAction.CallbackContext ctx) => Move = ctx.ReadValue<Vector2>();
        private void OnJump(InputAction.CallbackContext ctx) { if (ctx.performed) Jump = true; }
#endif

        /* ================= UI BUTTON CLICK ================= */

        public void OnJumpButtonClick()   => Jump   = true;
        public void OnAttackButtonClick() => Attack = true;

        public void ChangeLookSensitivity(float v)
        {
            LookSensitivity = v;
            _backend?.SetSensitivity(LookSensitivity, ZoomSensitivity);
        }

        public void ChangeZoomSensitivity(float v)
        {
            ZoomSensitivity = v;
            _backend?.SetSensitivity(LookSensitivity, ZoomSensitivity);
        }
    }
}