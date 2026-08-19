#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using System.Collections.Generic;
using System.Linq;

public class AutoAddressableTool : EditorWindow
{
    private const string ToolVersionLabel = "2.2";
    private const string WindowTitle = "Auto Addressables " + ToolVersionLabel;
    private const string HeaderLabel = "Auto Addressables Tool " + ToolVersionLabel;

    private int selectedGroupIndex = 0;
    private string newGroupName = "";
    private bool addLabel = false;

    private enum AddressMode { FileName, FullPath, RelativePath }
    private AddressMode addressMode = AddressMode.FileName;

    private AddressableAssetSettings settings;
    private List<AddressableAssetGroup> _cachedGroups = new List<AddressableAssetGroup>();

    private struct PlannedChange
    {
        public Object Asset;
        public string Guid;
        public string Address;
        public AddressableAssetGroup FromGroup;
    }

    [MenuItem("Tools/Addressables/Auto Addressable Tool")]
    public static void ShowWindow()
    {
        GetWindow<AutoAddressableTool>(WindowTitle);
    }

    private void OnEnable()
    {
        settings = AddressableAssetSettingsDefaultObject.Settings;
        RefreshGroupsCache();
    }

    private void OnFocus()
    {
        // Re-fetch in case Addressables was initialized (or groups changed
        // elsewhere) while this window was unfocused.
        settings = AddressableAssetSettingsDefaultObject.Settings;
        RefreshGroupsCache();
    }

    private void RefreshGroupsCache()
    {
        _cachedGroups = settings != null
            ? settings.groups.Where(g => g != null).ToList()
            : new List<AddressableAssetGroup>();
    }

    private void OnGUI()
    {
        if (settings == null)
        {
            EditorGUILayout.HelpBox("Addressables not initialized. Go to Window > Asset Management > Addressables > Groups.", MessageType.Error);
            return;
        }

        GUILayout.Space(5);
        GUILayout.Label(HeaderLabel, EditorStyles.boldLabel);

        DrawGroupSelectionSection();

        GUILayout.Space(15);
        DrawAddressModeSection();

        GUILayout.Space(15);
        DrawSelectedAssetsPreview();

        GUILayout.Space(10);
        addLabel = EditorGUILayout.Toggle("Add Label (optional)", addLabel);

        GUILayout.Space(10);
        DrawApplyButton();

        GUILayout.Space(15);
        DrawDuplicateCheckSection();
    }


    // -------------------------
    // GROUP SELECTION UI
    // -------------------------
    private void DrawGroupSelectionSection()
    {
        GUILayout.Label("1. Select Target Group", EditorStyles.boldLabel);

        int groupCount = _cachedGroups.Count;

        // SAFE SELECTED INDEX
        if (groupCount == 0)
        {
            selectedGroupIndex = 0;
            EditorGUILayout.HelpBox("No Addressable Groups found. Create one below.", MessageType.Warning);
        }
        else
        {
            selectedGroupIndex = Mathf.Clamp(selectedGroupIndex, 0, groupCount - 1);
            string[] groupNames = _cachedGroups.Select(g => g.Name).ToArray();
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

                RefreshGroupsCache();
                selectedGroupIndex = Mathf.Clamp(_cachedGroups.IndexOf(group), 0, _cachedGroups.Count - 1);

                newGroupName = "";
                Repaint();
            }
        }
        GUILayout.EndHorizontal();

