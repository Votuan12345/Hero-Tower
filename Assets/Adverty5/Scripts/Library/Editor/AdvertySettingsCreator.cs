using UnityEditor;
using UnityEngine;
using System.IO;

namespace Adverty5.Editor
{
    [InitializeOnLoad]
    public static class AdvertySettingsCreator
    {
        private const string ADVERTY_SETTINGS_PATH = "/Resources/Data/AdvertySettings.asset";

        static AdvertySettingsCreator()
        {
            EditorApplication.update += OnUpdate;
        }

        private static void OnUpdate()
        {
            if (!Directory.Exists(SDKLocator.AdvertyDirectory))
            {
                EditorApplication.update -= OnUpdate;
                return;
            }

            if (EditorApplication.isUpdating)
            {
                return;
            }

            if (!IsAdvertySettingsInProject)
            {
                CreateAdvertySettings();
            }
        }

        public static bool IsAdvertySettingsInProject
        {
            get {
                return AssetDatabase.FindAssets("t:AdvertySettings", new string[] { SDKLocator.AdvertyAssetPath })
                           .Length != 0;
            }
        }

        public static void CreateAdvertySettings()
        {
            string advertyDir = SDKLocator.AdvertyDirectory;
            string path = advertyDir + ADVERTY_SETTINGS_PATH;
            string directoryPath = path.Substring(0, path.LastIndexOf('/'));

            if (!Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            string newSettingsPath = SDKLocator.AdvertyAssetPath + ADVERTY_SETTINGS_PATH;
            AdvertySettings settings = ScriptableObject.CreateInstance<AdvertySettings>();
            AssetDatabase.CreateAsset(settings, newSettingsPath);
            AssetDatabase.SaveAssets();
        }
    }
}
