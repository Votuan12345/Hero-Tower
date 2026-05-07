#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public class RemoveMissingScriptsTool : EditorWindow
{
    [MenuItem("Tools/Remove Missing Scripts Tool")]
    public static void ShowWindow()
    {
        GetWindow<RemoveMissingScriptsTool>("Remove Missing Scripts");
    }
    
    private void OnGUI()
    {
        GUILayout.Label("Remove Missing Scripts The Selected objects", EditorStyles.boldLabel);

        DrawRemoveMissingScripts();
    }

    private void DrawRemoveMissingScripts()
    {
        GameObject[] selectedObjects = Selection.gameObjects;
        
        if (selectedObjects == null || selectedObjects.Length == 0)
        {
            EditorGUILayout.HelpBox("No Objects Selected", MessageType.Warning);
        }
        else
        {
            EditorGUILayout.HelpBox($"Remove Missing Scripts {selectedObjects.Length} objects", MessageType.Info);
            EditorGUILayout.Space();
            
            if (GUILayout.Button("Remove"))
            {
                foreach (GameObject parentObj in selectedObjects)
                {
                    ProcessGameObject(parentObj);
                }
            }
        }
    }

    private void ProcessGameObject(GameObject parentObj)
    {
        Undo.RegisterFullObjectHierarchyUndo(parentObj, "Remove Missing Scripts");
        
        int totalRemovedCount = 0;
        
        foreach (var child in parentObj.GetComponentsInChildren<Transform>(true))
        {
            int removeCount = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(child.gameObject);
            totalRemovedCount += removeCount;
        }
        
        Debug.Log($"A total of {totalRemovedCount} missing scripts were removed from {parentObj.name} and its child objects.");
    }
    
    private void OnSelectionChange()
    {
        Repaint();
    }
}
#endif