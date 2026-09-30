using Adverty5;
using AppsFlyerSDK;
using Firebase.Analytics;
using System.Collections.Generic;
using UnityEngine;
using static MaxSdkBase;

public class AdvertySDKMultiScene : MonoBehaviour
{
    private static AdvertySDKMultiScene Instance;

    protected void Awake()
    {
        AdvertySDK.SetMainCamera(Camera.main);
        if (Instance == null)
        {
            Instance = this;
            AdvertySDK.SetConsented(true);
            AdvertySDK.Init();
            DontDestroyOnLoad(gameObject);
        }

        if (Instance != this)
        {
            DestroyImmediate(gameObject);
        }
    }

    void OnEnable()
    {
        AdvertySDK.AdReadyEvent += HandleAdReady;
    }

    private void HandleAdReady(double price, int width, int height)
    {
        string currency = "USD";
        string adUnitId = $"adverty_{width}x{height}";
        if (price <= 0 || price >= 1) return;
        var additionalParams = new Dictionary<string, string>
        {
            { "ad_unit_name", adUnitId },
            { "ad_format", $"{width}x{height}" }
        };
        var adRevenue = new AFAdRevenueData("Adverty",MediationNetwork.Custom,currency,price);
        AppsFlyer.logAdRevenue(adRevenue, additionalParams);

        Parameter[] parameters = {
            new Parameter(FirebaseAnalytics.ParameterAdPlatform, "Adverty"),
            new Parameter(FirebaseAnalytics.ParameterValue, price),
            new Parameter(FirebaseAnalytics.ParameterCurrency, currency),
            new Parameter(FirebaseAnalytics.ParameterAdUnitName, adUnitId)  };
        FirebaseAnalytics.LogEvent(FirebaseAnalytics.EventAdImpression, parameters);
    }
    protected void OnDestroy()
    {
        if (Instance == this)
        {
            AdvertySDK.Terminate();
        }
    }
}
