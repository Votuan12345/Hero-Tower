using System.Linq;
using Adverty5.AdPlacements;
using UnityEngine;

namespace Adverty5.Examples
{
    public class AdvertySDKWithCallbacks : MonoBehaviour
    {
        protected void Start()
        {
            AdvertySDK.SetMainCamera(Camera.main);
            AdvertySDK.SetConsented(true);

            // Subscribe to Session events
            AdvertySDK.BrowserOpenEvent += OnBrowserOpened;
            AdvertySDK.BrowserCloseEvent += OnBrowserClosed;
            AdvertySDK.PreviewOpenEvent += OnPreviewOpened;
            AdvertySDK.PreviewCloseEvent += OnPreviewClosed;
            AdvertySDK.AdReadyEvent += OnAdReady;
            AdvertySDK.AdViewedEvent += OnAdViewed;

            AdvertySDK.Init();
        }

        protected void OnDestroy()
        {
            // Unsubscribe from Session events
            AdvertySDK.BrowserOpenEvent -= OnBrowserOpened;
            AdvertySDK.BrowserCloseEvent -= OnBrowserClosed;
            AdvertySDK.PreviewOpenEvent -= OnPreviewOpened;
            AdvertySDK.PreviewCloseEvent -= OnPreviewClosed;
            AdvertySDK.AdReadyEvent -= OnAdReady;
            AdvertySDK.AdViewedEvent -= OnAdViewed;

            AdvertySDK.Terminate();
        }

        private static void OnPreviewOpened(int x, int y, int width, int height)
        {
            Debug.Log(string.Format("Preview Opened. Position: {0}, {1}; Size: {2}, {3}", x, y, width, height));
        }

        private static void OnPreviewClosed()
        {
            Debug.Log("Preview Closed");
        }

        private static void OnAdViewed(int placementId)
        {
            AdPlacement placement =
                FindObjectsByType<AdPlacement>(FindObjectsSortMode.None).FirstOrDefault(p => p.Id == placementId);

            if (placement != null)
            {
                Debug.Log("Ad was viewed on placement: " + placement.name);
            }
        }

        private static void OnAdReady(double price, int width, int height)
        {
            Debug.Log("AdReady. Ad price: " + price + ". Ad Size: width " + width + " height " + height);
        }

        private static void OnBrowserOpened()
        {
            Debug.Log("On browser opened");
        }

        private static void OnBrowserClosed()
        {
            Debug.Log("On browser closed");
        }
    }
}
