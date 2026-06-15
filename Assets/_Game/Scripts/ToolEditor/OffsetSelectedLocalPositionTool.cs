#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class OffsetSelectedLocalPositionTool : EditorWindow
{
    private Vector3 _localPositionOffset;

    [MenuItem("Tools/Offset Selected Local Position")]
    public static void ShowWindow()
    {
        GetWindow<OffsetSelectedLocalPositionTool>("Offset Local Position");
    }

    private void OnGUI()
    {
        GUILayout.Label("Offset Selected Local Position", EditorStyles.boldLabel);

        _localPositionOffset = EditorGUILayout.Vector3Field("Local Position Offset", _localPositionOffset);

        var selectedTransforms = GetSelectedTransforms();
        if (selectedTransforms.Count == 0)
        {
            EditorGUILayout.HelpBox("Select one or more GameObjects in the Scene, Hierarchy, or Prefab Mode.", MessageType.Info);
            return;
        }

        EditorGUILayout.HelpBox($"Selected transforms: {selectedTransforms.Count}", MessageType.None);

        using (new EditorGUI.DisabledScope(_localPositionOffset == Vector3.zero))
        {
            if (GUILayout.Button("Apply Offset"))
                ApplyOffset(selectedTransforms);
        }
    }

    private static List<Transform> GetSelectedTransforms()
    {
        var result = new List<Transform>();
        var selectedObjects = Selection.gameObjects;

        if (selectedObjects == null)
            return result;

        foreach (var selectedObject in selectedObjects)
        {
            if (selectedObject == null || selectedObject.transform == null)
                continue;

            result.Add(selectedObject.transform);
        }

        return result;
    }

    private void ApplyOffset(IReadOnlyList<Transform> transforms)
    {
        if (transforms == null || transforms.Count == 0)
            return;

        var undoObjects = new Object[transforms.Count];
        for (var i = 0; i < transforms.Count; i++)
            undoObjects[i] = transforms[i];

        Undo.RecordObjects(undoObjects, "Offset Selected Local Position");

        foreach (var targetTransform in transforms)
        {
            if (targetTransform == null)
                continue;

            targetTransform.localPosition += _localPositionOffset;
            if (PrefabUtility.IsPartOfPrefabInstance(targetTransform))
                PrefabUtility.RecordPrefabInstancePropertyModifications(targetTransform);

            EditorUtility.SetDirty(targetTransform);
        }

        Debug.Log($"Applied local position offset {_localPositionOffset} to {transforms.Count} selected objects.");
    }

    private void OnSelectionChange()
    {
        Repaint();
    }
}
#endif
