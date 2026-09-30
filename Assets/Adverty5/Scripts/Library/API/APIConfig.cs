/// <summary>
/// Adjustments of this script is not allowed and could break SDK functionality!
/// </summary>
using System;
using System.Runtime.InteropServices;

namespace Adverty5
{
    public static class APIConfig
    {
        public const CharSet ADVERTY_NATIVE_CHAR_SET = CharSet.Unicode;
#if (UNITY_IPHONE || UNITY_WEBGL) && !UNITY_EDITOR
        public const string LIBRARY_NAME = "__Internal";
#else
        public const string LIBRARY_NAME = "AdvertyUnityPlugin";
#endif
    }

    /// <summary>
    /// Specifies the maximum texture size allowed for ad placements
    /// </summary>
    public enum AdPlacementTextureSize
    {
        /// <summary>
        /// Maximum texture size of 256 × 256 pixels
        /// </summary>
        Small = 0,
        /// <summary>
        /// Maximum texture size of 512 × 512 pixels
        /// </summary>
        Medium = 1,
        /// <summary>
        /// Maximum texture size of 1024 × 1024 pixels
        /// </summary>
        Large = 2,
        /// <summary>
        /// Maximum texture size of 2048 × 2048 pixels
        /// </summary>
        Huge = 3
    }

