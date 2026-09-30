using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using AOT;
using UnityEngine;
using UnityEngine.Rendering;

namespace Adverty5
{
    public static class AdvertySDK
    {
        /// <summary>
        /// Called when an ad is ready to be displayed
        /// </summary>
        public static event Action<double, int, int> AdReadyEvent = delegate {};
        /// <summary>
        /// Called when the browser is opened as a result of user interaction
        /// </summary>
        public static event Action BrowserOpenEvent = delegate {};
        /// <summary>
        /// Called when the browser is closed
        /// </summary>
        public static event Action BrowserCloseEvent = delegate {};
        /// <summary>
        /// Called when the ad preview is opened as a result of user interaction
        /// </summary>
        public static event Action<int, int, int, int> PreviewOpenEvent = delegate {};
        /// <summary>
        /// Called when the ad preview is closed
        /// </summary>
        public static event Action PreviewCloseEvent = delegate {};
        /// <summary>
        /// Called when an ad is viewed
        /// </summary>
        public static event Action<int> AdViewedEvent = delegate {};

        public static bool IsInitialized { get; private set; }

        private static LaunchData launchData;

        private static GameObject AdvertyGameObject;

        /// <summary>
        /// Initializes Adverty SDK.
        /// After call Init function calling AdvertySDK.Set... methods is not allowed and will not modify configuration.
        /// Call Terminate to be able to setup SDK again with new settings.
        /// </summary>
        public static void Init()
        {
            if (InitializationCheck("Init"))
            {
                return;
            }

#if !UNITY_6000_0_OR_NEWER
            Debug.LogWarningFormat("Unity {0} is not supported. Consider update project to " +
                                       "Unity 6.0 LTS to use new Adverty SDK features",
                                   Application.unityVersion);
            return;
#endif

            if (launchData.Equals(default(LaunchData)))
            {
                launchData =
                    new LaunchData { apiKey = AdvertySettings.APIKey, sandboxMode = AdvertySettings.SandboxMode,
                                     userData = UserDataBuilder.GetDefault(),
                                     engineData = EngineDataGenerator.GetEngineData(),
                                     enableImpViz = AdvertySettings.EnableImpViz };
            }
            else
            {
                launchData.apiKey = AdvertySettings.APIKey;
                launchData.sandboxMode = AdvertySettings.SandboxMode;
                launchData.enableImpViz = AdvertySettings.EnableImpViz;
                launchData.engineData = EngineDataGenerator.GetEngineData();
            }

            launchData.callbacks.OnAdReadyCallback = OnAdReady;
            launchData.callbacks.OnAdViewedCallback = OnAdViewed;
            launchData.callbacks.OnBrowserOpenCallback = OnBrowserOpenCallback;
            launchData.callbacks.OnBrowserClosedCallback = OnBrowserCloseCallback;
            launchData.callbacks.OnPreviewOpenedCallback = OnPreviewOpenedCallback;
            launchData.callbacks.OnPreviewClosedCallback = OnPreviewCloseCallback;

            IsInitialized = true;

            AdvertyGameObject = new GameObject("AdvertyGameObject");
            AdvertyGameObject.AddComponent<AdvertySDKLooper>();
            UnityEngine.Object.DontDestroyOnLoad(AdvertyGameObject);

            RenderLooper.Init();
            AdvertyPlacementViewabilityCheck.Init();
            Adverty.Start(launchData);
            AdPreloader.PreloadIfDirty();
            UserDataBuilder.FreeGPPSidGCHandle();
        }

        /// <summary>
        /// Terminates and Destroys SDK control objects on scene
        /// </summary>
        public static void Terminate()
        {
            Adverty.Stop();

            AdvertyPlacementViewabilityCheck.Terminate();
            RenderLooper.Terminate();

            if (AdvertyGameObject != null)
            {
                UnityEngine.Object.Destroy(AdvertyGameObject);
            }

            IsInitialized = false;

            launchData = default(LaunchData);

            UserDataBuilder.FreeGPPSidGCHandle();
        }

        /// <summary>
        /// Set MainCamera. If game uses multiple scenes with placements,
        /// consider use Init() Terminate() calls on each scene to be able to track correct camera.
        /// Alternatively use custom AdvertyLoader and use correct camera in AddLooper() and AddViewabilityCheck()
        /// </summary>
        /// <param name="camera"></param>
        public static void SetMainCamera(Camera camera)
        {
            if (camera == null)
            {
                Debug.LogError("You can't set null camera to AdvertySDK.");
            }

            AdvertyPlacementViewabilityCheck.SetMainCamera(camera);
            RenderLooper.SetMainCamera(camera);
        }

