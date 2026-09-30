#if ENABLE_INPUT_SYSTEM && ADVERTY_USE_INPUT_SYSTEM
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Adverty5.AdPlacements
{
    public static class InputSystemClickListener
    {
        private static InputAction inputAction;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void InitInputSystemClickListener()
        {
            inputAction = new InputAction(type: InputActionType.Button, binding: "<Pointer>/press");
            inputAction.performed += OnPress;
            inputAction.Enable();
        }

        private static void OnPress(InputAction.CallbackContext ctx)
        {
            Vector2 screenPosition = Pointer.current.position.ReadValue();
            if (IsPointerOverUI(screenPosition))
            {
                return;
            }

            Ray ray = Camera.main.ScreenPointToRay(screenPosition);
            RaycastHit[] hits = Physics.RaycastAll(ray);
            foreach (RaycastHit hit in hits)
            {
                ClickablePlacementComponent adPlacement = hit.collider.GetComponent<ClickablePlacementComponent>();
                if (adPlacement)
                {
                    adPlacement.OnClicked();
                    break;
                }
            }
        }

        private static bool IsPointerOverUI(Vector2 screenPosition)
        {
            if (EventSystem.current == null)
            {
                return false;
            }

            var eventData = new PointerEventData(EventSystem.current) { position = screenPosition };

            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(eventData, results);

            return results.Count > 0;
        }
    }
}
#endif
