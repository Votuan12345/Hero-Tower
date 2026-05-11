#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

[InitializeOnLoad]
public static class LeanTouchDefineSymbol
{
    private const string DEFINE = "LEAN_TOUCH";

    static LeanTouchDefineSymbol()
    {
        bool hasLeanTouch = System.AppDomain.CurrentDomain
            .GetAssemblies()
            .Any(a => a.GetName().Name == "LeanCommon");

        var namedTarget = NamedBuildTarget.FromBuildTargetGroup(
            EditorUserBuildSettings.selectedBuildTargetGroup);

        var defines = PlayerSettings
            .GetScriptingDefineSymbols(namedTarget);

        var defineList = defines.Split(';').ToList();

        bool hasDefine = defineList.Contains(DEFINE);

        if (hasLeanTouch && !hasDefine)
        {
            defineList.Add(DEFINE);

            PlayerSettings.SetScriptingDefineSymbols(
                namedTarget,
                defineList.ToArray());

            Debug.Log("[LeanTouch] Added LEAN_TOUCH define.");
        }
        else if (!hasLeanTouch && hasDefine)
        {
            defineList.Remove(DEFINE);

            PlayerSettings.SetScriptingDefineSymbols(
                namedTarget,
                defineList.ToArray());

            Debug.Log("[LeanTouch] Removed LEAN_TOUCH define.");
        }
    }
}
#endif