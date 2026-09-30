using UnityEngine;

namespace Adverty5.Examples
{
    /// <summary>
    /// Example of Adverty SDK with AdReady callback use cases. In example one of the feature used is AdPreloading.
    /// Keep in mind AdPreloading is available by feature flag on Adverty server
    /// </summary>
    public class AdvertySDKWithComplexOnAdReady : MonoBehaviour
    {
        [Tooltip("Provide the ad sizes that the SDK should load. Each size should correspond to one ad. If you need " +
                 "two ads of the same size, include two separate elements in the array")]
        public PreloadingAdExtent[] PreloadingAds;
        private int preloadedAdsCount;

        public GameObject PlacementTemplate;

        private double totalAdsCost;
        private int adsCount;

        private static AdvertySDKWithComplexOnAdReady Instance { get; set; }

        protected void Awake()
        {
            AdvertySDK.SetMainCamera(Camera.main);
            if (Instance == null)
            {
                Instance = this;

                AdvertySDK.AdReadyEvent += OnAdReady;

                if (PreloadingAds != null && PreloadingAds.Length > 0)
                {
                    AdvertySDK.SetAdPreload(PreloadingAds);
                }

                AdvertySDK.SetConsented(true);
                AdvertySDK.Init();
                DontDestroyOnLoad(gameObject);
            }

            if (Instance != this)
            {
                DestroyImmediate(gameObject);
            }
        }

        protected void OnDestroy()
        {
            if (Instance == this)
            {
                AdvertySDK.AdReadyEvent -= OnAdReady;
                Instance = null;
            }
        }

        /// <summary>
        /// Spawn placement
        /// </summary>
        /// <param name="width">desired placement width (used in calculation of local scale)</param>
        /// <param name="height">desired placement height (used in calculation of local scale)</param>
        private void SpawnPlacement(int width, int height)
        {
            // Convert texture size to aspect ratio values with smaller side be mapped to 1.0f
            float min = Mathf.Min(width, height);
            float scaledWidth = (float)width / min;
            float scaledHeight = (float)height / min;

            GameObject placementParent = new GameObject();
            placementParent.transform.localScale = new Vector3(scaledWidth, scaledHeight, 1);
            Instantiate(PlacementTemplate, placementParent.transform);
        }

        private static void OnAdReady(double price, int width, int height)
        {
            Debug.Log("AdReady. Ad price: " + price + ". Ad Size: width " + width + " height " + height);

            // User can collect statistic and calculate potential income using provided price parameters
            Instance.adsCount++;
            Instance.totalAdsCost += price;

            Debug.Log("Approx. income: " + Instance.totalAdsCost + ". Ads served: " + Instance.adsCount);

            // With ad preloading feature enabled, user can create a placement using provided ad size
            // to get instant ad assignment.
            if (Instance.PlacementTemplate != null && Instance.preloadedAdsCount < Instance.PreloadingAds.Length)
            {
                Instance.SpawnPlacement(width, height);
                Instance.preloadedAdsCount++;
            }
        }
    }
}
