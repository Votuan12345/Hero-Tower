/// <summary>
/// Adjustments of this script is not allowed and could break SDK functionality!
/// </summary>
#if (UNITY_EDITOR_WIN || UNITY_EDITOR_OSX || UNITY_ANDROID || UNITY_IOS || UNITY_WEBGL || UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX) && !UNITY_EDITOR_LINUX
#define ADVERTY_SUPPORTED_PLATFORM
#endif

using System;
using System.Runtime.InteropServices;
using Adverty5.AdPlacements;
using UnityEngine;

namespace Adverty5
{
    public static class Adverty
    {
        private static class AdvertyAPI
        {
#pragma warning disable CA1401
            /// <summary>
            /// Starts the Adverty USDK session with the specified launch data.
            /// </summary>
            /// <param name="launchData">The launch data</param>
            [DllImport(APIConfig.LIBRARY_NAME, CharSet = APIConfig.ADVERTY_NATIVE_CHAR_SET,
                       CallingConvention = CallingConvention.Cdecl)]
            public static extern void AdvertyStart(LaunchData launchData);

            /// <summary>
            /// Stops Adverty USDK session
            /// </summary>
            [DllImport(APIConfig.LIBRARY_NAME, CharSet = APIConfig.ADVERTY_NATIVE_CHAR_SET,
                       CallingConvention = CallingConvention.Cdecl)]
            public static extern void AdvertyStop();

            /// <summary>
            /// Updates the ads. Must be called each game tick.
            /// </summary>
            [DllImport(APIConfig.LIBRARY_NAME, CallingConvention = CallingConvention.Cdecl)]
            public static extern void AdvertyUpdate();

            /// <summary>
            /// Allow SDK to load new ads. That option enabled by default
            /// </summary>
            [DllImport(APIConfig.LIBRARY_NAME, CallingConvention = CallingConvention.Cdecl)]
            public static extern void AdvertyEnableAdRefresh();

            /// <summary>
            /// Don't allow SDK to load new ads. To allow load new ads call EnableAdRefresh
            /// </summary>
            [DllImport(APIConfig.LIBRARY_NAME, CallingConvention = CallingConvention.Cdecl)]
            public static extern void AdvertyDisableAdRefresh();

            /// <summary>
            /// Preloads ads with pre-defined extents
            /// </summary>
            /// <param name="count">Amount of PreloadingAdExtent elements</param>
            /// <param name="preloadAdsData">PreloadingAdExtent array</param>
            [DllImport(APIConfig.LIBRARY_NAME, CallingConvention = CallingConvention.Cdecl)]
            public static extern void AdvertyPreloadAds(int count, IntPtr preloadAdsData);

            /// <summary>
            /// Registers an ad placement with the specified description and callbacks.
            /// </summary>
            /// <param name="description">The ad placement description</param>
            /// <param name="callbacks">The ad placement callbacks</param>
            /// <returns>Ad placement identifier</returns>
            [DllImport(APIConfig.LIBRARY_NAME, CallingConvention = CallingConvention.Cdecl)]
            public static extern int AdvertyRegisterAdPlacement(AdPlacementDescription description,
                                                                AdPlacementCallbacks callbacks);

            /// <summary>
            /// Unregisters the ad placement with the specified ID
            /// </summary>
            /// <param name="adPlacementId">The ID of the ad placement to unregister</param>
            [DllImport(APIConfig.LIBRARY_NAME, CallingConvention = CallingConvention.Cdecl)]
            public static extern void AdvertyUnregisterAdPlacement(int adPlacementId);

            /// <summary>
            /// Sends viewability data for the specified ad placement
            /// </summary>
            [DllImport(APIConfig.LIBRARY_NAME, CallingConvention = CallingConvention.Cdecl)]
            public static extern void AdvertySendDataForViewabilityCheck(ClipSpaceViewabilityData viewabilityData);

            /// <summary>
            /// Sends viewability data for the specified ad placement which renders using screen-space
            /// </summary>
            [DllImport(APIConfig.LIBRARY_NAME, CallingConvention = CallingConvention.Cdecl)]
            public static extern void AdvertySendDataForScreenSpaceViewabilityCheck(
                ScreenSpaceViewabilityData viewabilityData);

            /// <summary>
            /// Notify ad placement of click
            /// </summary>
            /// <param name="adPlacementId">The ID of the ad placement that was clicked</param>
            /// <returns> A boolean which indicates was click handled or not</returns>
            [DllImport(APIConfig.LIBRARY_NAME, CallingConvention = CallingConvention.Cdecl)]
            public static extern bool AdvertyClickOnAdPlacement(int adPlacementId);

