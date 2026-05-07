using System;
using UnityEngine;

namespace Game.Input.Backends
{
    /// <summary>
    /// Common interface for all swipe/gesture backends.
    /// Add new gestures → add events here, implement in each backend.
    /// </summary>
    public interface ISwipeBackend
    {
        /// <summary>Swipe to rotate the camera. Each frame is fired while swiping.</summary>
        event Action<Vector2> OnLookDelta;

        /// <summary>Pinch with 2 fingers to zoom. Returns positive delta = zoom in, negative = zoom out.</summary>
        event Action<float> OnZoomDelta;
        
        void Enable();
        
        void Disable();

        /// <summary>Reset all state to default (called when switching backend).</summary>
        void ResetState();

        /// <summary>Update</summary>
        void Tick();
        
        void SetSensitivity(float look, float zoom);
    }
}