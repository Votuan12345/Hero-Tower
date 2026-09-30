using UnityEngine;
using Adverty5;
public class SetCameraAdverty : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        AdvertySDK.SetMainCamera(Camera.main);
    }

}
