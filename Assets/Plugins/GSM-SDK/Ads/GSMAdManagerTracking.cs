using GSM.Analytics;
using GSM.Models;
using UnityEngine;

namespace GSM.Ads
{
    /// <summary>
    /// Counter tracking cho luồng GSM Ads (manager, event bus, coordinator, presenters).
    /// CounterType: GSM_Ad_Issue
    /// </summary>
    public static class GSMAdManagerTracking
    {
        private const string CounterType = "GSM_Ad_Issue";

        private static void CounterLog(string p)
        {
            GSMAnalytics.CounterLog(new CounterItem[] {
                new CounterItem(p, (long)Time.time)
            }, CounterType);
        }

        public static void MgrInitEx() => CounterLog("mgr_init_ex");
        public static void MgrIsRewardVideoReadyEx() => CounterLog("mgr_is_reward_video_ready_ex");
        public static void MgrIsInterstitialReadyEx() => CounterLog("mgr_is_interstitial_ready_ex");

        public static void AdsEvtRewardVideoEx() => CounterLog("ads_evt_reward_video_ex");
        public static void AdsEvtInterstitialEx() => CounterLog("ads_evt_interstitial_ex");

        public static void CoordRewardVideoEx() => CounterLog("coord_reward_video_ex");
        public static void CoordInterstitialEx() => CounterLog("coord_interstitial_ex");

        public static void OutRewardVideoShowEx() => CounterLog("out_reward_video_show_ex");
        public static void OutInterstitialSdkShowEx() => CounterLog("out_interstitial_sdk_show_ex");
        public static void OutInterstitialOnCompletedEx() => CounterLog("out_interstitial_on_completed_ex");
        public static void OutIsRewardVideoReadyEx() => CounterLog("out_is_reward_video_ready_ex");
        public static void OutIsInterstitialReadyEx() => CounterLog("out_is_interstitial_ready_ex");

        public static void InhouseRewardVideoEx() => CounterLog("inhouse_reward_video_ex");
        public static void InhouseInterstitialEx() => CounterLog("inhouse_interstitial_ex");
        public static void InhouseIconEx() => CounterLog("inhouse_icon_ex");
    }
}
