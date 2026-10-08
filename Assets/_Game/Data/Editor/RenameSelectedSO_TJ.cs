using UnityEditor;
using UnityEngine;

public static class RenameSelectedSO_TJ
{
    [MenuItem("Tools/Rename Selected SO/Add _TJ Suffix")]
    private static void AddTJSuffix()
    {
        Object[] selectedObjects = Selection.objects;

        if (selectedObjects == null || selectedObjects.Length == 0)
        {
            Debug.LogWarning("No assets selected.");
            return;
        }

        int renamedCount = 0;

        foreach (Object obj in selectedObjects)
        {
            string path = AssetDatabase.GetAssetPath(obj);

            if (string.IsNullOrEmpty(path))
                continue;

            // Chỉ rename ScriptableObject asset
            if (!(obj is ScriptableObject))
                continue;

            string currentName = obj.name;

            // Tránh add _TJ nhiều lần
            if (currentName.EndsWith("_TJ"))
                continue;

            string newName = currentName + "_TJ";

            string result = AssetDatabase.RenameAsset(path, newName);

            if (string.IsNullOrEmpty(result))
            {
                renamedCount++;
            }
            else
            {
                Debug.LogError($"Rename failed: {currentName} -> {newName}\n{result}");
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Renamed {renamedCount} ScriptableObject(s) with _TJ suffix.");
    }
}