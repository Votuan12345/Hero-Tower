using Adverty5.AdPlacements;
using UnityEngine;

namespace Adverty5.Examples
{
    [RequireComponent(typeof(AdPlacement))]
    public class AdPlacementOutOfScreenActivationExample : MonoBehaviour
    {
        private AdPlacement adPlacement;
        public bool UseLocalPosition;
        public Vector3 targetLocation;
        public Vector3 targetEulerRotation;

        protected void Awake()
        {
            adPlacement = GetComponent<AdPlacement>();
            adPlacement.AdPlacementActivatedEvent += OnAdPlacementActivated;
        }

        private void OnAdPlacementActivated(AdPlacement adPlacement)
        {
            if (UseLocalPosition)
            {
                transform.SetLocalPositionAndRotation(targetLocation, Quaternion.Euler(targetEulerRotation));
            }
            else
            {
                transform.SetPositionAndRotation(targetLocation, Quaternion.Euler(targetEulerRotation));
            }
        }

        protected void OnDestroy()
        {
            adPlacement.AdPlacementActivatedEvent -= OnAdPlacementActivated;
        }
    }
}
