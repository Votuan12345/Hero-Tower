#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class BatchAddSuffixTool : EditorWindow
{
    private string suffix = "_TJ";

    [MenuItem("Tools/Batch Rename/Add Suffix")]
    private static void OpenWindow()
    {
        GetWindow<BatchAddSuffixTool>("Batch Add Suffix");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField(
            "Batch Add Suffix",
            EditorStyles.boldLabel);

        suffix = EditorGUILayout.TextField("Suffix", suffix);

        EditorGUILayout.HelpBox(
            "Supports multiple selections:\n" +
            "- GameObjects in Scene / Prefab Mode\n" +
            "- Assets in Project: Prefab, ScriptableObject, " +
            "Material, Texture, FBX, Animation, etc.\n" +
            "- Folders in Project\n\n" +
            "Example:\n" +
            "Level_40 -> Level_40_TJ\n" +
            "Map_Level31 Variant -> Map_Level31_TJ Variant",
            MessageType.Info);

        using (new EditorGUI.DisabledScope(
                   string.IsNullOrWhiteSpace(suffix)))
        {
            if (GUILayout.Button(
                    "Add Suffix To Selection",
                    GUILayout.Height(32)))
            {
                ProcessSelection();
            }
        }
    }

    private static string Rename(string originalName, string suffix)
    {
        const string variantSuffix = " Variant";

        bool hasVariant = originalName.EndsWith(
            variantSuffix,
            StringComparison.OrdinalIgnoreCase);

        string baseName = hasVariant
            ? originalName.Substring(
                0, originalName.Length - variantSuffix.Length)
            : originalName;

        if (baseName.EndsWith(
                suffix,
                StringComparison.OrdinalIgnoreCase))
        {
            return originalName;
        }

        return baseName + suffix +
               (hasVariant ? variantSuffix : string.Empty);
    }

    private void ProcessSelection()
    {
        UnityEngine.Object[] selected = Selection.objects;

        if (selected.Length == 0)
        {
            EditorUtility.DisplayDialog(
                "Batch Add Suffix",
                "Please select objects or assets first.",
                "OK");
            return;
        }

        int renamed = 0;
        int skipped = 0;
        int failed = 0;

        var processedAssetPaths = new HashSet<string>();
        var processedObjects = new HashSet<int>();

        foreach (UnityEngine.Object obj in selected)
        {
            if (obj == null)
            {
                skipped++;
                continue;
            }

            string path = AssetDatabase.GetAssetPath(obj);

            // Assets in Project: rename the actual asset file/folder.
            // This also handles Prefab and ScriptableObject assets.
            if (!string.IsNullOrEmpty(path))
            {
                if (!processedAssetPaths.Add(path))
                {
                    skipped++;
                    continue;
                }

                string currentName = AssetDatabase.IsValidFolder(path)
                    ? Path.GetFileName(path)
                    : Path.GetFileNameWithoutExtension(path);

                string newName = Rename(currentName, suffix);

                if (newName == currentName)
                {
                    skipped++;
                    continue;
                }

                // RenameAsset expects a name without the file extension.
                string error = AssetDatabase.RenameAsset(path, newName);

                if (string.IsNullOrEmpty(error))
                {
                    renamed++;
                }
                else
                {
                    failed++;
                    Debug.LogError(
                        $"Failed to rename asset: {path}\n{error}");
                }

                continue;
            }

            // Scene GameObjects, including objects in Prefab Mode.
            if (obj is GameObject go &&
                go.scene.IsValid() &&
                go.scene.isLoaded)
            {
                if (!processedObjects.Add(go.GetInstanceID()))
                {
                    skipped++;
                    continue;
                }

                string newName = Rename(go.name, suffix);

                if (newName == go.name)
                {
                    skipped++;
                    continue;
                }

                Undo.RecordObject(go, "Add Object Suffix");
                go.name = newName;
                EditorUtility.SetDirty(go);
                renamed++;

                continue;
            }

            skipped++;
        }

        Debug.Log(
            $"Batch Add Suffix completed. " +
            $"Renamed: {renamed}, Skipped: {skipped}, Failed: {failed}");

        EditorUtility.DisplayDialog(
            "Batch Add Suffix",
            $"Completed!\n\n" +
            $"Renamed: {renamed}\n" +
            $"Skipped: {skipped}\n" +
            $"Failed: {failed}\n\n" +
            "Check the Console for errors.",
            "OK");
    }
}
#endif
