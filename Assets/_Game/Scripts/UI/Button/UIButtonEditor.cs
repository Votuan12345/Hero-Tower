#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.UI;

[CustomEditor(typeof(UIButton))]
public class UIButtonEditor : ButtonEditor
{
    SerializedProperty isScale;
    SerializedProperty hover;
    SerializedProperty buttonImage;

    protected override void OnEnable()
    {
        base.OnEnable();
        isScale = serializedObject.FindProperty("isScale");
        hover = serializedObject.FindProperty("hover");
        buttonImage = serializedObject.FindProperty("buttonImage");
    }

    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();
        serializedObject.Update();

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("UIButton Custom Settings", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(isScale);
        EditorGUILayout.PropertyField(hover);
        EditorGUILayout.PropertyField(buttonImage);

        serializedObject.ApplyModifiedProperties();
    }
}
#endif
