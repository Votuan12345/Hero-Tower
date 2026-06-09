#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using HeroTower.Editor;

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
        DrawRemoveTerrainCellMarkers();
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

    private void DrawRemoveTerrainCellMarkers()
    {
        EditorGUILayout.Space(12);
        GUILayout.Label("Remove Terrain Cell Markers", EditorStyles.boldLabel);

        GameObject[] selectedObjects = Selection.gameObjects;
        if (selectedObjects == null || selectedObjects.Length == 0)
        {
            EditorGUILayout.HelpBox("Select GD_Terrain_Root or a parent object first.", MessageType.None);
            return;
        }

        EditorGUILayout.HelpBox("TerrainCellMarker is a valid component, not a missing script. Use this if you want to strip marker data from selected objects.", MessageType.Info);

        if (GUILayout.Button("Remove TerrainCellMarker Components"))
        {
            foreach (GameObject parentObj in selectedObjects)
                RemoveTerrainCellMarkers(parentObj);
        }
    }

    private void RemoveTerrainCellMarkers(GameObject parentObj)
    {
        Undo.RegisterFullObjectHierarchyUndo(parentObj, "Remove TerrainCellMarker Components");

        int totalRemovedCount = 0;
        var markers = parentObj.GetComponentsInChildren<TerrainCellMarker>(true);
        foreach (var marker in markers)
        {
            Undo.DestroyObjectImmediate(marker);
            totalRemovedCount++;
        }

        EditorUtility.SetDirty(parentObj);
        Debug.Log($"A total of {totalRemovedCount} TerrainCellMarker components were removed from {parentObj.name} and its child objects.");
    }
    
    private void OnSelectionChange()
    {
        Repaint();
    }
}
#endif
