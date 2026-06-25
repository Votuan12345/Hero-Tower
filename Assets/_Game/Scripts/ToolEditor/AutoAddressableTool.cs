#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using System.Collections.Generic;
using System.Linq;

public class AutoAddressableToolV2 : EditorWindow
{
    private int selectedGroupIndex = 0;
    private string newGroupName = "";
    private bool addLabel = false;

    private enum AddressMode { FileName, FullPath, RelativePath }
    private AddressMode addressMode = AddressMode.FileName;

    private AddressableAssetSettings settings;

    [MenuItem("Tools/Addressables/Auto Addressable Tool 2.1")]
    public static void ShowWindow()
    {
        GetWindow<AutoAddressableToolV2>("Auto Addressables 2.1");
    }

    private void OnEnable()
    {
        settings = AddressableAssetSettingsDefaultObject.Settings;
    }

    private void OnGUI()
    {
        if (settings == null)
        {
            EditorGUILayout.HelpBox("Addressables not initialized. Go to Window > Asset Management > Addressables > Groups.", MessageType.Error);
            return;
        }

        GUILayout.Space(5);
        GUILayout.Label("Auto Addressables Tool 2.1", EditorStyles.boldLabel);

        DrawGroupSelectionSection();

        GUILayout.Space(15);
        DrawAddressModeSection();

        GUILayout.Space(15);
        DrawSelectedAssetsPreview();

        GUILayout.Space(10);
        addLabel = EditorGUILayout.Toggle("Add Label (optional)", addLabel);

        GUILayout.Space(10);
        DrawApplyButton();
    }


    // -------------------------
    // GROUP SELECTION UI
    // -------------------------
    private void DrawGroupSelectionSection()
    {
        GUILayout.Label("1. Select Target Group", EditorStyles.boldLabel);

        var groups = settings.groups.Where(g => g != null).ToList();
        int groupCount = groups.Count;

        // SAFE SELECTED INDEX
        if (groupCount == 0)
        {
            selectedGroupIndex = 0;
            EditorGUILayout.HelpBox("No Addressable Groups found. Create one below.", MessageType.Warning);
        }
        else
        {
            selectedGroupIndex = Mathf.Clamp(selectedGroupIndex, 0, groupCount - 1);
            string[] groupNames = groups.Select(g => g.Name).ToArray();
            selectedGroupIndex = EditorGUILayout.Popup("Target Group:", selectedGroupIndex, groupNames);
        }

        GUILayout.Space(5);

        // CREATE GROUP UI
        GUILayout.BeginHorizontal();
        newGroupName = EditorGUILayout.TextField("New Group Name:", newGroupName);

        if (GUILayout.Button("Create", GUILayout.Width(80)))
        {
            if (!string.IsNullOrEmpty(newGroupName))
            {
                var group = settings.CreateGroup(newGroupName, false, false, false, null, typeof(BundledAssetGroupSchema));
                settings.SetDirty(AddressableAssetSettings.ModificationEvent.GroupAdded, group, true);

                Debug.Log($"Created Group: {newGroupName}");

                groups = settings.groups.Where(g => g != null).ToList();
                selectedGroupIndex = Mathf.Clamp(groups.IndexOf(group), 0, groups.Count - 1);

                newGroupName = "";
                Repaint();
            }
        }
        GUILayout.EndHorizontal();

        // DELETE GROUP UI
        if (GUILayout.Button("Delete Selected Group (if empty)", GUILayout.Height(24)))
        {
            groups = settings.groups.Where(g => g != null).ToList();
            groupCount = groups.Count;

            if (groupCount == 0) return;

            selectedGroupIndex = Mathf.Clamp(selectedGroupIndex, 0, groupCount - 1);
            var group = groups[selectedGroupIndex];

            if (group.entries.Count == 0)
            {
                string name = group.Name;

                settings.RemoveGroup(group);
                settings.SetDirty(AddressableAssetSettings.ModificationEvent.GroupRemoved, group, true);

                Debug.Log($"Deleted empty group: {name}");

                groups = settings.groups.Where(g => g != null).ToList();
                groupCount = groups.Count;

                if (groupCount == 0)
                {
                    selectedGroupIndex = 0;
                    return;
                }

                selectedGroupIndex = Mathf.Clamp(selectedGroupIndex - 1, 0, groupCount - 1);
            }
            else
            {
                Debug.LogWarning("Cannot delete group because it is not empty.");
            }
        }
    }