        /// <summary>
        /// Set user's gender
        /// </summary>
        /// <param name="gender">Gender enumeration value</param>
        public static void SetUserGender(Gender gender)
        {
            if (InitializationCheck("SetUserGender"))
            {
                return;
            }

            launchData.userData.gender = gender;
        }

        /// <summary>
        /// Set user's year of birth
        /// </summary>
        /// <param name="yearOfBirth">Year of birth</param>
        public static void SetUserYearOfBirth(int yearOfBirth)
        {
            if (InitializationCheck("SetUserYearOfBirth"))
            {
                return;
            }

            launchData.userData.yearOfBirth = yearOfBirth;
        }

        /// <summary>
        /// Specifies whether the user is subject to COPPA regulations.
        /// </summary>
        /// <param name="coppa">Indicates whether the user is subject to COPPA regulations</param>
        public static void SetUseCOPPA(bool coppa)
        {
            if (InitializationCheck("SetUseCOPPA"))
            {
                return;
            }

            launchData.userData.COPPA = coppa;
        }

        /// <summary>
        /// Sets the user consent status for ad serving and regulatory compliance.
        /// </summary>
        /// <param name="consented">Indicates whether user consent has been granted</param>
        public static void SetConsented(bool consented)
        {
            if (InitializationCheck("SetConsented"))
            {
                return;
            }

            launchData.userData.consented = consented;
        }

        /// <summary>
        /// Set GDPR consent string
        /// </summary>
        /// <param name="consentString">GDPR consent string</param>
        public static void SetConsentString(string consentString)
        {
            if (InitializationCheck("SetConsentString"))
            {
                return;
            }

            launchData.userData.consentString = consentString;
        }

        /// <summary>
        /// Set GPP consent string used for CCPA and other applicable regulations
        /// </summary>
        /// <param name="gppConsentString">GPP-driven consent string</param>
        public static void SetGPPConsentString(string gppConsentString)
        {
            if (InitializationCheck("SetGPPConsentString"))
            {
                return;
            }

            launchData.userData.gppConsentString = gppConsentString;
        }

        /// <summary>
        /// Set GPP Section ID (GPPSID) array
        /// </summary>
        /// <param name="gppsids">Pointer to an array of GPP section IDs</param>
        public static void SetGPPSid(int[] gppsids)
        {
            if (InitializationCheck("SetGPPSid"))
            {
                return;
            }

            launchData.userData.SetGPPSids(gppsids);
        }

        /// <summary>
        /// Allows to set complete UserData filled by user
        /// </summary>
        /// <param name="userData">UserData object</param>
        public static void SetUserData(UserData userData)
        {
            if (InitializationCheck("SetUserData"))
            {
                return;
            }

            launchData.userData = userData;
        }

        [MonoPInvokeCallback(typeof(AdViewedCallback))]
        private static void OnAdViewed(int placementId)
        {
            AdViewedEvent?.Invoke(placementId);
        }

        [MonoPInvokeCallback(typeof(AdReadyCallback))]
        private static void OnAdReady(double price, int width, int height)
        {
            AdReadyEvent?.Invoke(price, width, height);
        }

        [MonoPInvokeCallback(typeof(PreviewOpenedCallback))]
        private static void OnPreviewOpenedCallback(int x, int y, int width, int height)
        {
            PreviewOpenEvent?.Invoke(x, y, width, height);
        }

        [MonoPInvokeCallback(typeof(PreviewClosedCallback))]
        private static void OnPreviewCloseCallback()
        {
            PreviewCloseEvent?.Invoke();
        }

        [MonoPInvokeCallback(typeof(BrowserOpenCallback))]
        private static void OnBrowserOpenCallback()
        {
            BrowserOpenEvent?.Invoke();
        }

        [MonoPInvokeCallback(typeof(BrowserClosedCallback))]
        private static void OnBrowserCloseCallback()
        {
            BrowserCloseEvent?.Invoke();
        }

        /// <summary>
        /// Set ad sizes for ad preload right after SDK initialized. Can be called before Init
        /// </summary>
        /// <param name="preloadingAdSizes">PreloadingAdExtent array</param>
        public static void SetAdPreload(PreloadingAdExtent[] preloadingAdSizes)
        {
            if (IsInitialized)
            {
                Debug.LogWarning("You should not call SetAdPreload after AdvertySDK.Init(). Call " +
                                 "AdvertySDK.Terminate() first. Alternatively use AdvertySDK.PreloadAds() method to " +
                                 "preload ads any time after SDK beeing initialized");
                return;
            }

            AdPreloader.SetPreloadData(preloadingAdSizes);
        }

