using GSM.Analytics;
using GSM.Core;
using System;
using UnityEngine;

internal class GSMImpressionTracking
{
    private const string pluginVersion = "0.0.1.2";
    public static string GetPluginVersion() => pluginVersion;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void PluginInfo()
    {
        GSMCore.Instance.SendSdkInfo("log Impression", GetPluginVersion());
    }
    internal static void LogImpression(string adPlatform, string adSource, string adFormat, double revenue, string adUnitId, Func<string> getTargetLevel = null, Func<string> getGroup = null, Func<string> getSubGroup = null, Func<string> getUserType = null)
    {
        if (getTargetLevel != null)
        {
            string targetLevel = getTargetLevel();

            string group = "";
            if (getGroup != null)
            {
                group = getGroup();
            }
            string subGroup = "";
            if (getSubGroup != null)
            {
                subGroup = getSubGroup();
            }
            string userType = "";
            if (getUserType != null)
            {
                userType = getUserType();
            }
            GSMAnalytics.AdImpressionLog(targetLevel, adPlatform, adSource, adFormat, revenue, adUnitId, group, userType, subGroup);
        }
    }
}
