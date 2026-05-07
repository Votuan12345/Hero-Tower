using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Input.Utils
{
    /// <summary>
    /// Utility used to check if the touch/pointer is touching the UI.
    /// Cache list to prevent GC allocating every frame.
    /// </summary>
    public static class UITouchFilter
    {
        private static readonly List<RaycastResult> _results = new List<RaycastResult>();

        public static bool IsOverUI(Vector2 screenPos)
        {
            if (EventSystem.current == null) return false;

            _results.Clear();
            var pointerData = new PointerEventData(EventSystem.current) { position = screenPos };
            EventSystem.current.RaycastAll(pointerData, _results);
            return _results.Count > 0;
        }
    }
}