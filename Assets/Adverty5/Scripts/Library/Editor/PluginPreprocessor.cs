using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Adverty5.Editor
{
    internal static class PluginPreprocessor
    {
        private const string FRAMEWORK_COLLECTION_KEY = "FrameworkDependencies";
        private static IReadOnlyList<string> FrameworksToAdd =
            new List<string> { "WebKit",   "AdSupport", "VideoToolbox",   "SafariServices", "ImageIO",
                               "StoreKit", "OpenGLES",  "JavaScriptCore", "CoreText" };
        private const string VALUE_SEPARATOR = ";";

        [InitializeOnLoadMethod]
        public static void RunPluginPreprocessor()
        {
            // Remove legacy standalone OMID AAR — classes are now bundled inside AdvertyUnityPlugin.aar.
            // Scoped to Adverty folders only to avoid touching any other project-level OMID SDK.
            string[] omidPaths = AssetDatabase.FindAssets("omsdk-android")
                                     .Select(AssetDatabase.GUIDToAssetPath)
                                     .Where(path => path.EndsWith(".aar") &&
                                                    path.IndexOf("adverty", StringComparison.OrdinalIgnoreCase) >= 0)
                                     .ToArray();

            foreach (string path in omidPaths)
            {
                AssetDatabase.DeleteAsset(path);
                Debug.Log($"[Adverty import] Removed legacy OMID AAR: {path}");
            }

            if (omidPaths.Length > 0)
                AssetDatabase.Refresh();

            string[] pluginPaths =
                AssetDatabase.FindAssets(string.Empty)
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(path => path.Contains("Adverty") &&
                                   (path.Contains("AdvertyUnityPlugin") || path.Contains("PrivacyInfo")))
                    .ToArray();

            foreach (string path in pluginPaths)
            {
                PluginImporter pluginImporter = AssetImporter.GetAtPath(path) as PluginImporter;
                if (pluginImporter != null)
                {
                    BuildTarget buildTarget = GetBuildTarget(path);
                    if (buildTarget != BuildTarget.NoTarget)
                    {
                        bool isEditorSupported =
                            buildTarget == BuildTarget.StandaloneWindows || buildTarget == BuildTarget.StandaloneOSX;
                        pluginImporter.SetCompatibleWithAnyPlatform(false);

                        foreach (BuildTarget target in (BuildTarget[])Enum.GetValues(typeof(BuildTarget)))
                        {
                            if (!IsBuildTargetObsolete(target))
                            {
                                pluginImporter.SetCompatibleWithPlatform(target, target == buildTarget);
                            }
                        }

                        pluginImporter.SetCompatibleWithEditor(isEditorSupported && !path.Contains("PrivacyInfo"));
                        pluginImporter.SetPlatformData(buildTarget, "CPU", "AnyCPU");

                        if (buildTarget == BuildTarget.StandaloneWindows && path.Contains("AdvertyUnityPlugin"))
                        {
                            pluginImporter.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows64, true);
                            pluginImporter.SetPlatformData(BuildTarget.StandaloneWindows64, "CPU", "x86_64");
                        }

                        if (buildTarget == BuildTarget.WebGL && path.Contains("AdvertyUnityPlugin"))
                        {
                            pluginImporter.SetCompatibleWithPlatform(BuildTarget.WebGL, true);
                        }

                        if (buildTarget == BuildTarget.Android && path.Contains("AdvertyUnityPlugin"))
                        {
                            pluginImporter.isPreloaded = true;
                        }

                        if (isEditorSupported)
                        {
                            string osValue = buildTarget == BuildTarget.StandaloneWindows ? "Windows" : "OSX";
                            pluginImporter.SetPlatformData(buildTarget, "OS", osValue);
                        }

                        if (buildTarget == BuildTarget.iOS && path.Contains("AdvertyUnityPlugin"))
                        {
                            ResolveiOSPluginMetadata(pluginImporter);
                        }

                        pluginImporter.SaveAndReimport();
                    }
                }
            }
        }

        private static BuildTarget GetBuildTarget(string path)
        {
            if (path.Contains("iOS"))
            {
                return BuildTarget.iOS;
            }
            else if (path.Contains("Android"))
            {
                return BuildTarget.Android;
            }
            else if (path.Contains("Darwin"))
            {
                return BuildTarget.StandaloneOSX;
            }
            else if (path.Contains("Windows"))
            {
                return BuildTarget.StandaloneWindows;
            }
            else if (path.Contains("Emscripten"))
            {
                return BuildTarget.WebGL;
            }

            return BuildTarget.NoTarget;
        }

        internal static void ResolveiOSPluginMetadata(PluginImporter iosPluginImporter)
        {
            string data = iosPluginImporter.GetPlatformData(BuildTarget.iOS, FRAMEWORK_COLLECTION_KEY);
            List<string> currentFrameworks = new List<string>();

            if (!string.IsNullOrEmpty(data))
            {
                currentFrameworks = data.Split(VALUE_SEPARATOR.ToCharArray()).ToList();
            }

            foreach (string frameworkToAdd in FrameworksToAdd)
            {
                if (!currentFrameworks.Contains(frameworkToAdd))
                {
                    currentFrameworks.Add(frameworkToAdd);
                }
            }

            string updatedFrameworks = string.Join(VALUE_SEPARATOR, currentFrameworks.ToArray());
            iosPluginImporter.SetPlatformData(BuildTarget.iOS, FRAMEWORK_COLLECTION_KEY, updatedFrameworks);
        }

        private static bool IsBuildTargetObsolete(BuildTarget target)
        {
            FieldInfo fieldInfo = target.GetType().GetField(target.ToString());
            ObsoleteAttribute[] attributes =
                (ObsoleteAttribute[])fieldInfo.GetCustomAttributes(typeof(ObsoleteAttribute), false);
            return attributes != null && attributes.Length > 0;
        }
    }
}
