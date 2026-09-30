using UnityEditor.Android;
using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System.Linq;

namespace Adverty5.Editor
{
    public class GradleProjectPostProcessor : IPostGenerateGradleAndroidProject
    {
        private const string BROWSER_VERSION = "1.0.+";
        private const string BROWSER_ARTIFACT_NAME = "androidx.browser:browser";
        private const string BROWSER_PATCH_CONTENT =
            "implementation '" + BROWSER_ARTIFACT_NAME + ":" + BROWSER_VERSION + "'";
        private const string APP_COMPAT_ARTIFACT_NAME = "androidx.appcompat:appcompat";
        private const string APP_COMPAT_VERSION = "1.0.0";
        private const string APP_COMPAT_PATCH_CONTENT =
            "compileOnly '" + APP_COMPAT_ARTIFACT_NAME + ":" + APP_COMPAT_VERSION + "'";
        private const string LINE_TO_ADD_AFTER = "implementation fileTree(dir: 'libs', include: ['*.jar'])";
        private const string ANDROIDX_SETTING = "android.useAndroidX=true";
        public int callbackOrder
        {
            get {
                return 0;
            }
        }

        private static void PatchGradleBuildFile(string filePath)
        {
            List<string> lines = File.ReadAllLines(filePath).ToList();

            Dictionary<string, int> lineMap = new Dictionary<string, int>() { { LINE_TO_ADD_AFTER, -1 },
                                                                              { BROWSER_ARTIFACT_NAME, -1 },
                                                                              { APP_COMPAT_ARTIFACT_NAME, -1 } };

            List<string> keys = new List<string> { LINE_TO_ADD_AFTER, BROWSER_ARTIFACT_NAME, APP_COMPAT_ARTIFACT_NAME };

            for (int lineIndex = 0; lineIndex < lines.Count; lineIndex++)
            {
                foreach (string key in keys)
                {
                    if (lineMap[key] == -1 && lines[lineIndex].Contains(key))
                    {
                        lineMap[key] = lineIndex;
                    }
                }
            }

            if (lineMap[LINE_TO_ADD_AFTER] == -1)
            {
                Debug.LogError("Failed to locate necessary dependency line in Gradle Build file");
                return;
            }

            if (lineMap[APP_COMPAT_ARTIFACT_NAME] == -1)
            {
                lines.Insert(lineMap[LINE_TO_ADD_AFTER] + 1, APP_COMPAT_PATCH_CONTENT);
                Debug.LogFormat(
                    "Gradle Build file was successfully patched. Add AppCompat library {0}:{1} as compileOnly",
                    APP_COMPAT_ARTIFACT_NAME, APP_COMPAT_VERSION);
            }

            if (lineMap[BROWSER_ARTIFACT_NAME] == -1)
            {
                lines.Insert(lineMap[LINE_TO_ADD_AFTER] + 1, BROWSER_PATCH_CONTENT);
                Debug.LogFormat(
                    "Gradle Build file was successfully patched. Add browser library {0}:{1} as implementation",
                    BROWSER_ARTIFACT_NAME, BROWSER_VERSION);
            }

            File.WriteAllLines(filePath, lines);
        }

        private static void PatchGradleSettingsFile(string filePath)
        {
            List<string> lines = File.ReadAllLines(filePath).ToList();

            foreach (string line in lines)
            {
                if (line.Contains(ANDROIDX_SETTING))
                {
                    return;
                }
            }

            lines.Insert(0, ANDROIDX_SETTING);
            Debug.LogFormat("Gradle Settings file was successfully patched. {0} setting was added", ANDROIDX_SETTING);

            File.WriteAllLines(filePath, lines);
        }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            if (!AdvertySettings.EnableGradlePostProcessor)
            {
                return;
            }

            string gradleFilePath = Path.Combine(path, "build.gradle");

            if (!File.Exists(gradleFilePath))
            {
                Debug.LogError("Failed to locate build.gradle file for patching");
                return;
            }

            PatchGradleBuildFile(gradleFilePath);

            DirectoryInfo directoryInfo = new DirectoryInfo(path);
            string rootProjectPath = directoryInfo.Parent.FullName;
            string gradleSettingsFilePath = Path.Combine(rootProjectPath, "gradle.properties");
            if (!File.Exists(gradleSettingsFilePath))
            {
                Debug.LogError("Failed to locate gradle.properties file for patching");
                return;
            }

            PatchGradleSettingsFile(gradleSettingsFilePath);
        }
    }
}
