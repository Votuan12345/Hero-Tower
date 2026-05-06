#if UNITY_EDITOR
// Editor/SkinnedMeshMergerTool.cs
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

public class SkinnedMeshMergerTool : EditorWindow
{
    // ─── Settings ───
    private GameObject rigSource;
    private List<GameObject> fbxSources = new List<GameObject>();
    private string outputName   = "Character_Merged";
    private string prefabFolder = "Assets/Characters/Prefabs";
    private Vector2 scroll;
    private bool fbxListExpanded = true;
    private Vector2 fbxListScroll;

    // ─── Validation ───
    private List<string> validationErrors   = new List<string>();
    private List<string> validationWarnings = new List<string>();
    private bool validated = false;

    // ─── Log ───
    private List<string> buildLog = new List<string>();
    private Vector2 logScroll;
    private bool showLog = false;

    [MenuItem("Tools/Skinned Mesh Merger")]
    public static void Open() => GetWindow<SkinnedMeshMergerTool>("Skinned Mesh Merger");

    // ─────────────────────────────────────────────
    // GUI
    // ─────────────────────────────────────────────
    private void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);

        DrawHeader();
        EditorGUILayout.Space(6);
        DrawRigField();
        EditorGUILayout.Space(6);
        DrawFbxList();
        EditorGUILayout.Space(6);
        DrawOutputSettings();
        EditorGUILayout.Space(6);
        DrawValidationPanel();
        EditorGUILayout.Space(8);
        DrawActionButtons();
        EditorGUILayout.Space(6);
        DrawLog();

        EditorGUILayout.EndScrollView();
    }

    private void DrawHeader()
    {
        EditorGUILayout.LabelField("Skinned Mesh Merger Tool", EditorStyles.whiteLargeLabel);
        EditorGUILayout.LabelField("Gộp nhiều FBX vào 1 Prefab dùng chung Rig", EditorStyles.miniLabel);
        DrawSeparator();
    }

    private void DrawRigField()
    {
        GUILayout.Label("① Rig Source", EditorStyles.boldLabel);

        EditorGUI.BeginChangeCheck();
        rigSource = (GameObject)EditorGUILayout.ObjectField(
            "Rig (FBX / Prefab)", rigSource, typeof(GameObject), false);
        if (EditorGUI.EndChangeCheck()) ResetValidation();

        if (rigSource != null)
        {
            string assetPath = AssetDatabase.GetAssetPath(rigSource);
            bool isFbx = assetPath.ToLower().EndsWith(".fbx");
            EditorGUILayout.LabelField("Asset path", assetPath, EditorStyles.miniLabel);
            EditorGUILayout.LabelField("Type", isFbx ? "FBX Model" : "Prefab", EditorStyles.miniLabel);
        }

        EditorGUILayout.HelpBox(
            "Kéo FBX hoặc Prefab chứa Armature (bones). " +
            "Tool sẽ instantiate và tách độc lập khỏi asset gốc.",
            MessageType.Info);
    }

    private void DrawFbxList()
    {
        EditorGUILayout.BeginHorizontal();
        fbxListExpanded = EditorGUILayout.Foldout(
            fbxListExpanded,
            $"② FBX Sources ({fbxSources.Count} file)",
            true, EditorStyles.foldoutHeader);

        GUILayout.FlexibleSpace();

        if (GUILayout.Button("+ Add", GUILayout.Width(52)))
        {
            fbxSources.Add(null);
            ResetValidation();
        }

        if (fbxSources.Count > 0)
        {
            GUI.color = new Color(1f, 0.6f, 0.6f);
            if (GUILayout.Button("Clear All", GUILayout.Width(70)))
            {
                fbxSources.Clear();
                ResetValidation();
            }
            GUI.color = Color.white;
        }

        EditorGUILayout.EndHorizontal();

        if (!fbxListExpanded) return;

        // ── Drag & Drop Zone ──
        Rect dropRect = EditorGUILayout.GetControlRect(false, 44);
        GUI.Box(dropRect, "↓  Kéo thả nhiều FBX vào đây  ↓", EditorStyles.helpBox);

        Event evt = Event.current;
        if (dropRect.Contains(evt.mousePosition))
        {
            if (evt.type == EventType.DragUpdated)
            {
                bool hasValid = DragAndDrop.objectReferences.Any(o => o is GameObject);
                DragAndDrop.visualMode = hasValid
                    ? DragAndDropVisualMode.Copy
                    : DragAndDropVisualMode.Rejected;
                evt.Use();
            }
            else if (evt.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                int added = 0, skipped = 0;

                foreach (var obj in DragAndDrop.objectReferences)
                {
                    var go = obj as GameObject;
                    if (go == null) continue;
                    string path = AssetDatabase.GetAssetPath(go);
                    if (string.IsNullOrEmpty(path)) continue;
                    if (fbxSources.Contains(go)) { skipped++; continue; }
                    fbxSources.Add(go);
                    added++;
                }

                if (added > 0)   Log($"Đã thêm {added} FBX.");
                if (skipped > 0) LogWarn($"Bỏ qua {skipped} file trùng.");
                ResetValidation();
                evt.Use();
            }

            if (evt.type == EventType.Repaint
                && DragAndDrop.visualMode == DragAndDropVisualMode.Copy)
            {
                EditorGUI.DrawRect(dropRect, new Color(0.3f, 0.7f, 0.3f, 0.2f));
                Handles.BeginGUI();
                Handles.DrawSolidRectangleWithOutline(
                    dropRect, Color.clear, new Color(0.3f, 0.9f, 0.3f, 0.9f));
                Handles.EndGUI();
            }
        }

        EditorGUILayout.Space(2);

        if (fbxSources.Count == 0)
        {
            EditorGUILayout.LabelField("— Chưa có FBX nào —",
                EditorStyles.centeredGreyMiniLabel);
            return;
        }

        float rowH      = 20f;
        float maxVisible = 8f;
        float listH     = Mathf.Min(fbxSources.Count, maxVisible) * rowH;

        fbxListScroll = EditorGUILayout.BeginScrollView(
            fbxListScroll, GUILayout.Height(listH + 4));

        for (int i = 0; i < fbxSources.Count; i++)
        {
            EditorGUILayout.BeginHorizontal(GUILayout.Height(rowH));

            GUILayout.Label($"{i + 1}.", EditorStyles.miniLabel, GUILayout.Width(20));

            EditorGUI.BeginChangeCheck();
            fbxSources[i] = (GameObject)EditorGUILayout.ObjectField(
                fbxSources[i], typeof(GameObject), false);
            if (EditorGUI.EndChangeCheck()) ResetValidation();

            if (fbxSources[i] != null)
            {
                string ap  = AssetDatabase.GetAssetPath(fbxSources[i]);
                bool isFbx = ap.ToLower().EndsWith(".fbx");
                GUI.color  = isFbx ? new Color(0.6f, 0.8f, 1f) : new Color(1f, 0.85f, 0.4f);
                GUILayout.Label(isFbx ? "FBX" : "Prefab",
                    EditorStyles.centeredGreyMiniLabel, GUILayout.Width(40));
                GUI.color = Color.white;
            }
            else
            {
                GUILayout.Space(44);
            }

            GUI.color = new Color(1f, 0.5f, 0.5f);
            if (GUILayout.Button("✕", GUILayout.Width(20), GUILayout.Height(18)))
            {
                fbxSources.RemoveAt(i);
                ResetValidation();
                EditorGUILayout.EndHorizontal();
                break;
            }
            GUI.color = Color.white;

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();

        if (fbxSources.Count > maxVisible)
            EditorGUILayout.LabelField(
                $"Hiển thị {(int)maxVisible}/{fbxSources.Count} — cuộn để xem thêm",
                EditorStyles.centeredGreyMiniLabel);
    }

    private void DrawOutputSettings()
    {
        GUILayout.Label("③ Output Settings", EditorStyles.boldLabel);

        EditorGUI.BeginChangeCheck();
        outputName = EditorGUILayout.TextField("Prefab Name", outputName);

        EditorGUILayout.BeginHorizontal();
        prefabFolder = EditorGUILayout.TextField("Prefab Folder", prefabFolder);
        if (GUILayout.Button("…", GUILayout.Width(24)))
            BrowseFolder(ref prefabFolder);
        EditorGUILayout.EndHorizontal();

        if (EditorGUI.EndChangeCheck()) ResetValidation();

        if (!string.IsNullOrEmpty(outputName))
            EditorGUILayout.LabelField("→ Prefab",
                $"{prefabFolder}/{outputName}.prefab", EditorStyles.miniLabel);
    }

    private void DrawValidationPanel()
    {
        DrawSeparator();

        if (!validated)
        {
            EditorGUILayout.HelpBox("Nhấn 'Validate' để kiểm tra trước khi build.", MessageType.None);
            return;
        }

        if (validationErrors.Count == 0 && validationWarnings.Count == 0)
        {
            EditorGUILayout.HelpBox("✓ Tất cả kiểm tra đều qua. Sẵn sàng build!", MessageType.Info);
            return;
        }

        foreach (var err  in validationErrors)   EditorGUILayout.HelpBox("✗ " + err,  MessageType.Error);
        foreach (var warn in validationWarnings) EditorGUILayout.HelpBox("⚠ " + warn, MessageType.Warning);
    }

    private void DrawActionButtons()
    {
        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("Validate", GUILayout.Height(30)))
            RunValidation();

        bool canBuild = validated && validationErrors.Count == 0;
        GUI.enabled = canBuild;
        GUI.color   = canBuild ? new Color(0.4f, 0.9f, 0.4f) : Color.white;
        if (GUILayout.Button("▶  Build Prefab", GUILayout.Height(30)))
            BuildPrefab();
        GUI.color   = Color.white;
        GUI.enabled = true;

        EditorGUILayout.EndHorizontal();
    }

    private void DrawLog()
    {
        if (buildLog.Count == 0) return;

        showLog = EditorGUILayout.Foldout(showLog,
            $"Build Log ({buildLog.Count} entries)", true);
        if (!showLog) return;

        logScroll = EditorGUILayout.BeginScrollView(logScroll, GUILayout.MaxHeight(160));
        foreach (var line in buildLog)
        {
            GUI.color = line.StartsWith("[ERR]") ? Color.red
                      : line.StartsWith("[WRN]") ? Color.yellow
                      : Color.white;
            EditorGUILayout.LabelField(line, EditorStyles.miniLabel);
        }
        GUI.color = Color.white;
        EditorGUILayout.EndScrollView();

        if (GUILayout.Button("Clear Log", GUILayout.Width(80)))
            buildLog.Clear();
    }

    // ─────────────────────────────────────────────
    // Validation
    // ─────────────────────────────────────────────
    private void RunValidation()
    {
        validationErrors.Clear();
        validationWarnings.Clear();

        if (rigSource == null)
            validationErrors.Add("Chưa chọn Rig Source.");

        if (fbxSources.Count == 0)
            validationErrors.Add("Chưa có FBX source nào.");

        for (int i = 0; i < fbxSources.Count; i++)
            if (fbxSources[i] == null)
                validationErrors.Add($"FBX {i + 1} chưa được gán.");

        var dupes = fbxSources
            .Where(f => f != null)
            .GroupBy(f => f)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key.name);
        foreach (var d in dupes)
            validationWarnings.Add($"FBX '{d}' bị trùng trong danh sách.");

        if (string.IsNullOrWhiteSpace(outputName))
            validationErrors.Add("Chưa đặt tên Prefab.");
        else if (outputName.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
            validationErrors.Add("Tên Prefab chứa ký tự không hợp lệ.");

        if (!prefabFolder.StartsWith("Assets"))
            validationErrors.Add("Prefab Folder phải bắt đầu bằng 'Assets'.");

        string prefabPath = $"{prefabFolder}/{outputName}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
            validationWarnings.Add($"'{outputName}.prefab' đã tồn tại → sẽ bị ghi đè.");

        if (rigSource != null && fbxSources.Count > 0 && fbxSources.All(f => f != null))
            ValidateBoneMapping();

        validated = true;
        Repaint();
    }

    private void ValidateBoneMapping()
    {
        var tempList = new List<GameObject>();
        try
        {
            var rigInst = (GameObject)PrefabUtility.InstantiatePrefab(rigSource);
            rigInst.hideFlags = HideFlags.HideAndDontSave;
            tempList.Add(rigInst);

            var rigBoneNames = rigInst
                .GetComponentsInChildren<Transform>(true)
                .Select(t => t.name)
                .ToHashSet();

            foreach (var fbx in fbxSources.Where(f => f != null))
            {
                var fbxInst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                fbxInst.hideFlags = HideFlags.HideAndDontSave;
                tempList.Add(fbxInst);

                var smrs = fbxInst.GetComponentsInChildren<SkinnedMeshRenderer>(true);

                if (smrs.Length == 0)
                    validationWarnings.Add($"'{fbx.name}' không có Skinned Mesh Renderer nào.");

                foreach (var smr in smrs)
                {
                    var missing = smr.bones
                        .Where(b => b != null && !rigBoneNames.Contains(b.name))
                        .Select(b => b.name)
                        .Distinct().ToList();

                    if (missing.Count > 0)
                        validationErrors.Add(
                            $"'{smr.gameObject.name}': {missing.Count} bone không khớp → " +
                            string.Join(", ", missing.Take(5)) +
                            (missing.Count > 5 ? $" ... (+{missing.Count - 5})" : ""));
                }
            }
        }
        finally
        {
            foreach (var t in tempList)
                if (t != null) { t.hideFlags = HideFlags.None; DestroyImmediate(t); }
        }
    }

    // ─────────────────────────────────────────────
    // Core Logic
    // ─────────────────────────────────────────────
    private void BuildPrefab()
    {
        buildLog.Clear();
        showLog = true;

        var tempInstances = new List<GameObject>();
        GameObject root = null;

        try
        {
            EnsureFolder(prefabFolder);
            Log("Folder ready.");

            // 1. Tạo root
            root = new GameObject(outputName);
            Log($"Root created: '{outputName}'");

            // 2. Instantiate rig → gắn vào root
            var rigInstance = (GameObject)PrefabUtility.InstantiatePrefab(rigSource);
            tempInstances.Add(rigInstance);

            if (PrefabUtility.IsPartOfPrefabInstance(rigInstance)
                && !PrefabUtility.IsPartOfModelPrefab(rigInstance))
            {
                PrefabUtility.UnpackPrefabInstance(
                    rigInstance,
                    PrefabUnpackMode.Completely,
                    InteractionMode.AutomatedAction);
                Log("Rig unpacked from Prefab.");
            }
            else
            {
                Log("Rig is FBX Model — skipped unpack.");
            }

            rigInstance.transform.SetParent(root.transform, false);
            rigInstance.name = rigSource.name;
            tempInstances.Remove(rigInstance); // root destroy kéo theo
            Log($"Rig '{rigInstance.name}' parented to root.");

            // 3. Build bone dictionary từ rig
            var rigBones = rigInstance
                .GetComponentsInChildren<Transform>(true)
                .ToDictionary(t => t.name, t => t);
            Log($"Bone dictionary: {rigBones.Count} bones.");

            Transform defaultRootBone = FindRootBone(rigInstance.transform);
            Log($"Default rootBone: '{defaultRootBone.name}'");

            int totalSMR = 0;

            // 4. Xử lý từng FBX source
            foreach (var fbx in fbxSources)
            {
                Log($"Processing: '{fbx.name}'");

                var fbxInst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                fbxInst.hideFlags = HideFlags.HideAndDontSave;
                tempInstances.Add(fbxInst);

                var smrs = fbxInst.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Log($"  Found {smrs.Length} SMR(s).");

                foreach (var smr in smrs)
                {
                    var go = new GameObject(smr.gameObject.name);
                    go.transform.SetParent(root.transform, false);
                    go.SetActive(false);

                    var newSMR = go.AddComponent<SkinnedMeshRenderer>();

                    // Reference thẳng mesh gốc — không tạo mới
                    newSMR.sharedMesh      = smr.sharedMesh;
                    newSMR.sharedMaterials = smr.sharedMaterials;

                    // Remap bones → rig mới
                    newSMR.bones = RemapBones(smr.bones, rigBones, smr.gameObject.name);

                    // Remap rootBone
                    newSMR.rootBone = (smr.rootBone != null
                        && rigBones.TryGetValue(smr.rootBone.name, out var rb))
                        ? rb : defaultRootBone;

                    newSMR.localBounds = smr.localBounds;
                    totalSMR++;

                    Log($"  SMR '{smr.gameObject.name}' → mesh: '{smr.sharedMesh.name}'");
                }
            }

            // 5. Lưu Prefab
            string prefabPath = $"{prefabFolder}/{outputName}.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Log($"Prefab saved: '{prefabPath}'");
            Log($"Done — {totalSMR} SMR(s). Mesh dùng reference từ FBX gốc.");

            EditorGUIUtility.PingObject(saved);
            EditorUtility.DisplayDialog(
                "Build Thành Công",
                $"Prefab: {prefabPath}\nSMR: {totalSMR}\n\nMesh reference thẳng từ FBX — không tạo file thừa.",
                "OK");
        }
        catch (System.Exception e)
        {
            LogError($"Build failed: {e.Message}");
            Debug.LogError($"[Merger] {e.Message}\n{e.StackTrace}");
            EditorUtility.DisplayDialog("Build Thất Bại", e.Message, "OK");
        }
        finally
        {
            foreach (var inst in tempInstances)
            {
                if (inst == null) continue;
                inst.hideFlags = HideFlags.None;
                DestroyImmediate(inst);
            }
            if (root != null)
            {
                root.hideFlags = HideFlags.None;
                DestroyImmediate(root);
            }
        }
    }

    // ─────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────
    private Transform[] RemapBones(
        Transform[] sourceBones,
        Dictionary<string, Transform> rigBones,
        string smrName)
    {
        return sourceBones.Select(b =>
        {
            if (b == null) return null;
            if (rigBones.TryGetValue(b.name, out var mapped)) return mapped;
            LogWarn($"Bone không tìm thấy '{b.name}' trong '{smrName}'");
            return null;
        }).ToArray();
    }

    private Transform FindRootBone(Transform rigRoot)
    {
        foreach (Transform t in rigRoot.GetComponentsInChildren<Transform>())
            if (t.name.Contains("Hip") || t.name.Contains("Pelvis") || t.name.Contains("Root"))
                return t;
        return rigRoot.childCount > 0 ? rigRoot.GetChild(0) : rigRoot;
    }

    private void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private void BrowseFolder(ref string target)
    {
        string chosen = EditorUtility.OpenFolderPanel("Chọn thư mục", "Assets", "");
        if (!string.IsNullOrEmpty(chosen) && chosen.StartsWith(Application.dataPath))
        {
            target = "Assets" + chosen.Substring(Application.dataPath.Length);
            ResetValidation();
            Repaint();
        }
    }

    private void ResetValidation()
    {
        validated = false;
        validationErrors.Clear();
        validationWarnings.Clear();
    }

    private void Log(string msg)      => buildLog.Add("[OK]  " + msg);
    private void LogWarn(string msg)  => buildLog.Add("[WRN] " + msg);
    private void LogError(string msg) => buildLog.Add("[ERR] " + msg);

    private void DrawSeparator()
    {
        EditorGUILayout.Space(2);
        Rect r = EditorGUILayout.GetControlRect(false, 1);
        EditorGUI.DrawRect(r, new Color(0.5f, 0.5f, 0.5f, 0.4f));
        EditorGUILayout.Space(2);
    }
}
#endif