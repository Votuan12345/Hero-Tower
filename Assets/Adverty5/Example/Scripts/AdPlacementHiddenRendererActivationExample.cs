
using Adverty5.AdPlacements;
using UnityEngine;

namespace Adverty5.Examples
{
    [RequireComponent(typeof(MeshRenderer))]
    [RequireComponent(typeof(AdPlacement))]
    public class AdPlacementHiddenRendererActivationExample : MonoBehaviour
    {
        private AdPlacement adPlacement;
        private MeshRenderer meshRenderer;

        protected void Awake()
        {
            adPlacement = GetComponent<AdPlacement>();
            meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.forceRenderingOff = true;
            adPlacement.AdPlacementActivatedEvent += OnAdPlacementActivated;
        }

        private void OnAdPlacementActivated(AdPlacement adPlacement)
        {
            meshRenderer.forceRenderingOff = false;
        }

        protected void OnDestroy()
        {
            adPlacement.AdPlacementActivatedEvent -= OnAdPlacementActivated;
        }
    }
}