        /// <summary>
        /// Preload ads instantly by passing PreloadingAdExtent array. Should be called after Init
        /// </summary>
        /// <param name="preloadingAdSizes">PreloadingAdExtent array</param>
        public static void PreloadAds(PreloadingAdExtent[] preloadingAdSizes)
        {
            if (!IsInitialized)
            {
                Debug.LogWarning("You can't call PreloadAds when SDK is not initialized. Use SetAdPreload to " +
                                 "configure preloadable ad sizes before calling AdvertySDK.Init()");
                return;
            }
            AdPreloader.SetPreloadData(preloadingAdSizes);
            AdPreloader.PreloadIfDirty();
        }

        /// <summary>
        /// Allow SDK to load new ads. Enabled by default
        /// </summary>
        public static void EnableAdRefresh()
        {
            if (!IsInitialized)
            {
                Debug.LogWarning(
                    "You can't call EnableAdRefresh when SDK is not initialized. Call AdvertySDK.Init first");
                return;
            }

            Adverty.EnableAdRefresh();
        }

        /// <summary>
        /// Restrict SDK to load new ads. To allow load ads call AdvertySDK.EnableAdRefresh()
        /// </summary>
        public static void DisableAdRefresh()
        {
            if (!IsInitialized)
            {
                Debug.LogWarning(
                    "You can't call DisableAdRefresh when SDK is not initialized. Call AdvertySDK.Init first");
                return;
            }
            Adverty.DisableAdRefresh();
        }

        internal static bool InitializationCheck(string methodName)
        {
            if (IsInitialized)
            {
                Debug.LogWarningFormat(
                    "You should not call AdvertySDK.{0} after AdvertySDK.Init(). Call AdvertySDK.Terminate() first",
                    methodName);
            }

            return IsInitialized;
        }

        internal static void Update()
        {
            Adverty.Update();
            AdvertyPlacementViewabilityCheck.Update();
        }
    }

    internal static class RenderLooper
    {
        private static Camera MainCamera;

        internal static void Init()
        {
            if (GraphicsSettings.currentRenderPipeline != null)
            {
                RenderPipelineManager.endContextRendering += OnContextFinishRendering;
            }
            else
            {
                Camera.onPostRender += OnCameraPostRender;
            }
        }

        internal static void Terminate()
        {
            if (GraphicsSettings.currentRenderPipeline != null)
            {
                RenderPipelineManager.endContextRendering -= OnContextFinishRendering;
            }
            else
            {
                Camera.onPostRender -= OnCameraPostRender;
            }
        }

        internal static void SetMainCamera(Camera camera)
        {
            MainCamera = camera;
        }

        private static void OnCameraPostRender(Camera camera)
        {
            if (MainCamera == null)
            {
                return;
            }

            if (MainCamera == camera)
            {
                RenderUpdate();
            }
        }

        private static void OnContextFinishRendering(ScriptableRenderContext context, List<Camera> list)
        {
            RenderUpdate();
        }

        private static void RenderUpdate()
        {
            GL.IssuePluginEvent(AdvertyUnityPlugin.GetRenderUpdate(),
                                AdvertyUnityPlugin.GetGraphicsEventIdInsideRenderPass());

            GL.IssuePluginEvent(AdvertyUnityPlugin.GetRenderUpdate(),
                                AdvertyUnityPlugin.GetGraphicsEventIdOutsideRenderPass());
        }
    }

    internal static class AdPreloader
    {
        private static PreloadingAdExtent[] preloadingData;

        internal static void PreloadIfDirty()
        {
            if (preloadingData != null && preloadingData.Length > 0)
            {
                GCHandle preloadAdsHandle = GCHandle.Alloc(preloadingData, GCHandleType.Pinned);
                Adverty.PreloadAds(preloadingData.Length, preloadAdsHandle.AddrOfPinnedObject());
                preloadAdsHandle.Free();
            }

            preloadingData = null;
        }

        internal static void SetPreloadData(PreloadingAdExtent[] preloadingAdExtents)
        {
            preloadingData = preloadingAdExtents;
        }
    }

    internal static class UserDataBuilder
    {
        internal static GCHandle GPPSIDsHandle;

        internal static UserData GetDefault()
        {
            return new UserData { consented = true };
        }

        internal static UserData SetGPPSids(this UserData userData, int[] gppsids)
        {
            if (GPPSIDsHandle.IsAllocated)
            {
                GPPSIDsHandle.Free();
            }

            GPPSIDsHandle = GCHandle.Alloc(gppsids, GCHandleType.Pinned);
            userData.gppSid = GPPSIDsHandle.AddrOfPinnedObject();
            userData.gppSidCount = gppsids.Length;
            return userData;
        }

