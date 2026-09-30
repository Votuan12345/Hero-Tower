using UnityEngine;

namespace Adverty5.Examples
{
    public class AdvertySDKSingleSceneExample : MonoBehaviour
    {
        protected void Start()
        {
            AdvertySDK.SetMainCamera(Camera.main);
            AdvertySDK.SetConsented(true);
            AdvertySDK.Init();
        }

        protected void OnDestroy()
        {
            AdvertySDK.Terminate();
        }
    }
}
