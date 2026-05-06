#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public class RenameSelectedObjects : EditorWindow
{
    private string baseName = "asset_";

    [MenuItem("Tools/Rename Selected Objects")]
    public static void ShowWindow()
    {
        GetWindow<RenameSelectedObjects>("Rename Objects");
    }

    private void OnGUI()
    {
        GUILayout.Label("Rename the selected objects", EditorStyles.boldLabel);

        baseName = EditorGUILayout.TextField("Input name", baseName);

        if (GUILayout.Button("Rename"))
        {
            RenameObjects();
        }
    }

    private void RenameObjects()
    {
        Object[] selectedObjects = Selection.objects;
        if (selectedObjects.Length == 0)
        {
            Debug.LogWarning("No objects are selected.");
            return;
        }

        Undo.RecordObjects(selectedObjects, "Rename Objects");

        for (int i = 0; i < selectedObjects.Length; i++)
        {
            Object obj = selectedObjects[i];
            string newName = baseName + (i + 1);
            string path = AssetDatabase.GetAssetPath(obj);

            if (!string.IsNullOrEmpty(path))
            {
                AssetDatabase.RenameAsset(path, newName);
            }
            else if (obj is GameObject go)
            {
                go.name = newName;
                EditorUtility.SetDirty(go);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Rename complete!");
    }
}
#endif
