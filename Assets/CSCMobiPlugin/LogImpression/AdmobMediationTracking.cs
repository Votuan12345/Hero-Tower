using AdjustSdk;
using GoogleMobileAds.Api;
using System;
using UnityEngine;

public class AdmobMediationTracking
{
    internal const string AD_PLATFORM = "Google AdMob";
    /// <summary>
    /// Dùng để Log AdImpression lên Firebase, Adjust, GSM
    /// </summary>
    /// <param name="ad">Là đối tượng của AppOpenAd</param>
    /// <param name="adValue">Là giá trị adValue của event ad.OnAdPaid+=(AdValue adValue)</param>
    /// <param name="getTargetLevel">Là function trả về targetLevel, phục vụ cho GSM Tracking</param>
    /// <param name="getGroup">Là function trả về giá trị group, phục vụ cho GSM Tracking</param>
    /// <param name="getSubGroup">Là function trả về subGroup, phục vụ cho GSM Tracking</param>
    /// <param name="getUserType">Là function trả về userType, phục vụ cho GSM Tracking</param>
    public static void LogImpression(AppOpenAd ad, AdValue adValue, string adUnitId, Func<string> getTargetLevel, Func<string> getGroup = null, Func<string> getSubGroup = null, Func<string> getUserType = null)
    {
        if (ad == null || adValue == null) return;

        string adFormat = "app_open";
        string adUnitName = "App Open Ads";
        var responseInfo = ad.GetResponseInfo();
        if (responseInfo == null) return;
        var adapterResponseInfo = responseInfo.GetLoadedAdapterResponseInfo();
        if (adapterResponseInfo == null) return;
        string adsSourceName = "na";
        try
        {
            adsSourceName = adapterResponseInfo.AdSourceName;
        }
        catch (Exception ex)
        {
            Debug.LogError("Get AdsSourceName Error: " + ex);
        }
        LogFirebaseImpression(adValue, adsSourceName, adUnitName, adFormat);
        LogAdjustImpression(adValue, adsSourceName, adUnitName, adFormat);
        LogGSMImpression(adValue, adsSourceName, adFormat, adUnitId, getTargetLevel, getGroup, getSubGroup, getUserType);
    }
    /// <summary>
    /// Dùng để Log AdImpression lên Firebase, Adjust, GSM
    /// </summary>
    /// <param name="ad">Là đối tượng của BannerView</param>
    /// <param name="adValue">Là giá trị adValue của event ad.OnAdPaid+=(AdValue adValue)</param>
    /// <param name="getTargetLevel">Là function trả về targetLevel, phục vụ cho GSM Tracking</param>
    /// <param name="getGroup">Là function trả về giá trị group, phục vụ cho GSM Tracking</param>
    /// <param name="getSubGroup">Là function trả về subGroup, phục vụ cho GSM Tracking</param>
    /// <param name="getUserType">Là function trả về userType, phục vụ cho GSM Tracking</param>
    public static void LogImpression(BannerView ad, AdValue adValue, string adUnitId, Func<string> getTargetLevel, Func<string> getGroup = null, Func<string> getSubGroup = null, Func<string> getUserType = null)
    {
        if (ad == null || adValue == null) return;
        string adFormat = "banner";
        string adUnitName = "Banner";
        var responseInfo = ad.GetResponseInfo();
        if (responseInfo == null) return;
        var adapterResponseInfo = responseInfo.GetLoadedAdapterResponseInfo();
        if (adapterResponseInfo == null) return;
        string adsSourceName = "na";
        try
        {
            adsSourceName = adapterResponseInfo.AdSourceName;
        }
        catch (Exception ex)
        {
            Debug.LogError("Get AdsSourceName Error: " + ex);
        }
        LogFirebaseImpression(adValue, adsSourceName, adUnitName, adFormat);
        LogAdjustImpression(adValue, adsSourceName, adUnitName, adFormat);
        LogGSMImpression(adValue, adsSourceName, adFormat, adUnitId, getTargetLevel, getGroup, getSubGroup, getUserType);
    }
    /// <summary>
    /// Dùng để Log AdImpression lên Firebase, Adjust, GSM đối với loại Collapsible Banner
    /// </summary>
    /// <param name="ad">Là đối tượng của BannerView</param>
    /// <param name="adValue">Là giá trị adValue của event ad.OnAdPaid+=(AdValue adValue)</param>
    /// <param name="getTargetLevel">Là function trả về targetLevel, phục vụ cho GSM Tracking</param>
    /// <param name="getGroup">Là function trả về giá trị group, phục vụ cho GSM Tracking</param>
    /// <param name="getSubGroup">Là function trả về subGroup, phục vụ cho GSM Tracking</param>
    /// <param name="getUserType">Là function trả về userType, phục vụ cho GSM Tracking</param>
    public static void LogImpressionCollapsibleBanner(BannerView ad, AdValue adValue, string adUnitId, Func<string> getTargetLevel, Func<string> getGroup = null, Func<string> getSubGroup = null, Func<string> getUserType = null)
    {
        if (ad == null || adValue == null) return;
        string adFormat = "collapsible_banner";
        string adUnitName = "Collapsible Banner";
        var responseInfo = ad.GetResponseInfo();
        if (responseInfo == null) return;
        var adapterResponseInfo = responseInfo.GetLoadedAdapterResponseInfo();
        if (adapterResponseInfo == null) return;
        string adsSourceName = "na";
        try
        {
            adsSourceName = adapterResponseInfo.AdSourceName;
        }
        catch (Exception ex)
        {
            Debug.LogError("Get AdsSourceName Error: " + ex);
        }
        LogFirebaseImpression(adValue, adsSourceName, adUnitName, adFormat);
        LogAdjustImpression(adValue, adsSourceName, adUnitName, adFormat);
        LogGSMImpression(adValue, adsSourceName, adFormat, adUnitId, getTargetLevel, getGroup, getSubGroup, getUserType);
    }
    /// <summary>
    /// Dùng để Log AdImpression lên Firebase, Adjust, GSM
    /// </summary>
    /// <param name="ad">Là đối tượng của InterstitialAd</param>
    /// <param name="adValue">Là giá trị adValue của event ad.OnAdPaid+=(AdValue adValue)</param>
    /// <param name="getTargetLevel">Là function trả về targetLevel, phục vụ cho GSM Tracking</param>
    /// <param name="getGroup">Là function trả về giá trị group, phục vụ cho GSM Tracking</param>
    /// <param name="getSubGroup">Là function trả về subGroup, phục vụ cho GSM Tracking</param>
    /// <param name="getUserType">Là function trả về userType, phục vụ cho GSM Tracking</param>
    public static void LogImpression(InterstitialAd ad, AdValue adValue, string adUnitId, Func<string> getTargetLevel, Func<string> getGroup = null, Func<string> getSubGroup = null, Func<string> getUserType = null)
    {
        if (ad == null || adValue == null) return;
        string adFormat = "interstitial";
        string adUnitName = "Interstitial";
        var responseInfo = ad.GetResponseInfo();
        if (responseInfo == null) return;
        var adapterResponseInfo = responseInfo.GetLoadedAdapterResponseInfo();
        if (adapterResponseInfo == null) return;
        string adsSourceName = "na";
        try
        {
            adsSourceName = adapterResponseInfo.AdSourceName;
        }
        catch (Exception ex)
        {
            Debug.LogError("Get AdsSourceName Error: " + ex);
        }
        LogFirebaseImpression(adValue, adsSourceName, adUnitName, adFormat);
        LogAdjustImpression(adValue, adsSourceName, adUnitName, adFormat);
        LogGSMImpression(adValue, adsSourceName, adFormat, adUnitId, getTargetLevel, getGroup, getSubGroup, getUserType);
    }
    /// <summary>
    /// Dùng để Log AdImpression lên Firebase, Adjust, GSM
    /// </summary>
    /// <param name="ad">Là đối tượng của RewardedAd</param>
    /// <param name="adValue">Là giá trị adValue của event ad.OnAdPaid+=(AdValue adValue)</param>
    /// <param name="getTargetLevel">Là function trả về targetLevel, phục vụ cho GSM Tracking</param>
    /// <param name="getGroup">Là function trả về giá trị group, phục vụ cho GSM Tracking</param>
    /// <param name="getSubGroup">Là function trả về subGroup, phục vụ cho GSM Tracking</param>
    /// <param name="getUserType">Là function trả về userType, phục vụ cho GSM Tracking</param>
    public static void LogImpression(RewardedAd ad, AdValue adValue, string adUnitId, Func<string> getTargetLevel, Func<string> getGroup = null, Func<string> getSubGroup = null, Func<string> getUserType = null)
    {
        if (ad == null || adValue == null) return;
        string adFormat = "rewarded";
        string adUnitName = "Rewarded";
        var responseInfo = ad.GetResponseInfo();
        if (responseInfo == null) return;
        var adapterResponseInfo = responseInfo.GetLoadedAdapterResponseInfo();
        if (adapterResponseInfo == null) return;
        string adsSourceName = "na";
        try
        {
            adsSourceName = adapterResponseInfo.AdSourceName;
        }
        catch (Exception ex)
        {
            Debug.LogError("Get AdsSourceName Error: " + ex);
        }
        LogFirebaseImpression(adValue, adsSourceName, adUnitName, adFormat);
        LogAdjustImpression(adValue, adsSourceName, adUnitName, adFormat);
        LogGSMImpression(adValue, adsSourceName, adFormat, adUnitId, getTargetLevel, getGroup, getSubGroup, getUserType);
    }
    /// <summary>
    /// Dùng để Log AdImpression lên Firebase, Adjust, GSM
    /// </summary>
    /// <param name="ad">Là đối tượng của RewardedInterstitialAd</param>
    /// <param name="adValue">Là giá trị adValue của event ad.OnAdPaid+=(AdValue adValue)</param>
    /// <param name="getTargetLevel">Là function trả về targetLevel, phục vụ cho GSM Tracking</param>
    /// <param name="getGroup">Là function trả về giá trị group, phục vụ cho GSM Tracking</param>
    /// <param name="getSubGroup">Là function trả về subGroup, phục vụ cho GSM Tracking</param>
    /// <param name="getUserType">Là function trả về userType, phục vụ cho GSM Tracking</param>
    public static void LogImpression(RewardedInterstitialAd ad, AdValue adValue, string adUnitId, Func<string> getTargetLevel, Func<string> getGroup = null, Func<string> getSubGroup = null, Func<string> getUserType = null)
    {
        if (ad == null || adValue == null) return;
        string adFormat = "interstitial_reward";
        string adUnitName = "Interstitial Reward";
        var responseInfo = ad.GetResponseInfo();
        if (responseInfo == null) return;
        var adapterResponseInfo = responseInfo.GetLoadedAdapterResponseInfo();
        if (adapterResponseInfo == null) return;
        string adsSourceName = "na";
        try
        {
            adsSourceName = adapterResponseInfo.AdSourceName;
        }
        catch (Exception ex)
        {
            Debug.LogError("Get AdsSourceName Error: " + ex);
        }
        LogFirebaseImpression(adValue, adsSourceName, adUnitName, adFormat);
        LogAdjustImpression(adValue, adsSourceName, adUnitName, adFormat);
        LogGSMImpression(adValue, adsSourceName, adFormat, adUnitId, getTargetLevel, getGroup, getSubGroup, getUserType);
    }
    public static void LogImpressionBanner300x250(BannerView ad, AdValue adValue, string adUnitId, Func<string> getTargetLevel, Func<string> getGroup = null, Func<string> getSubGroup = null, Func<string> getUserType = null)
    {
        if (ad == null || adValue == null) return;
        string adFormat = "banner300x250";
        string adUnitName = "Banner 300x250";
        var responseInfo = ad.GetResponseInfo();
        if (responseInfo == null) return;
        var adapterResponseInfo = responseInfo.GetLoadedAdapterResponseInfo();
        if (adapterResponseInfo == null) return;
        string adsSourceName = "na";
        try
        {
            adsSourceName = adapterResponseInfo.AdSourceName;
        }
        catch (Exception ex)
        {
            Debug.LogError("Get AdsSourceName Error: " + ex);
        }
        LogFirebaseImpression(adValue, adsSourceName, adUnitName, adFormat);
        LogAdjustImpression(adValue, adsSourceName, adUnitName, adFormat);
        LogGSMImpression(adValue, adsSourceName, adFormat, adUnitId, getTargetLevel, getGroup, getSubGroup, getUserType);
    }
    private static void LogAdjustImpression(AdValue adValue, string adSourceName, string adUnitName, string adFormat)
    {
        double revenue = GetAdmobRevenue(adValue);
        AdjustImpressionTracking.LogImpression(new AdjustAdRevenue("admob_sdk"), adSourceName, adUnitName, adFormat, revenue, adValue.CurrencyCode);

    }
    private static void LogFirebaseImpression(AdValue adValue, string adSourceName, string adUnitName, string nameAdFormat)
    {
        double revenue = GetAdmobRevenue(adValue);
        FirebaseImpressionTracking.LogImpression(AD_PLATFORM, adSourceName, adUnitName, nameAdFormat, revenue, adValue.CurrencyCode);
    }
    private static void LogGSMImpression(AdValue adValue, string adSourceName, string nameAdFormat, string adUnitId, Func<string> getTargetLevel = null, Func<string> getGroup = null, Func<string> getSubGroup = null, Func<string> getUserType = null)
    {
        double revenue = GetAdmobRevenue(adValue);
        GSMImpressionTracking.LogImpression(AD_PLATFORM, adSourceName, nameAdFormat, revenue, adUnitId, getTargetLevel, getGroup, getSubGroup, getUserType);
    }
    internal static double GetAdmobRevenue(AdValue adValue)
    {
        return adValue.Value / 1000000f;
    }
}
