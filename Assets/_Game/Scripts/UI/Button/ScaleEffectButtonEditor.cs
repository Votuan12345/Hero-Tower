#if UNITY_EDITOR
using Game.UI;
using UnityEditor;
using UnityEditor.UI;
using UnityEngine;

[CustomEditor(typeof(ScaleEffectButton))]
public class ScaleEffectButtonEditor : ButtonEditor
{
    SerializedProperty animateOnClick;
    SerializedProperty scaleAmount;
    SerializedProperty scaleUpDuration;
    SerializedProperty scaleDownDuration;
    SerializedProperty scaleEase;

    protected override void OnEnable()
    {
        base.OnEnable();

        animateOnClick = serializedObject.FindProperty("animateOnClick");
        scaleAmount = serializedObject.FindProperty("scaleAmount");
        scaleUpDuration = serializedObject.FindProperty("scaleUpDuration");
        scaleDownDuration = serializedObject.FindProperty("scaleDownDuration");
        scaleEase = serializedObject.FindProperty("scaleEase");
    }

    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Scale Click Effect", EditorStyles.boldLabel);
        EditorGUILayout.BeginVertical("box");

        EditorGUILayout.PropertyField(animateOnClick, new GUIContent("Animate On Click"));

        if (animateOnClick.boolValue)
        {
            EditorGUILayout.PropertyField(scaleAmount, new GUIContent("Scale Amount"));

            EditorGUILayout.PropertyField(scaleUpDuration,
                new GUIContent("Scale Up Duration"));

            EditorGUILayout.PropertyField(scaleDownDuration,
                new GUIContent("Scale Down Duration"));

            EditorGUILayout.PropertyField(scaleEase, new GUIContent("Scale Ease"));
        }

        EditorGUILayout.EndVertical();

        serializedObject.ApplyModifiedProperties();
    }
}
#endif
