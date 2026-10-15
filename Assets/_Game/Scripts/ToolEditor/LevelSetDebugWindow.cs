#if UNITY_EDITOR
using HeroTower.Level;
using UnityEditor;
using UnityEngine;

public class LevelSetDebugWindow : EditorWindow
{
    [MenuItem("Tools/Level Set Debug")]
    private static void Open()
    {
        GetWindow<LevelSetDebugWindow>("Level Set Debug");
    }

    private void OnInspectorUpdate()
    {
        Repaint();
    }

    private void OnGUI()
    {
        string raw = EditorPrefs.GetString(LevelSetService.EditorOverrideKey, "");

        EditorGUILayout.LabelField("Override (EditorPrefs)", string.IsNullOrWhiteSpace(raw) ? "(không — dùng Remote Config)" : raw);
        EditorGUILayout.LabelField("Bộ đang dùng (runtime)", LevelSetService.Active.ToString());
        EditorGUILayout.LabelField("Locked", LevelSetService.Locked?.ToString() ?? "(chưa khoá)");
        EditorGUILayout.LabelField("Attribution", LevelSetService.IsAttributionDone ? "đã có" : "chưa có");
        EditorGUILayout.HelpBox("Đổi override xong: Stop rồi Play lại để áp dụng.", MessageType.Info);
        EditorGUILayout.Space();

        if (GUILayout.Button("Dùng bộ Normal"))
            EditorPrefs.SetString(LevelSetService.EditorOverrideKey, LevelSetSelector.NormalValue);

        if (GUILayout.Button("Dùng bộ TapJoy"))
            EditorPrefs.SetString(LevelSetService.EditorOverrideKey, LevelSetSelector.TapJoyValue);

        if (GUILayout.Button("Tắt override (dùng Remote Config)"))
            EditorPrefs.DeleteKey(LevelSetService.EditorOverrideKey);
    }
}
#endif
