#if LEAN_TOUCH
using System;
using System.Collections.Generic;
using UnityEngine;
using Lean.Touch;
using Game.Input.Utils;

namespace Game.Input.Backends
{
    public class LeanTouchSwipeBackend : ISwipeBackend
    {
        public event Action<Vector2> OnLookDelta;
        public event Action<float>   OnZoomDelta;

        private float _lookSensitivity;
        private float _zoomSensitivity;

        private LeanFinger _lookFinger;
        private bool _canLook;

        public LeanTouchSwipeBackend(float lookSensitivity, float zoomSensitivity)
        {
            _lookSensitivity = lookSensitivity;
            _zoomSensitivity = zoomSensitivity;
        }

        /* ================= ENABLE / DISABLE ================= */

        public void Enable()
        {
            LeanTouch.OnFingerDown   += OnFingerDown;
            LeanTouch.OnFingerUpdate += OnFingerUpdate;
            LeanTouch.OnFingerUp     += OnFingerUp;
            LeanTouch.OnGesture      += OnGesture;
        }

        public void Disable()
        {
            LeanTouch.OnFingerDown   -= OnFingerDown;
            LeanTouch.OnFingerUpdate -= OnFingerUpdate;
            LeanTouch.OnFingerUp     -= OnFingerUp;
            LeanTouch.OnGesture      -= OnGesture;
        }

        public void ResetState()
        {
            _lookFinger = null;
            _canLook    = false;
        }

        /* ================= LOOK (single finger) ================= */
        
        public void Tick()
        {
            
        }
        
        private void OnFingerDown(LeanFinger finger)
        {
            if (_lookFinger != null) return;
            if (finger.IsOverGui) return;

            _lookFinger = finger;
            _canLook    = true;
        }

        private void OnFingerUpdate(LeanFinger finger)
        {
            if (!_canLook || finger != _lookFinger) return;
            
            if (LeanTouch.Fingers.Count >= 2)
            {
                _canLook = false;
                return;
            }

            var delta = finger.ScreenDelta * _lookSensitivity;
            if (delta.sqrMagnitude > 0f)
                OnLookDelta?.Invoke(delta);
        }

        private void OnFingerUp(LeanFinger finger)
        {
            if (finger != _lookFinger) return;
            _lookFinger = null;
            _canLook    = false;
        }

        /* ================= ZOOM (pinch 2 ngón) ================= */

        private void OnGesture(List<LeanFinger> fingers)
        {
            if (fingers.Count < 2) return;
            
            foreach (var f in fingers)
                if (f.IsOverGui) return;

            float pinchDelta = LeanGesture.GetPinchScale(fingers) - 1f;
            if (Mathf.Abs(pinchDelta) > 0.001f)
                OnZoomDelta?.Invoke(pinchDelta * _zoomSensitivity);
        }
        
        public void SetSensitivity(float look, float zoom)
        {
            _lookSensitivity = look;
            _zoomSensitivity = zoom;
        }
    }
}
#endif