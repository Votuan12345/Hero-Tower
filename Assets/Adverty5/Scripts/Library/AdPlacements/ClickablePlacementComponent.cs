/// <summary>
/// Adjustments of this script is allowed.
/// </summary>
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Adverty5.AdPlacements
{
    [RequireComponent(typeof(AdPlacement))]
    public class ClickablePlacementComponent : MonoBehaviour
    {
        private AdPlacement adPlacement;

        protected void Start()
        {
            adPlacement = GetComponent<AdPlacement>();

            if (GetComponent<BoxCollider>() == null)
            {
                gameObject.AddComponent<BoxCollider>();
            }
        }

        public void OnClicked()
        {
            Adverty.ClickOnAdPlacement(adPlacement.Id);
        }

#if !ENABLE_INPUT_SYSTEM && ENABLE_LEGACY_INPUT_MANAGER
        protected void OnMouseDown()
        {
            if (!IsMouseOverUI())
            {
                OnClicked();
            }
        }

        private static bool IsMouseOverUI()
        {
            if (EventSystem.current == null)
            {
                return false;
            }

            var eventData = new PointerEventData(EventSystem.current) { position = Input.mousePosition };

            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(eventData, results);

            return results.Count > 0;
        }
#endif
    }
}
