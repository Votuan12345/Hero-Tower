#if UNITY_IOS
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace Adverty.Editor
{
    public static class FrameworkIntegrator
    {
        private const int ADVERTY_CALLBACK_ORDER = 7;

        [PostProcessBuildAttribute(ADVERTY_CALLBACK_ORDER)]
        public static void OnPostProcessBuild(BuildTarget buildTarget, string buildPath)
        {
            if (buildTarget == BuildTarget.iOS)
            {
                string path = PBXProject.GetPBXProjectPath(buildPath);
                PBXProject project = new PBXProject();
                project.ReadFromFile(path);
                string target = project.GetUnityFrameworkTargetGuid();
                string mainTarget = project.GetUnityMainTargetGuid();
                string otherCFlags = project.GetBuildPropertyForAnyConfig(target, "OTHER_CFLAGS");
                {
                    string newOtherCFlags = otherCFlags.Replace("-mno-thumb", "");
                    project.SetBuildProperty(mainTarget, "OTHER_CFLAGS", newOtherCFlags);
                }
                project.AddBuildProperty(target, "OTHER_LDFLAGS", "-lbz2 -lz");
                project.AddFrameworkToProject(target, "AppTrackingTransparency.framework", false);
                project.WriteToFile(path);
            }
        }
    }
}
#endif

#if UNITY_WEBGL
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Adverty.Editor
{
    public class FrameworkIntegrator : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform == BuildTarget.WebGL)
            {
#if UNITY_2023_2_OR_NEWER
                PlayerSettings.WebGL.wasm2023 = true;
#endif
                PlayerSettings.WebGL.threadsSupport = true;
                PlayerSettings.WebGL.emscriptenArgs =
                    "-fwasm-exceptions -pthread -s USE_OFFSET_CONVERTER=1 -s FETCH=1 -s " +
                    "ALLOW_MEMORY_GROWTH=1 -sMODULARIZE -s " +
                    "EXPORTED_FUNCTIONS=\"['_WebViewHtmlLoadedCallback','_WebViewTextureCapturedCallback','_" +
                    "WebViewOnFailureCallback','_malloc','_free']\" -s EXPORTED_RUNTIME_METHODS=\"['ccall', " +
                    "'cwrap']\" -sFORCE_FILESYSTEM=1";
            }
        }
    }
}
#endif
