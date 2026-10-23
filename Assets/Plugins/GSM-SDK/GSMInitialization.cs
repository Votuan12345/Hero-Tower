using GSM.Analytics;
using GSM.Core;
using UnityEngine;

public class GSMInitialization
{
    private static bool _initialized = false;
    private static bool autoInit = false;
    private static GSMSettings _gsmSettings;
    public static GSMSettings GsmSettings
    {
        get
        {
            if (_gsmSettings == null)
            {
                _gsmSettings = GSMSettings.LoadSettings();
            }

            return _gsmSettings;
        }
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void LoadSettings()
    {
        if (GsmSettings != null)
        {
            if (string.IsNullOrEmpty(GsmSettings.appId))
            {
                Debug.LogError("GSM AppId is null or empty");
                return;
            }
            autoInit = GsmSettings.autoInit;
            // Tạo một GameObject mới
            GameObject go = new GameObject("GSMObject");
            GSMCore gsmCore = go.AddComponent<GSMCore>();
            gsmCore.SetAppId(GsmSettings.appId);
            gsmCore.SetLogRuntime(GsmSettings.logRuntime);
            gsmCore.SetRequestTimeOut(GsmSettings.requestTimeOut);
            gsmCore.SetBackgroundInterval(GsmSettings.backgroundInterval);
            gsmCore.SetBackgroundIntervalMax(GsmSettings.backgroundIntervalMax);
            gsmCore.SetFirebaseInfo(GsmSettings.firebaseSDKVersion);
            GSMCore.SetInstance(gsmCore);
            _initialized = true;
            GSMAnalytics.AppLaunchLog();
        }
        else
        {
            Debug.LogError("GSM Setting is not created");
            _initialized = false;
        }
    }

    [RuntimeInitializeOnLoadMethod]
    static void OnRuntimeInitialized()
    {
        GetGSMConfig();
    }
    private static void GetGSMConfig()
    {
        if (!_initialized || !autoInit) return;
        GSM.Core.GSMCore.Instance.GetConfig(response =>
        {
#if UNITY_EDITOR
            //Mặc định Editor là Development
            response.environment = Environment.Development;
#endif
            GSMCore.Instance.SetEnvironment(response.environment);
            GSMCore.Instance.Init();
        });
    }
}
