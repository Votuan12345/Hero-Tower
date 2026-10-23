using UnityEditor;
using UnityEngine;
using System.Xml;
using System.IO;
using GSM.Core;

[InitializeOnLoad]
public static class GSMSettingsAutoUpdater
{
    static GSMSettingsAutoUpdater()
    {
        // Trì hoãn chạy cho đến khi Editor khởi động xong (để tránh lỗi khi Asset chưa load kịp)
        EditorApplication.update += UpdateFirebaseSDKVersion;
    }

    private static void UpdateFirebaseSDKVersion()
    {
        // Dừng gọi lại để tránh gọi nhiều lần
        EditorApplication.update -= UpdateFirebaseSDKVersion;

        string firebaseVersion = GetFirebaseAppUnityVersion();
        if (string.IsNullOrEmpty(firebaseVersion)) return;

        // Tìm asset GSMSettings (ScriptableObject)
        string[] guids = AssetDatabase.FindAssets("t:GSMSettings");
        if (guids.Length == 0) return;

        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
        var gsmSettings = AssetDatabase.LoadAssetAtPath<GSMSettings>(path);

        if (gsmSettings != null && gsmSettings.firebaseSDKVersion != firebaseVersion)
        {
            gsmSettings.firebaseSDKVersion = firebaseVersion;
            EditorUtility.SetDirty(gsmSettings);
            AssetDatabase.SaveAssets();
            Debug.Log($"✅ GSMSettings tự động cập nhật Firebase SDK Version: {firebaseVersion}");
        }
    }

    public static string GetFirebaseAppUnityVersion()
    {
        string path = "Assets/Firebase/Editor/AppDependencies.xml";
        if (!File.Exists(path)) return "";

        XmlDocument doc = new XmlDocument();
        doc.Load(path);
        XmlNodeList androidPackages = doc.GetElementsByTagName("androidPackage");

        foreach (XmlNode pkg in androidPackages)
        {
            var specAttr = pkg.Attributes?["spec"];
            if (specAttr != null && specAttr.Value.Contains("firebase-app-unity"))
            {
                string[] parts = specAttr.Value.Split(':');
                if (parts.Length == 3)
                {
                    return parts[2];
                }
            }
        }

        return string.Empty;
    }
}
