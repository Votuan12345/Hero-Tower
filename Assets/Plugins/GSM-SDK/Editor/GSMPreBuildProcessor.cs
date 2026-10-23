using GSM.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class GSMPreBuildProcessor : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        Debug.Log("🔄 [GSM] Pre-build started. Reading Firebase version...");

        string version = GSMSettingsAutoUpdater.GetFirebaseAppUnityVersion();
        if (string.IsNullOrEmpty(version))
        {
            Debug.LogWarning("❌ Không tìm thấy firebase-app-unity trong AppDependencies.xml.");
            return;
        }

        // Tìm asset GSMSettings (ScriptableObject)
        string[] guids = AssetDatabase.FindAssets("t:GSMSettings");
        if (guids.Length == 0)
        {
            Debug.LogWarning("❌ Không tìm thấy GSMSettings asset.");
            return;
        }

        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
        var gsmSettings = AssetDatabase.LoadAssetAtPath<GSMSettings>(path);

        if (gsmSettings != null)
        {
            gsmSettings.firebaseSDKVersion = version;
            EditorUtility.SetDirty(gsmSettings);
            AssetDatabase.SaveAssets();
            Debug.Log($"✅ [GSM] firebaseSDKVersion đã được cập nhật: {version}");
        }
    }

    
}