        // DELETE GROUP UI
        if (GUILayout.Button("Delete Selected Group (if empty)", GUILayout.Height(24)))
        {
            groupCount = _cachedGroups.Count;

            if (groupCount == 0) return;

            selectedGroupIndex = Mathf.Clamp(selectedGroupIndex, 0, groupCount - 1);
            var group = _cachedGroups[selectedGroupIndex];

            if (group.entries.Count == 0)
            {
                string name = group.Name;

                settings.RemoveGroup(group);
                settings.SetDirty(AddressableAssetSettings.ModificationEvent.GroupRemoved, group, true);

                Debug.Log($"Deleted empty group: {name}");

                RefreshGroupsCache();
                groupCount = _cachedGroups.Count;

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

    private void OnSelectionChange()
    {
        Repaint();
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
        bool hasSelection = Selection.objects.Length > 0;
        bool hasGroups = _cachedGroups.Count > 0;

        GUI.enabled = hasSelection && hasGroups;

        if (GUILayout.Button("Apply to Selected Assets", GUILayout.Height(28)))
        {
            ProcessSelectedAssets();
        }

        GUI.enabled = true;

        if (hasSelection && !hasGroups)
        {
            EditorGUILayout.HelpBox("Create or select a target group before applying.", MessageType.Info);
        }
    }


    // -------------------------
    // DUPLICATE CHECK UI
    // -------------------------
    private void DrawDuplicateCheckSection()
    {
        GUILayout.Label("Diagnostics", EditorStyles.boldLabel);

        if (GUILayout.Button("Check Duplicate Addresses", GUILayout.Height(24)))
        {
            CheckDuplicateAddresses();
        }
    }


    // -------------------------
    // APPLY LOGIC
    // -------------------------
    private void ProcessSelectedAssets()
    {
        if (_cachedGroups.Count == 0) return;

        selectedGroupIndex = Mathf.Clamp(selectedGroupIndex, 0, _cachedGroups.Count - 1);
        var targetGroup = _cachedGroups[selectedGroupIndex];
        string labelName = targetGroup.Name;

        if (!TryBuildPlannedChanges(targetGroup, out var plannedChanges, out string errorMessage))
        {
            EditorUtility.DisplayDialog("Validation Error", errorMessage, "OK");
            Debug.LogError(errorMessage);
            return;
        }

        if (plannedChanges.Count == 0)
        {
            Debug.LogWarning("No valid assets to process — all selected assets were skipped.");
            return;
        }

        if (!ConfirmCrossGroupMoves(plannedChanges, targetGroup))
        {
            Debug.Log("Apply cancelled by user.");
            return;
        }

        ApplyPlannedChanges(plannedChanges, targetGroup, labelName);
    }

    /// <summary>
    /// Validates the current selection and builds the full list of changes to apply.
    /// Nothing is mutated here — this is a dry-run pass so the whole batch can be
    /// rejected atomically (e.g. on a duplicate address) before anything changes.
    /// </summary>
    private bool TryBuildPlannedChanges(AddressableAssetGroup targetGroup, out List<PlannedChange> plannedChanges, out string errorMessage)
    {
        plannedChanges = new List<PlannedChange>();
        errorMessage = null;

        // First pass: resolve path/guid for each selected asset, skipping invalid
        // ones. This also gives us the set of GUIDs being processed, so their own
        // existing addresses aren't counted as "already in use" below — otherwise
        // re-applying an asset to itself (same address) would be flagged as a
        // false duplicate against its own current entry.
        var candidates = new List<(Object asset, string path, string guid)>();
        var selectedGuids = new HashSet<string>();

        foreach (var obj in Selection.objects)
        {
            string path = AssetDatabase.GetAssetPath(obj);
            if (string.IsNullOrEmpty(path)) continue;

            if (IsScriptAsset(path))
            {
                Debug.LogWarning($"Skipped '{obj.name}': script assets cannot be made Addressable.");
                continue;
            }

            if (IsInSpecialFolder(path))
            {
                Debug.LogWarning($"'{obj.name}' is inside a Resources/ or Editor/ folder — this can cause issues with Addressables. Proceeding anyway.");
            }

            string guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid)) continue;

            candidates.Add((obj, path, guid));
            selectedGuids.Add(guid);
        }

        var addressesInUse = new HashSet<string>(
            settings.groups
                .Where(g => g != null)
                .SelectMany(g => g.entries)
                .Where(e => !selectedGuids.Contains(e.guid))
                .Select(e => e.address));

        foreach (var (obj, path, guid) in candidates)
        {
            string address = GenerateAddress(addressMode, path, obj.name);

            if (!addressesInUse.Add(address))
            {
                errorMessage = $"Address '{address}' (asset '{obj.name}') is already in use by another entry. Apply cancelled — no changes were made.";
                plannedChanges = null;
                return false;
            }

            var existingEntry = settings.FindAssetEntry(guid);
            AddressableAssetGroup fromGroup = existingEntry != null && existingEntry.parentGroup != targetGroup
                ? existingEntry.parentGroup
                : null;

            plannedChanges.Add(new PlannedChange
            {
                Asset = obj,
                Guid = guid,
                Address = address,
                FromGroup = fromGroup
            });
        }

        return true;
    }

