using System.Collections;
using Adverty5;
using UnityEngine;

namespace Adverty5.Examples
{
    public class AdvertySDKWithPreloadAds : MonoBehaviour
    {
        [Tooltip("Provide the ad sizes that the SDK should load. Each size should correspond to one ad. If you need " +
                 "two ads of the same size, include two separate elements in the array")]
        public PreloadingAdExtent[] PreloadingAds;

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        protected void Start()
        {
            if (PreloadingAds != null && PreloadingAds.Length > 0)
            {
                AdvertySDK.SetAdPreload(PreloadingAds);
            }

            AdvertySDK.SetMainCamera(Camera.main);
            AdvertySDK.SetConsented(true);
            AdvertySDK.Init();

            // Alternatively instead of SetAdPreload before Init you can call PreloadAds after Init anytime
            /*
            if(AdvertySDK.IsInitialized)
            {
                if(PreloadingAds != null && PreloadingAds.Length > 0)
                {
                    AdvertySDK.PreloadAds(PreloadingAds);
                }

                //OR do that
                // StartCoroutine(SchedulePreloadAds());
            }
            */
        }

        /*
        // Uncomment if you want to try deffered ad preloading
        protected IEnumerator SchedulePreloadAds()
        {
            //Example of deffered ad preloading
            yield return new WaitForSeconds(1.0f);
            if(AdvertySDK.IsInitialized)
            {
                if(PreloadingAds != null && PreloadingAds.Length > 0)
                {
                    AdvertySDK.PreloadAds(PreloadingAds);
                }
            }
        }
        */

        protected void OnDestroy()
        {
            AdvertySDK.Terminate();
        }
    }
}
