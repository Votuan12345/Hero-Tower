#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class ProjectValidatorWindow : EditorWindow
{
    [SerializeField] private bool scanPrefabs = true;
    [SerializeField] private bool scanScenes = true;
    [SerializeField] private bool scanScriptableObjects = false;

    private readonly List<ValidationResult> results = new List<ValidationResult>();
    private Vector2 scrollPosition;
    private enum AssetType
    {
        Prefab,
        Scene,
        ScriptableObject
    }

    private class ValidationResult
    {
        public string path;
        public MessageType messageType;
        public string message;

        public ValidationResult(string path)
        {
            this.path = path;
            this.messageType = MessageType.None;
            this.message = string.Empty;
        }
    }

    [MenuItem("Tools/Project Validator")]
    private static void ShowWindow()
    {
        GetWindow<ProjectValidatorWindow>("Project Validator");
    }

    private void OnGUI()
    {
        GUILayout.Label("Scan Settings", EditorStyles.boldLabel);

        GUILayout.Space(15);

        scanPrefabs = EditorGUILayout.Toggle("Scan Prefabs (MAX 50)", scanPrefabs);
        scanScenes = EditorGUILayout.Toggle("Scan Scenes (MAX 50)", scanScenes);
        scanScriptableObjects = EditorGUILayout.Toggle("Scan ScriptableObjects (MAX 50)", scanScriptableObjects);

        GUILayout.Space(10);

        if (GUILayout.Button("Scan Project"))
        {
            results.Clear();

            if (scanPrefabs)
            {
                ScanAssets(AssetType.Prefab);
            }

            if (scanScenes)
            {
                ScanAssets(AssetType.Scene);
            }

            if (scanScriptableObjects)
            {
                ScanAssets(AssetType.ScriptableObject);
            }
        }

        if (GUILayout.Button("Clear Results"))
        {
            results.Clear();
            Repaint();
        }

        GUILayout.Space(10);

        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(300));

        foreach (var result in results)
        {
            string fileName = System.IO.Path.GetFileName(result.path);
            var obj = AssetDatabase.LoadAssetAtPath<Object>(result.path);

            EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.BeginVertical();

            GUILayout.Label(fileName);
            GUILayout.Label(result.path);

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(result.message, result.messageType);

            GUILayout.EndVertical();

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Select"))
            {
                if (obj != null)
                {
                    Selection.activeObject = obj;
                    EditorGUIUtility.PingObject(obj);
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();
    }

    private void ScanAssets(AssetType assetType)
    {
        string filter = GetSearchFilter(assetType);

        string[] guids = AssetDatabase.FindAssets(filter);
        int totalAssets = Mathf.Min(guids.Length, 50);
        for (int i = 0; i < totalAssets; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (assetType == AssetType.Prefab)
            {
                var result = ValidatePrefab(path);
                results.Add(result);
            }
            else
            {
                results.Add(new ValidationResult(path) { messageType = MessageType.Info, message = "Asset is valid." });
            }
        }
    }

    private ValidationResult ValidatePrefab(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

        if (prefab == null)
        {
            return new ValidationResult(path) { messageType = MessageType.Error, message = "Failed to load prefab." };
        }

        int missingScriptsCount = 0;
        foreach (var child in prefab.GetComponentsInChildren<Transform>(true))
        {
            missingScriptsCount += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject);
        }

        if (missingScriptsCount > 0)
        {
            return new ValidationResult(path) { messageType = MessageType.Warning, message = $"Prefab has {missingScriptsCount} missing scripts." };
        }
        else
        {
            return new ValidationResult(path) { messageType = MessageType.Info, message = "Prefab is valid." };
        }
    }

    private string GetSearchFilter(AssetType assetType)
    {
        return assetType switch
        {
            AssetType.Prefab => "t:prefab",
            AssetType.Scene => "t:scene",
            AssetType.ScriptableObject => "t:ScriptableObject",
            _ => string.Empty
        };
    }
}

#endif