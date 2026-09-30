#if (UNITY_EDITOR_WIN || UNITY_EDITOR_OSX || UNITY_ANDROID || UNITY_IOS || UNITY_WEBGL || UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX) && !UNITY_EDITOR_LINUX
#define ADVERTY_SUPPORTED_PLATFORM
#endif
/// <summary>
/// Adjustments of this script is not allowed and could break SDK functionality!
/// </summary>
using System;
using System.Runtime.InteropServices;
using AOT;
using UnityEngine;

namespace Adverty5
{
    public static class AdvertyUnityPlugin
    {
        private static class AdvertyUnityPluginAPI
        {
#pragma warning disable CA1401

#if UNITY_ANDROID && !UNITY_EDITOR
            [DllImport(APIConfig.LIBRARY_NAME)]
            public static extern void UnityLoadAdvertyPluginWithActivity(
                IntPtr loggerFuncPtr, IntPtr activity, [MarshalAs(UnmanagedType.LPStr)] string graphicsDeviceVersion);
#else
            [DllImport(APIConfig.LIBRARY_NAME)]
            public static extern void UnityLoadAdvertyPlugin(IntPtr loggerFuncPtr);
#endif

            [DllImport(APIConfig.LIBRARY_NAME)]
            public static extern IntPtr GetRenderUpdate();

            [DllImport(APIConfig.LIBRARY_NAME)]
            public static extern int UnityGetGraphicsEventIdOutsideRenderPass();

            [DllImport(APIConfig.LIBRARY_NAME)]
            public static extern int UnityGetGraphicsEventIdInsideRenderPass();
#pragma warning restore CA1401
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = APIConfig.ADVERTY_NATIVE_CHAR_SET)]
        public delegate void LoggerDelegate([MarshalAs(UnmanagedType.LPWStr)] string str, int verbosity);

        private static LoggerDelegate loggerDelegate;

        [MonoPInvokeCallback(typeof(LoggerDelegate))]
        public static void LoggerCallBackFunction([MarshalAs(UnmanagedType.LPWStr)] string str, int verbosity)
        {
            switch (verbosity)
            {
            case 2:
                Debug.LogWarning(str);
                break;
            case 3:
            case 4:
                Debug.LogError(str);
                break;
            default:
                Debug.Log(str);
                break;
            }
        }

        public static IntPtr GetRenderUpdate()
        {
#if ADVERTY_SUPPORTED_PLATFORM
            return AdvertyUnityPluginAPI.GetRenderUpdate();
#else
            return IntPtr.Zero;
#endif
        }

        private static int graphicsEventIdInsideRenderPass = 0;
        private static int graphicsEventIdOutsideRenderPass = 0;

#if UNITY_ANDROID && !UNITY_EDITOR
        public static void LoadAdvertyPlugin(IntPtr activity)
        {
#if ADVERTY_SUPPORTED_PLATFORM
            string deviceVersion = SystemInfo.graphicsDeviceVersion;
            loggerDelegate = LoggerCallBackFunction;
            AdvertyUnityPluginAPI.UnityLoadAdvertyPluginWithActivity(
                Marshal.GetFunctionPointerForDelegate(loggerDelegate), activity, deviceVersion);
#else
            Adverty.LogUnsupportedPlatformError();
#endif
        }
#else
        public static void LoadAdvertyPlugin()
        {
            loggerDelegate = LoggerCallBackFunction;
#if ADVERTY_SUPPORTED_PLATFORM
            AdvertyUnityPluginAPI.UnityLoadAdvertyPlugin(Marshal.GetFunctionPointerForDelegate(loggerDelegate));
#else
            Adverty.LogUnsupportedPlatformError();
#endif
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void LoadPluginInRuntime()
        {
#if ADVERTY_SUPPORTED_PLATFORM
#if UNITY_ANDROID && !UNITY_EDITOR
            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    if (activity != null)
                    {
                        IntPtr activityPtr = activity.GetRawObject();
                        if (activityPtr != IntPtr.Zero)
                        {
                            LoadAdvertyPlugin(activityPtr);
                        }
                        else
                        {
                            Debug.LogError("Adverty: Failed to fetch com.unity3d.player.UnityPlayer.currentActivity. " +
                                           "SDK will not launch");
                        }
                    }
                    else
                    {
                        Debug.LogError("Adverty: Failed to fetch com.unity3d.player.UnityPlayer.currentActivity. SDK " +
                                       "will not launch");
                    }
                }
            }
#else
            LoadAdvertyPlugin();
#endif
#endif
        }

        public static int GetGraphicsEventIdOutsideRenderPass()
        {
#if ADVERTY_SUPPORTED_PLATFORM
            if (graphicsEventIdOutsideRenderPass == 0)
            {
                graphicsEventIdOutsideRenderPass = AdvertyUnityPluginAPI.UnityGetGraphicsEventIdOutsideRenderPass();
            }
#endif
            return graphicsEventIdOutsideRenderPass;
        }

        public static int GetGraphicsEventIdInsideRenderPass()
        {
#if ADVERTY_SUPPORTED_PLATFORM
            if (graphicsEventIdInsideRenderPass == 0)
            {
                graphicsEventIdInsideRenderPass = AdvertyUnityPluginAPI.UnityGetGraphicsEventIdInsideRenderPass();
            }
#endif
            return graphicsEventIdInsideRenderPass;
        }
    }
}
