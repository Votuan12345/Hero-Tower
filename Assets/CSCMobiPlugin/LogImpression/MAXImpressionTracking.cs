
using AdjustSdk;
using System;

public class MAXImpressionTracking
{
    /// <summary>
    /// Dùng để log Impression lên Firebase, Adjust, GSM
    /// </summary>
    /// <param name="impressionData">là giá trị nhận được</param>
    /// <param name="getTargetLevel">Là function trả về targetLevel, phục vụ cho GSM Tracking</param>
    /// <param name="getGroup">Là function trả về giá trị group, phục vụ cho GSM Tracking</param>
    /// <param name="getSubGroup">Là function trả về subGroup, phục vụ cho GSM Tracking</param>
    /// <param name="getUserType">Là function trả về userType, phục vụ cho GSM Tracking</param>
    public static void LogImpression(MaxSdkBase.AdInfo impressionData,string adUnitId, Func<string> getTargetLevel,  Func<string> getGroup = null, Func<string> getSubGroup = null, Func<string> getUserType = null)
    {
        if (impressionData == null) return;
        LogImpression(impressionData.NetworkName, impressionData.AdUnitIdentifier, impressionData.AdFormat, impressionData.Placement, impressionData.Revenue, adUnitId, getTargetLevel, getGroup, getSubGroup, getUserType);
    }
    /// <summary>
    /// 
    /// </summary>
    /// <param name="adSource">Là nguồn Ad</param>
    /// <param name="adUnitName">Là tên loại Ad</param>
    /// <param name="adFormat">là định dạng của Ad</param>
    /// <param name="placement"></param>
    /// <param name="revenue">là doanh thu nhận được từ Ad</param>
    /// <param name="getTargetLevel">Là function trả về targetLevel, phục vụ cho GSM Tracking</param>
    /// <param name="getGroup">Là function trả về giá trị group, phục vụ cho GSM Tracking</param>
    /// <param name="getSubGroup">Là function trả về subGroup, phục vụ cho GSM Tracking</param>
    /// <param name="getUserType">Là function trả về userType, phục vụ cho GSM Tracking</param>
    public static void LogImpression(string adSource, string adUnitName, string adFormat, string placement, double revenue, string adUnitId, Func<string> getTargetLevel, Func<string> getGroup = null, Func<string> getSubGroup = null, Func<string> getUserType = null)
    {
        if (revenue == 1f) return;
        string adPlatform = "AppLovin";
        FirebaseImpressionTracking.LogImpression(adPlatform, adSource, adUnitName, adFormat, revenue);
        AdjustImpressionTracking.LogImpression(new AdjustAdRevenue("applovin_max_sdk"), adSource, adUnitName, adFormat, revenue, "USD", placement);
        GSMImpressionTracking.LogImpression(adPlatform, adSource, adFormat, revenue, adUnitId, getTargetLevel, getGroup, getSubGroup, getUserType);
    }

}
