using System;
using GSM.Ads;
using GSM.Models;
using UnityEngine;

namespace GSM.Ads.Core
{
    /// <summary>
    /// Central Event Bus for all Ads operations.
    /// Acts as the communication bridge between AdInhouse, AdManager, and AdsCoordinator.
    /// Following the Coordinator pattern to minimize coupling.
    /// </summary>
    public static class AdsEvents
    {
        // ==========================================
        // Requests from Game/Views to Show Ads
        // ==========================================

        /// <summary>
        /// Fired when the game requests to show a Video Reward Ad.
        /// Coordinator listens to this to decide which Module (InHouse/OutHouse) should show it.
        /// Action1: onUserEarnedReward callback
        /// Action2: onAdClosed callback
        /// </summary>
        public static event Action<Action, Action, Action> OnVideoAdRequested;

        /// <summary>
        /// Fired when the game requests to show an Interstitial Ad.
        /// Coordinator listens to this to decide which Module (InHouse/OutHouse) should show it.
        /// Action1: OnShowCompleted callback
        /// Action2: onAdClosed callback
        /// </summary>
        public static event Action<Action, Action, Action> OnInterstitialRequested;


        // ==========================================
        // Lifecycle and State Events
        // ==========================================

        /// <summary>
        /// Fired when an Ad is successfully shown.
        /// string: Module name that showed it (e.g., "AdInhouse", "AdManager")
        /// GSMAdsType: The type of ad shown
        /// </summary>
        public static event Action<string, GSMAdsType> OnAdShown;

        /// <summary>
        /// Fired when an Ad fails to show / load.
        /// Coordinator listens to this to trigger the fallback strategy.
        /// string: Module name that failed
        /// GSMAdsType: The type of ad that failed
        /// Exception: The error reason (optional)
        /// </summary>
        public static event Action<string, GSMAdsType, Exception> OnAdFailed;

        /// <summary>
        /// Fired when an Ad is clicked by the user.
        /// </summary>
        public static event Action<GSMAdsType, string> OnAdClicked;

        /// <summary>
        /// Fired when an Ad is closed by the user.
        /// </summary>
        public static event Action<GSMAdsType> OnAdClosed;


        // ==========================================
        // Event Invokers
        // ==========================================

        public static void RaiseVideoAdRequested(Action onUserEarnedReward, Action onAdClosed, Action onShowFail = null)
        {
            try
            {
                OnVideoAdRequested?.Invoke(onUserEarnedReward, onAdClosed, onShowFail);
            }
            catch (Exception ex)
            {
                GSMAdManagerTracking.AdsEvtRewardVideoEx();
                Debug.LogError("[AdsEvents] RaiseVideoAdRequested: " + ex);
                throw;
            }
        }

        public static void RaiseInterstitialRequested(Action onShowCompleted, Action onAdClosed, Action onShowFail = null)
        {
            try
            {
                OnInterstitialRequested?.Invoke(onShowCompleted, onAdClosed, onShowFail);
            }
            catch (Exception ex)
            {
                GSMAdManagerTracking.AdsEvtInterstitialEx();
                Debug.LogError("[AdsEvents] RaiseInterstitialRequested: " + ex);
                throw;
            }
        }

        public static void RaiseAdShown(string moduleName, GSMAdsType type)
        {
            OnAdShown?.Invoke(moduleName, type);
        }

        public static void RaiseAdFailed(string moduleName, GSMAdsType type, Exception ex = null)
        {
            OnAdFailed?.Invoke(moduleName, type, ex);
        }

        public static void RaiseAdClicked(GSMAdsType type, string id = "")
        {
            OnAdClicked?.Invoke(type, id);
        }

        public static void RaiseAdClosed(GSMAdsType type)
        {
            OnAdClosed?.Invoke(type);
        }
    }
}
