using System;
using HeroTower.Level; // [LevelSet]
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using AppsFlyerSDK;

public class AppsFlyerManager : MonoBehaviour, IAppsFlyerConversionData
{
    public string _DevKey = "";
    public string _AppID = "";
    
    
    private IEnumerator Start()
    {
        yield return new WaitForSeconds(2f);
        InitAppFlyer();
    }
    public void InitAppFlyer()
    {
        AppsFlyer.initSDK(_DevKey, _AppID, this);
        AppsFlyer.setIsDebug(false);
        //InitAppsFlyerPurchaseConnector();
        AppsFlyer.startSDK();
    }
    public void InitAppsFlyerPurchaseConnector()
    {
        // 2. Initialize Purchase Connector
        AppsFlyerPurchaseConnector.init(this, Store.GOOGLE);

        // 3. Configure Purchase Connector
        ConfigurePurchaseConnector();

        // 4. Build and start observing
        AppsFlyerPurchaseConnector.build();
        AppsFlyerPurchaseConnector.startObservingTransactions();
    }
    private void ConfigurePurchaseConnector()
    {
        // Set sandbox mode for testing
        AppsFlyerPurchaseConnector.setIsSandbox(false);
        // Configure StoreKit version (iOS only) - SK1 is the default
#if UNITY_IOS
        AppsFlyerPurchaseConnector.setStoreKitVersion(StoreKitVersion.SK2);
#endif

        // Enable automatic logging for subscriptions and in-app purchases
        AppsFlyerPurchaseConnector.setAutoLogPurchaseRevenue(
            AppsFlyerAutoLogPurchaseRevenueOptions.AppsFlyerAutoLogPurchaseRevenueOptionsAutoRenewableSubscriptions,
            AppsFlyerAutoLogPurchaseRevenueOptions.AppsFlyerAutoLogPurchaseRevenueOptionsInAppPurchases
        );

        // Enable purchase validation callbacks
        AppsFlyerPurchaseConnector.setPurchaseRevenueValidationListeners(true);

#if UNITY_IOS
        // Set data sources for additional parameters (iOS) - SK1
        AppsFlyerPurchaseConnector.setPurchaseRevenueDataSource(this);
        // Set data sources for additional parameters (iOS) - SK2
        AppsFlyerPurchaseConnector.setPurchaseRevenueDataSourceStoreKit2(this);
#endif
    }
    public void onConversionDataSuccess(string conversionData)
    {
        // AppsFlyer.AFLog("didReceiveConversionData", conversionData);
        // Dictionary<string, object> conversionDataDictionary = AppsFlyer.CallbackStringToDictionary(conversionData);
        // add deferred deeplink logic here
        Debug.LogError("AppsFlyer onConversionDataSuccess: " + conversionData);
        AdsSegmentService.OnConversionData(conversionData); // [AdsSegment] (also notifies LevelSetService)
    }

    public void onConversionDataFail(string error)
    {
        // AppsFlyer.AFLog("didReceiveConversionDataWithError", error);
        Debug.LogError("AppsFlyer onConversionDataFail: " + error);
        LevelSetService.NotifyAttributionFailed(); // [LevelSet] stay unresolved, never lock Normal on failure
    }

    public void onAppOpenAttribution(string attributionData)
    {
        // AppsFlyer.AFLog("onAppOpenAttribution", attributionData);
        // Dictionary<string, object> attributionDataDictionary = AppsFlyer.CallbackStringToDictionary(attributionData);
        // add direct deeplink logic here
    }

    public void onAppOpenAttributionFailure(string error)
    {
        // AppsFlyer.AFLog("onAppOpenAttributionFailure", error);
    }
    public void LogLevelAchievedEvent(int level, string difficulty)
    {
        Dictionary<string, string> eventValues = new Dictionary<string, string>();
        eventValues.Add(AFInAppEvents.LEVEL, level.ToString());
        eventValues.Add("af_difficulty", difficulty);
        AppsFlyer.sendEvent("af_level_achieved", eventValues);
        Debug.Log("af_level_achieved" + level);
    }
    public void LogIntersShowEvent(int level,string placement)
    {
        Dictionary<string, string> eventValues = new Dictionary<string, string>();
        eventValues.Add(AFInAppEvents.LEVEL, level.ToString());
          eventValues.Add("placement", placement);
        AppsFlyer.sendEvent("af_inters_show", eventValues);
        Debug.Log("af_inters_show" + level);
    }
    public void LogIntersDisplayedEvent(int level, string placement)
    {
        Dictionary<string, string> eventValues = new Dictionary<string, string>();
        eventValues.Add(AFInAppEvents.LEVEL, level.ToString());
         eventValues.Add("placement", placement);
        AppsFlyer.sendEvent("af_inters_displayed", eventValues);
        Debug.Log("af_inters_displayed" + level);
    }
    public void LogRewardedShowEvent(int level, string placement)
    {
        Dictionary<string, string> eventValues = new Dictionary<string, string>();
        eventValues.Add(AFInAppEvents.LEVEL, level.ToString());
         eventValues.Add("placement", placement);
        AppsFlyer.sendEvent("af_rewarded_show", eventValues);
        Debug.Log("af_rewarded_show" + level);
    }
    public void LogRewardedDisplayedEvent(int level, string placement)
    {
        Dictionary<string, string> eventValues = new Dictionary<string, string>();
        eventValues.Add(AFInAppEvents.LEVEL, level.ToString());
         eventValues.Add("placement", placement);
        AppsFlyer.sendEvent("af_rewarded_displayed", eventValues);
        Debug.Log("af_rewarded_displayed" + level);
    }
    public void LogLevelCompletedEvent(int level, string difficulty)
    {
        Dictionary<string, string> eventValues = new Dictionary<string, string>();
        eventValues.Add(AFInAppEvents.LEVEL, level.ToString());
        eventValues.Add("af_difficulty", difficulty);
        AppsFlyer.sendEvent("af_level_completed", eventValues);
        Debug.Log("af_level_completed" + level);
    }

}
