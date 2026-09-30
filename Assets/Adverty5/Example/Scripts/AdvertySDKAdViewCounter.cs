using System.Collections.Generic;
using UnityEngine;

namespace Adverty5.Examples
{
    public class AdvertySDKAdViewCounter : MonoBehaviour
    {
        private static Dictionary<int, int> placementImpressionCounter = new Dictionary<int, int>();

        protected void Awake()
        {
            placementImpressionCounter.Clear();

            AdvertySDK.AdViewedEvent += OnAdViewed;

            AdvertySDK.SetMainCamera(Camera.main);
            AdvertySDK.SetConsented(true);
            AdvertySDK.Init();
        }

        protected void OnDestroy()
        {
            AdvertySDK.AdViewedEvent -= OnAdViewed;
        }

        private static void OnAdViewed(int placementId)
        {
            if (!placementImpressionCounter.ContainsKey(placementId))
            {
                placementImpressionCounter.Add(placementId, 0);
            }

            Debug.LogFormat("Placement {0} impressed {1} ads", placementId, ++placementImpressionCounter[placementId]);
        }
    }
}
