using System;
using UnityEngine;
using Game.Input.Utils;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.InputSystem.Utilities;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;
#endif

namespace Game.Input.Backends
{
    public class InputSystemSwipeBackend : ISwipeBackend
    {
        public event Action<Vector2> OnLookDelta;
        public event Action<float> OnZoomDelta;

        // Settings
        private readonly bool _isMobile;
        private float _lookSensitivity;
        private float _zoomSensitivity;
        private readonly float _scaleMultiplier;
        private readonly float _maxDeltaClamp;
        private readonly float _smoothFactor;

        // Look state
        private int _lookFingerId = -1;
        private bool _canLook;
        private Vector2 _lastLookPos;
        private Vector2 _smoothedDelta;

        // Zoom state
        private int _zoomFinger1Id = -1;
        private int _zoomFinger2Id = -1;
        private float _lastPinchDist;
        private bool _isPinching;

        public InputSystemSwipeBackend(
            bool isMobile,
            float lookSensitivity,
            float zoomSensitivity,
            float scaleMultiplier = 3f,
            float maxDeltaClamp = 50f,
            float smoothFactor = 0.3f)
        {
            _isMobile = isMobile;
            _lookSensitivity = lookSensitivity;
            _zoomSensitivity = zoomSensitivity;
            _scaleMultiplier = scaleMultiplier;
            _maxDeltaClamp = maxDeltaClamp;
            _smoothFactor = smoothFactor;
        }

        /* ================= ENABLE / DISABLE ================= */

        public void Enable()
        {
#if ENABLE_INPUT_SYSTEM
            EnhancedTouchSupport.Enable();
#endif
        }

        public void Disable()
        {
#if ENABLE_INPUT_SYSTEM
            EnhancedTouchSupport.Disable();
#endif
        }

        public void ResetState()
        {
            _lookFingerId = -1;
            _canLook = false;
            _lastLookPos = Vector2.zero;
            _smoothedDelta = Vector2.zero;

            _zoomFinger1Id = -1;
            _zoomFinger2Id = -1;
            _lastPinchDist = 0f;
            _isPinching = false;
        }

        /* ================= UPDATE ================= */

        public void Tick()
        {
#if ENABLE_INPUT_SYSTEM
            if (!_isMobile)
            {
                TickMouse();
                return;
            }

            HandleLostFinger();
            TickTouches();
#endif
        }

#if ENABLE_INPUT_SYSTEM

        /* ================= TOUCH ================= */

        private void TickTouches()
        {
            var touches = Touch.activeTouches;

            // Zoom
            if (touches.Count >= 2)
            {
                _canLook = false;
                TickPinch(touches);
                return;
            }

            // Exit pinch
            if (_isPinching && touches.Count < 2)
                EndPinch();

            // look
            foreach (var touch in touches)
            {
                switch (touch.phase)
                {
                    case TouchPhase.Began: TryBeginLook(touch); break;
                    case TouchPhase.Moved: TickLook(touch); break;
                    case TouchPhase.Ended:
                    case TouchPhase.Canceled: EndLook(touch); break;
                }
            }
        }

        // --- Look ---

        private void TryBeginLook(Touch touch)
        {
            if (_lookFingerId != -1) return;
            if (UITouchFilter.IsOverUI(touch.screenPosition)) return;

            _lookFingerId = touch.finger.index;
            _lastLookPos = touch.screenPosition;
            _canLook = true;
            _smoothedDelta = Vector2.zero;
        }

        private void TickLook(Touch touch)
        {
            if (!_canLook || touch.finger.index != _lookFingerId) return;

            var rawDelta = touch.screenPosition - _lastLookPos;
            _lastLookPos = touch.screenPosition;

            rawDelta = Vector2.ClampMagnitude(rawDelta, _maxDeltaClamp) * _scaleMultiplier;
            _smoothedDelta = Vector2.Lerp(_smoothedDelta, rawDelta, 1f - _smoothFactor);

            if (_smoothedDelta.sqrMagnitude > 0f)
                OnLookDelta?.Invoke(_smoothedDelta * _lookSensitivity);
        }

        private void EndLook(Touch touch)
        {
            if (touch.finger.index != _lookFingerId) return;
            _lookFingerId = -1;
            _canLook = false;
            _smoothedDelta = Vector2.zero;
        }

        // --- Pinch zoom ---

        private void TickPinch(ReadOnlyArray<Touch> touches)
        {
            if (_isPinching)
            {
                Touch? t1 = null, t2 = null;
                foreach (var t in touches)
                {
                    if (t.finger.index == _zoomFinger1Id) t1 = t;
                    if (t.finger.index == _zoomFinger2Id) t2 = t;
                }
                
                if (t1 == null || t2 == null) { EndPinch(); return; }

                float currentDist  = Vector2.Distance(t1.Value.screenPosition, t2.Value.screenPosition);
                float delta        = (currentDist - _lastPinchDist) * _zoomSensitivity;
                _lastPinchDist     = currentDist;

                if (Mathf.Abs(delta) > 0.001f)
                    OnZoomDelta?.Invoke(delta);
                return;
            }
            
            Touch? f1 = null, f2 = null;
            foreach (var t in touches)
            {
                if (UITouchFilter.IsOverUI(t.screenPosition)) continue;
                if (f1 == null)      f1 = t;
                else if (f2 == null) { f2 = t; break; }
            }

            if (f1 == null || f2 == null) return;
            
            _zoomFinger1Id = f1.Value.finger.index;
            _zoomFinger2Id = f2.Value.finger.index;
            _lastPinchDist = Vector2.Distance(f1.Value.screenPosition, f2.Value.screenPosition);
            _isPinching    = true;
        }

        private void EndPinch()
        {
            _isPinching = false;
            _zoomFinger1Id = -1;
            _zoomFinger2Id = -1;
            _lastPinchDist = 0f;
        }

        // --- Lost finger guard ---

        private void HandleLostFinger()
        {
            if (_lookFingerId == -1) return;

            bool exists = false;
            foreach (var t in Touch.activeTouches)
                if (t.finger.index == _lookFingerId)
                {
                    exists = true;
                    break;
                }

            if (!exists)
            {
                _lookFingerId = -1;
                _canLook = false;
                _smoothedDelta = Vector2.zero;
            }
        }

        /* ================= MOUSE (PC) ================= */

        private void TickMouse()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            // Scroll wheel → zoom
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.001f)
                OnZoomDelta?.Invoke(scroll * _zoomSensitivity);

            // Left button drag → look
            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (UITouchFilter.IsOverUI(mouse.position.ReadValue()))
                {
                    _canLook = false;
                    return;
                }

                _canLook = true;
                _smoothedDelta = Vector2.zero;
            }

            if (mouse.leftButton.isPressed && _canLook)
            {
                var rawDelta = mouse.delta.ReadValue() * _scaleMultiplier;
                _smoothedDelta = Vector2.Lerp(_smoothedDelta, rawDelta, 1f - _smoothFactor);

                if (_smoothedDelta.sqrMagnitude > 0f)
                    OnLookDelta?.Invoke(_smoothedDelta * _lookSensitivity);
            }

            if (mouse.leftButton.wasReleasedThisFrame)
            {
                _canLook = false;
                _smoothedDelta = Vector2.zero;
            }
        }

        public void SetSensitivity(float look, float zoom)
        {
            _lookSensitivity = look;
            _zoomSensitivity = zoom;
        }
#endif
    }
}