        internal static void FreeGPPSidGCHandle()
        {
            if (GPPSIDsHandle.IsAllocated)
            {
                GPPSIDsHandle.Free();
            }
        }
    }

    internal static class EngineDataGenerator
    {
        internal static EngineData GetEngineData()
        {
            return new EngineData { engineName = "Unity", engineVersion = Application.unityVersion,
                                    graphics = SystemInfo.graphicsDeviceVersion };
        }
    }

    internal static class AdvertyPlacementViewabilityCheck
    {
        private static IntPtr ViewMatrix;
        private static IntPtr ProjectionMatrix;
        private static float[] ViewMatrixArray;
        private static float[] ProjectionMatrixArray;
        private static GCHandle ViewMatrixHandle;
        private static GCHandle ProjectionMatrixHandle;
        private static Camera MainCamera;
        internal static bool IsInitialized = false;

        internal static void SetMainCamera(Camera camera)
        {
            MainCamera = camera;
        }

        internal static void Init()
        {
            IsInitialized = true;
            ViewMatrixArray = new float[16];
            ViewMatrixHandle = GCHandle.Alloc(ViewMatrixArray, GCHandleType.Pinned);
            ProjectionMatrixArray = new float[16];
            ProjectionMatrixHandle = GCHandle.Alloc(ProjectionMatrixArray, GCHandleType.Pinned);
            ViewMatrix = ViewMatrixHandle.AddrOfPinnedObject();
            ProjectionMatrix = ProjectionMatrixHandle.AddrOfPinnedObject();

            UpdateMatrices();
        }

        internal static void Update()
        {
            if (IsInitialized)
            {
                UpdateMatrices();
            }
        }

        internal static void Terminate()
        {
            IsInitialized = false;

            if (ViewMatrixHandle.IsAllocated)
            {
                ViewMatrixHandle.Free();
            }

            if (ProjectionMatrixHandle.IsAllocated)
            {
                ProjectionMatrixHandle.Free();
            }
        }

        private static void UpdateMatrices()
        {
            if (MainCamera != null)
            {
                MatrixToFloatArray(MainCamera.worldToCameraMatrix, ViewMatrixArray);
                MatrixToFloatArray(MainCamera.projectionMatrix, ProjectionMatrixArray);
            }
        }

        public static void ViewabilityCheckMatrices(int placementId, IntPtr modelMatrix, IntPtr vertices,
                                                    IntPtr normals, int vertexCount, bool isRendererEnabled)
        {
            if (!IsInitialized)
            {
                return;
            }

            ClipSpaceViewabilityData viewabilityData =
                new ClipSpaceViewabilityData { adPlacementId = placementId,
                                               vertices = vertices,
                                               normals = normals,
                                               vertexCount = vertexCount,
                                               modelMatrix = modelMatrix,
                                               viewMatrix = ViewMatrix,
                                               projectionMatrix = ProjectionMatrix,
                                               screenWidth = Screen.width,
                                               screenHeight = Screen.height,
                                               isRendererEnabled = isRendererEnabled ? 1 : 0 };

            Adverty.SendDataForViewabilityCheck(viewabilityData);
        }

        public static void ViewabilityCheckScreenSpace(int placementId, IntPtr checkPointsOnScreen, int pointsCount,
                                                       bool isRendererEnabled)
        {
            if (!IsInitialized)
            {
                return;
            }

            ScreenSpaceViewabilityData viewabilityData = new ScreenSpaceViewabilityData {
                adPlacementId = placementId,  placementPointsOnScreen = checkPointsOnScreen,
                pointsCount = pointsCount,    screenWidth = Screen.width,
                screenHeight = Screen.height, isRendererEnabled = isRendererEnabled ? 1 : 0
            };
            Adverty.SendDataForScreenSpaceViewabilityCheck(viewabilityData);
        }

        internal static void MatrixToFloatArray(Matrix4x4 matrix, float[] matrixArray)
        {
            matrixArray[0] = matrix.m00;
            matrixArray[1] = matrix.m10;
            matrixArray[2] = matrix.m20;
            matrixArray[3] = matrix.m30;
            matrixArray[4] = matrix.m01;
            matrixArray[5] = matrix.m11;
            matrixArray[6] = matrix.m21;
            matrixArray[7] = matrix.m31;
            matrixArray[8] = matrix.m02;
            matrixArray[9] = matrix.m12;
            matrixArray[10] = matrix.m22;
            matrixArray[11] = matrix.m32;
            matrixArray[12] = matrix.m03;
            matrixArray[13] = matrix.m13;
            matrixArray[14] = matrix.m23;
            matrixArray[15] = matrix.m33;
        }
    }
}
