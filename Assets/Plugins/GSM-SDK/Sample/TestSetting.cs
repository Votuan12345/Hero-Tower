using GSM.Core;
using UnityEngine;

public class TestSetting : MonoBehaviour
{
    private void Awake()
    {
        Debug.Log("TestSetting Awake");
        GSMCore.OnGetConfig += (response) =>
        {
            Debug.Log($"Environment: {response.environment}");
        };
        SetAdjust();
        
        GSMCore.OnLoginSuccess += () =>
        {
            Debug.Log($"Login GSM Success");
        };

    }
    private void SetAdjust()
    {
    }
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("TestSetting Start");
        //Lấy các thông tin setting từ GSM Seting
        var settings = GSMSettings.LoadSettings();
        //Debug.Log($"admobBannerUnitIdAndroid: {settings.admobBannerUnitIdAndroid}");
        //Debug.Log($"admobBannerUnitIdIOS: {settings.admobBannerUnitIdIOS}");
        //Debug.Log($"admobCollapsibleBannerUnitIdAndroid: {settings.admobCollapsibleBannerUnitIdAndroid}");
    }

    // Update is called once per frame
    void Update()
    {

    }
}