    /// <summary>
    /// Structure containing launch configuration data for the Adverty SDK
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = APIConfig.ADVERTY_NATIVE_CHAR_SET)]
    public struct LaunchData
    {
        /// <summary>
        /// API key provided by Adverty for SDK authentication
        /// </summary>
        public string apiKey;
        /// <summary>
        /// Indicates whether the SDK should be launched in sandbox mode for testing purposes
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool sandboxMode;
        /// <summary>
        /// User data used for ad targeting and regulatory compliance
        /// </summary>
        public UserData userData;
        /// <summary>
        /// Session callbacks for handling ad-related events
        /// </summary>
        public SessionCallbacks callbacks;
        /// <summary>
        /// Engine-related metadata for this SDK instance
        /// </summary>
        public EngineData engineData;
        /// <summary>
        /// Indicates whether ad view visualization is enabled for testing purposes
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool enableImpViz;
    }

    /// <summary>
    /// Structure containing data required to register an ad placement
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct AdPlacementRegisterData
    {
        /// <summary>
        /// Pointer to the texture buffer used by the ad placement
        /// </summary>
        public IntPtr textureBuffer;
        /// <summary>
        /// Width of the ad placement
        /// </summary>
        public int width;
        /// <summary>
        /// Height of the ad placement
        /// </summary>
        public int height;
        /// <summary>
        /// Pointer to the associated game object
        /// </summary>
        public IntPtr senderObj;
    }

    /// <summary>
    /// Structure describing an ad placement configuration
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = APIConfig.ADVERTY_NATIVE_CHAR_SET)]
    public struct AdPlacementDescription
    {
        /// <summary>
        /// Pointer to the associated game object
        /// </summary>
        public IntPtr senderObj;
        /// <summary>
        /// Indicates whether video ads are allowed for this placement
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool allowVideo;
        /// <summary>
        /// Width of the ad placement
        /// </summary>
        public float width;
        /// <summary>
        /// Height of the ad placement
        /// </summary>
        public float height;
        /// <summary>
        /// Specifies the maximum allowed texture size for the ad placement
        /// </summary>
        public AdPlacementTextureSize maxSize;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void RegisterAdPlacementCallback(AdPlacementRegisterData data);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void RegisterFailureCallback(IntPtr senderObj);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void AdPlacementActivatedCallback(IntPtr senderObj);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void AdReadyCallback(double price, int width, int height);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void ViewabilityCheckCallback(IntPtr senderObj);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void BrowserOpenCallback();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void BrowserClosedCallback();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void PreviewOpenedCallback(int x, int y, int width, int height);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void PreviewClosedCallback();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void AdViewedCallback(int placementId);

    /// <summary>
    /// Callback structure for ad placement events
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = APIConfig.ADVERTY_NATIVE_CHAR_SET)]
    public struct AdPlacementCallbacks
    {
        /// <summary>
        /// Called when placement registration succeeds
        /// </summary>
        public RegisterAdPlacementCallback onRegisterSuccess;
        /// <summary>
        /// Called when placement registration fails
        /// </summary>
        public RegisterFailureCallback onRegisterFailure;
        /// <summary>
        /// Called when the placement is activated
        /// </summary>
        public AdPlacementActivatedCallback onAdPlacementActivated;
        /// <summary>
        /// Called when a placement viewability check is performed
        /// </summary>
        public ViewabilityCheckCallback onViewabilityCheck;
    }

    /// <summary>
    /// Represents the user's gender
    /// </summary>
    public enum Gender
    {
        /// <summary>
        /// Gender is unknown or not specified
        /// </summary>
        Unknown,
        /// <summary>
        /// Male
        /// </summary>
        Male,
        /// <summary>
        /// Female
        /// </summary>
        Female,
        /// <summary>
        /// Other
        /// </summary>
        Other
    }

    /// <summary>
    /// Structure containing user-related data used for ad targeting and regulatory compliance
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = APIConfig.ADVERTY_NATIVE_CHAR_SET)]
    public struct UserData
    {
        /// <summary>
        /// The user's gender
        /// </summary>
        public Gender gender;
        /// <summary>
        /// The user's year of birth
        /// </summary>
        public int yearOfBirth;
        /// <summary>
        /// Indicates whether the user is subject to COPPA regulations
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool COPPA;
        /// <summary>
        /// GDPR consent string
        /// </summary>
        public string consentString;
        /// <summary>
        /// GPP consent string used for CCPA and other applicable regulations
        /// </summary>
        public string gppConsentString;
        /// <summary>
        /// Pointer to an array of GPP section IDs
        /// </summary>
        public IntPtr gppSid;
        /// <summary>
        /// Number of GPP section IDs referenced by <see cref="gppSid"/>
        /// </summary>
        public int gppSidCount;
        /// <summary>
        /// Indicates whether user consent has been granted
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool consented;

        public UserData(Gender gender = Gender.Unknown, int yearOfBirth = -1, bool COPPA = false, bool consented = true,
                        string consentString = "", string gppConsentString = "")
        {
            this.gender = gender;
            this.yearOfBirth = yearOfBirth;
            this.COPPA = COPPA;
            this.consentString = consentString;
            this.gppConsentString = gppConsentString;
            gppSid = IntPtr.Zero;
            gppSidCount = 0;
            this.consented = consented;
        }

        public void SetGppSid(IntPtr gppSid, int gppSidCount)
        {
            this.gppSid = gppSid;
            this.gppSidCount = gppSidCount;
        }
    }

    /// <summary>
    /// Callback structure for Adverty session events
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = APIConfig.ADVERTY_NATIVE_CHAR_SET)]
    public struct SessionCallbacks
    {
        /// <summary>
        /// Called when an ad is ready to be displayed
        /// </summary>
        public AdReadyCallback OnAdReadyCallback;
        /// <summary>
        /// Called when the browser is opened as a result of user interaction
        /// </summary>
        public BrowserOpenCallback OnBrowserOpenCallback;
        /// <summary>
        /// Called when the browser is closed
        /// </summary>
        public BrowserClosedCallback OnBrowserClosedCallback;
        /// <summary>
        /// Called when the ad preview is opened as a result of user interaction
        /// </summary>
        public PreviewOpenedCallback OnPreviewOpenedCallback;
        /// <summary>
        /// Called when the ad preview is closed
        /// </summary>
        public PreviewClosedCallback OnPreviewClosedCallback;
        /// <summary>
        /// Called when an ad is viewed
        /// </summary>
        public AdViewedCallback OnAdViewedCallback;
    }

    /// <summary>
    /// Structure describing engine-related metadata
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = APIConfig.ADVERTY_NATIVE_CHAR_SET)]
    public struct EngineData
    {
        /// <summary>
        /// The name of the engine
        /// </summary>
        public string engineName;
        /// <summary>
        /// The version of the engine
        /// </summary>
        public string engineVersion;
        /// <summary>
        /// Current graphics API in use
        /// </summary>
        public string graphics;
    }

    /// <summary>
    /// Structure defining the dimensions of an ad to be preloaded
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = APIConfig.ADVERTY_NATIVE_CHAR_SET)]
    [Serializable]
    public struct PreloadingAdExtent
    {
        /// <summary>
        /// Width of the ad
        /// </summary>
        public int width;
        /// <summary>
        /// Height of the ad
        /// </summary>
        public int height;
    }

    /// <summary>
    /// Data structure for clip space viewability checks
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ClipSpaceViewabilityData
    {
        /// <summary>
        /// The ID of the ad placement
        /// </summary>
        public int adPlacementId;
        /// <summary>
        /// The vertex coord array
        /// </summary>
        public IntPtr vertices;
        /// <summary>
        /// The normal of vertices
        /// </summary>
        public IntPtr normals;
        /// <summary>
        /// Amount of elements in vertex/normal array
        /// </summary>
        public int vertexCount;
        /// <summary>
        /// The model matrix
        /// </summary>
        public IntPtr modelMatrix;
        /// <summary>
        /// The view matrix
        /// </summary>
        public IntPtr viewMatrix;
        /// <summary>
        /// The projection matrix
        /// </summary>
        public IntPtr projectionMatrix;
        /// <summary>
        /// The screen width
        /// </summary>
        public int screenWidth;
        /// <summary>
        /// The screen height
        /// </summary>
        public int screenHeight;
        /// <summary>
        /// Is game object renderer enabled
        /// </summary>
        public int isRendererEnabled;
    }

    /// <summary>
    /// Data structure for screen space viewability checks
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ScreenSpaceViewabilityData
    {
        /// <summary>
        /// The ID of the ad placement
        /// </summary>
        public int adPlacementId;
        /// <summary>
        /// The placement's check points positions
        /// on screen array. Expect 2 elements per position
        /// </summary>
        public IntPtr placementPointsOnScreen;
        /// <summary>
        /// The amount of positions in array
        /// </summary>
        public int pointsCount;
        /// <summary>
        /// The screen width
        /// </summary>
        public int screenWidth;
        /// <summary>
        /// The screen height
        /// </summary>
        public int screenHeight;
        /// <summary>
        /// Is game object renderer enabled
        /// </summary>
        public int isRendererEnabled;
    }
}