    // -------------------------
    // ADDRESS MODE
    // -------------------------
    private void DrawAddressModeSection()
    {
        GUILayout.Label("2. Address Generation", EditorStyles.boldLabel);

        addressMode = (AddressMode)EditorGUILayout.EnumPopup("Address Mode:", addressMode);

        EditorGUILayout.HelpBox(
            "FileName     → asset.prefab\n" +
            "FullPath     → Assets/Folder/asset.prefab\n" +
            "RelativePath → Folder/asset.prefab",
            MessageType.Info
        );
    }

    // -------------------------
    // PREVIEW SELECTED ASSETS
    // -------------------------
    private void DrawSelectedAssetsPreview()
    {
        GUILayout.Label("3. Selected Assets", EditorStyles.boldLabel);

        var selected = Selection.objects;

        if (selected.Length == 0)
        {
            EditorGUILayout.HelpBox("No assets selected.", MessageType.Warning);
            return;
        }

        int maxShow = 5;

        int showCount = Mathf.Min(selected.Length, maxShow);
        for (int i = 0; i < showCount; i++)
        {
            EditorGUILayout.LabelField("• " + selected[i].name);
        }

        if (selected.Length > maxShow)
        {
            EditorGUILayout.LabelField($"... (+{selected.Length - maxShow} more)");
        }
    }


    // -------------------------
    // APPLY BUTTON
    // -------------------------
    private void DrawApplyButton()
    {
        GUI.enabled = Selection.objects.Length > 0;

        if (GUILayout.Button("Apply to Selected Assets", GUILayout.Height(28)))
        {
            ProcessSelectedAssets();
        }

        GUI.enabled = true;
    }


    // -------------------------
    // APPLY LOGIC
    // -------------------------
    private void ProcessSelectedAssets()
    {
        var groups = settings.groups.Where(g => g != null).ToList();
        if (groups.Count == 0) return;

        selectedGroupIndex = Mathf.Clamp(selectedGroupIndex, 0, groups.Count - 1);
        var targetGroup = groups[selectedGroupIndex];

        string labelName = targetGroup.Name;

        // Auto add label if needed
        if (addLabel)
        {
            var labels = settings.GetLabels();
            if (!labels.Contains(labelName))
            {
                settings.AddLabel(labelName);
                Debug.Log($"Created new label: {labelName}");
            }
        }

        int count = 0;

        foreach (var obj in Selection.objects)
        {
            string path = AssetDatabase.GetAssetPath(obj);
            if (string.IsNullOrEmpty(path)) continue;

            string guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid)) continue;

            var entry = settings.CreateOrMoveEntry(guid, targetGroup);

            // Generate final address
            string address = entry.address;

            switch (addressMode)
            {
                case AddressMode.FileName:
                    address = obj.name;
                    break;
                case AddressMode.FullPath:
                    address = path;
                    break;
                case AddressMode.RelativePath:
                    address = RemoveRootPath(path);
                    break;
            }

            entry.SetAddress(address);

            if (addLabel)
            {
                entry.SetLabel(labelName, true);
            }

            count++;
        }

        settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, null, true);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Processed {count} assets → Group: {targetGroup.Name}");
    }

    private string RemoveRootPath(string fullPath)
    {
        return fullPath.StartsWith("Assets/") ? fullPath.Substring(7) : fullPath;
    }
}
#endif