            /// <summary>
            /// Retrieves the version of the SDK
            /// </summary>
            /// <returns>A string containing the version of the SDK</returns>
            [DllImport(APIConfig.LIBRARY_NAME, CallingConvention = CallingConvention.Cdecl)]
            public static extern IntPtr AdvertyGetSDKVersion();

            /// <summary>
            /// Update user description
            /// </summary>
            /// <param name="userData">The user data</param>
            [DllImport(APIConfig.LIBRARY_NAME, CallingConvention = CallingConvention.Cdecl)]
            public static extern void AdvertySetUserData(UserData userData);
#pragma warning restore CA1401
        }

        public static void Start(LaunchData launchData)
        {
#if ADVERTY_SUPPORTED_PLATFORM
            AdvertyAPI.AdvertyStart(launchData);
#else
            LogUnsupportedPlatformError();
#endif
        }

        public static void Stop()
        {
#if ADVERTY_SUPPORTED_PLATFORM
            AdvertyAPI.AdvertyStop();
#else
            LogUnsupportedPlatformError();
#endif
        }

        public static void Update()
        {
#if ADVERTY_SUPPORTED_PLATFORM
            AdvertyAPI.AdvertyUpdate();
#else
            LogUnsupportedPlatformError();
#endif
        }

        public static void EnableAdRefresh()
        {
#if ADVERTY_SUPPORTED_PLATFORM
            AdvertyAPI.AdvertyEnableAdRefresh();
#else
            LogUnsupportedPlatformError();
#endif
        }

        public static void DisableAdRefresh()
        {
#if ADVERTY_SUPPORTED_PLATFORM
            AdvertyAPI.AdvertyDisableAdRefresh();
#else
            LogUnsupportedPlatformError();
#endif
        }

        public static void PreloadAds(int count, IntPtr preloadAdsData)
        {
#if ADVERTY_SUPPORTED_PLATFORM
            AdvertyAPI.AdvertyPreloadAds(count, preloadAdsData);
#else
            LogUnsupportedPlatformError();
#endif
        }

        public static int RegisterAdPlacement(AdPlacementDescription description, AdPlacementCallbacks callbacks)
        {
#if ADVERTY_SUPPORTED_PLATFORM
            return AdvertyAPI.AdvertyRegisterAdPlacement(description, callbacks);
#else
            LogUnsupportedPlatformError();
            return 0;
#endif
        }

        public static void UnregisterAdPlacement(int adplacementId)
        {
#if ADVERTY_SUPPORTED_PLATFORM
            AdvertyAPI.AdvertyUnregisterAdPlacement(adplacementId);
#else
            LogUnsupportedPlatformError();
#endif
        }

        public static void SendDataForViewabilityCheck(ClipSpaceViewabilityData viewabilityData)
        {
#if ADVERTY_SUPPORTED_PLATFORM
            AdvertyAPI.AdvertySendDataForViewabilityCheck(viewabilityData);
#else
            LogUnsupportedPlatformError();
#endif
        }

        public static void SendDataForScreenSpaceViewabilityCheck(ScreenSpaceViewabilityData viewabilityData)
        {
#if ADVERTY_SUPPORTED_PLATFORM
            AdvertyAPI.AdvertySendDataForScreenSpaceViewabilityCheck(viewabilityData);
#else
            LogUnsupportedPlatformError();
#endif
        }

        public static bool ClickOnAdPlacement(int adPlacementId)
        {
#if ADVERTY_SUPPORTED_PLATFORM
            return AdvertyAPI.AdvertyClickOnAdPlacement(adPlacementId);
#else
            LogUnsupportedPlatformError();
            return false;
#endif
        }

        public static IntPtr GetSDKVersion()
        {
#if ADVERTY_SUPPORTED_PLATFORM
            return AdvertyAPI.AdvertyGetSDKVersion();
#else
            LogUnsupportedPlatformError();
            return IntPtr.Zero;
#endif
        }

        public static void SetUserData(UserData userData)
        {
#if ADVERTY_SUPPORTED_PLATFORM
            AdvertyAPI.AdvertySetUserData(userData);
#else
            LogUnsupportedPlatformError();
#endif
        }

        private static bool IsUnsupportedPlatformLogged = false;

        public static void LogUnsupportedPlatformError()
        {
            if (!IsUnsupportedPlatformLogged)
            {
                UnityEngine.Debug.LogWarning("Adverty does not support running platform");
                IsUnsupportedPlatformLogged = true;
            }
        }
    }
}
