using AdjustSdk;
using GoogleMobileAds.Api;
using System;

public class AdmobNativeAdFullTracking
{
    /// <summary>
    /// Dùng để Log AdImpression lên Firebase, Adjust, GSM
    /// </summary>
    /// <param name="ad">Là đối tượng của NativeAd</param>
    /// <param name="adValue">Là giá trị adValue của event ad.OnAdPaid+=(AdValue adValue)</param>
    /// <param name="getTargetLevel">Là function trả về targetLevel, phục vụ cho GSM Tracking</param>
    /// <param name="getGroup">Là function trả về giá trị group, phục vụ cho GSM Tracking</param>
    /// <param name="getSubGroup">Là function trả về subGroup, phục vụ cho GSM Tracking</param>
    /// <param name="getUserType">Là function trả về userType, phục vụ cho GSM Tracking</param>
    public static void LogImpression(string adSourceName, AdValue adValue, string adUnitId, Func<string> getTargetLevel, Func<string> getGroup = null, Func<string> getSubGroup = null, Func<string> getUserType = null)
    {
        if (adValue == null) return;
        string adFormat = "native_ad";
        string adUnitName = "Native Ad";
        string adsSourceName = !string.IsNullOrEmpty(adUnitName) ? adUnitName : "n/a";
        LogFirebaseImpression(adValue, adsSourceName, adUnitName, adFormat);
        LogAdjustImpression(adValue, adsSourceName, adUnitName, adFormat);
        LogGSMImpression(adValue, adsSourceName, adFormat, adUnitId, getTargetLevel, getGroup, getSubGroup, getUserType);
    }
    private static void LogAdjustImpression(AdValue adValue, string adsSourceName, string adUnitName, string adFormat)
    {
        double revenue = AdmobMediationTracking.GetAdmobRevenue(adValue);
        AdjustImpressionTracking.LogImpression(new AdjustAdRevenue("admob_sdk"), adsSourceName, adUnitName, adFormat, revenue, adValue.CurrencyCode);

    }
    private static void LogFirebaseImpression(AdValue adValue, string adsSourceName, string adUnitName, string nameAdFormat)
    {
        double revenue = AdmobMediationTracking.GetAdmobRevenue(adValue);
        FirebaseImpressionTracking.LogImpression(AdmobMediationTracking.AD_PLATFORM, adsSourceName, adUnitName, nameAdFormat, revenue, adValue.CurrencyCode);
    }
    private static void LogGSMImpression(AdValue adValue, string adsSourceName, string nameAdFormat, string adUnitId, Func<string> getTargetLevel = null, Func<string> getGroup = null, Func<string> getSubGroup = null, Func<string> getUserType = null)
    {
        double revenue = AdmobMediationTracking.GetAdmobRevenue(adValue);
        GSMImpressionTracking.LogImpression(AdmobMediationTracking.AD_PLATFORM, adsSourceName, nameAdFormat, revenue, adUnitId, getTargetLevel, getGroup, getSubGroup, getUserType);
    }
}