    private bool ConfirmCrossGroupMoves(List<PlannedChange> plannedChanges, AddressableAssetGroup targetGroup)
    {
        var crossGroupMoves = plannedChanges.Where(c => c.FromGroup != null).ToList();
        if (crossGroupMoves.Count == 0)
            return true;

        var message = new System.Text.StringBuilder();
        message.AppendLine($"{crossGroupMoves.Count} asset(s) will be moved to '{targetGroup.Name}':");
        foreach (var change in crossGroupMoves)
        {
            message.AppendLine($"- {change.Asset.name} (from '{change.FromGroup.Name}')");
        }

        return EditorUtility.DisplayDialog("Confirm Group Move", message.ToString(), "Continue", "Cancel");
    }

    private void ApplyPlannedChanges(List<PlannedChange> plannedChanges, AddressableAssetGroup targetGroup, string labelName)
    {
        if (addLabel)
        {
            var labels = settings.GetLabels();
            if (!labels.Contains(labelName))
            {
                settings.AddLabel(labelName);
                Debug.Log($"Created new label: {labelName}");
            }
        }

        foreach (var change in plannedChanges)
        {
            var entry = settings.CreateOrMoveEntry(change.Guid, targetGroup);
            entry.SetAddress(change.Address);

            if (addLabel)
            {
                entry.SetLabel(labelName, true);
            }

            settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, entry, true);
        }

        AssetDatabase.SaveAssets();

        Debug.Log($"Processed {plannedChanges.Count} asset(s) → Group: {targetGroup.Name}");
    }


    // -------------------------
    // DUPLICATE CHECK LOGIC
    // -------------------------
    /// <summary>
    /// Read-only scan across every group/entry in the project. Never mutates
    /// Address, Group, or Entry data — purely reports what it finds. Independent
    /// of the Collect → Validate → Plan → Confirm → Apply flow above.
    /// </summary>
    private void CheckDuplicateAddresses()
    {
        var duplicateGroups = settings.groups
            .Where(g => g != null)
            .SelectMany(g => g.entries.Select(e => (entry: e, group: g)))
            .Where(x => !string.IsNullOrEmpty(x.entry.address))
            .GroupBy(x => x.entry.address)
            .Where(g => g.Count() > 1)
            .OrderBy(g => g.Key)
            .ToList();

        if (duplicateGroups.Count == 0)
        {
            Debug.Log("No duplicate addresses found.");
            EditorUtility.DisplayDialog("Check Duplicate Addresses", "No duplicate addresses found.", "OK");
            return;
        }

        var report = new System.Text.StringBuilder();
        report.AppendLine($"Found {duplicateGroups.Count} duplicate address(es):");
        report.AppendLine();

        foreach (var duplicateGroup in duplicateGroups)
        {
            report.AppendLine($"Duplicate Address: \"{duplicateGroup.Key}\"");

            foreach (var (entry, owningGroup) in duplicateGroup)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(entry.guid);
                string assetName = string.IsNullOrEmpty(assetPath)
                    ? entry.guid
                    : System.IO.Path.GetFileNameWithoutExtension(assetPath);

                report.AppendLine($"  - {assetName} | Group: {owningGroup.Name} | Path: {assetPath}");
            }

            report.AppendLine();
        }

        string reportText = report.ToString();
        Debug.LogWarning(reportText);
        EditorUtility.DisplayDialog("Check Duplicate Addresses", reportText, "OK");
    }

    private static string GenerateAddress(AddressMode mode, string assetPath, string assetName)
    {
        switch (mode)
        {
            case AddressMode.FullPath:
                return assetPath;
            case AddressMode.RelativePath:
                return RemoveRootPath(assetPath);
            case AddressMode.FileName:
            default:
                return assetName;
        }
    }

    private static string RemoveRootPath(string fullPath)
    {
        return fullPath.StartsWith("Assets/") ? fullPath.Substring(7) : fullPath;
    }

    private static bool IsScriptAsset(string assetPath)
    {
        return assetPath.EndsWith(".cs", System.StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsInSpecialFolder(string assetPath)
    {
        return assetPath.Contains("/Resources/") || assetPath.Contains("/Editor/");
    }
}
#endif