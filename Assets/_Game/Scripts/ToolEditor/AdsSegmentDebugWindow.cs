#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

public class AdsSegmentDebugWindow : EditorWindow
{
    private const string ConfigPrefsKey = "AdsSegment_Config";

    [SerializeField] private AdsSegmentConfig overrideConfig = AdsSegmentConfig.CreateDefault();

    private Vector2 _scroll;

    [MenuItem("Tools/Ads Segment Debug")]
    private static void Open()
    {
        GetWindow<AdsSegmentDebugWindow>("Ads Segment Debug");
    }

    private void OnInspectorUpdate()
    {
        Repaint();
    }

    private void OnGUI()
    {
        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        DrawState();
        EditorGUILayout.Space();
        DrawOverride();
        EditorGUILayout.Space();
        DrawActions();

        EditorGUILayout.EndScrollView();
    }

    private static void DrawState()
    {
        EditorGUILayout.LabelField("Runtime State", EditorStyles.boldLabel);
        using (new EditorGUI.DisabledScope(true))
        {
            EditorGUILayout.Toggle("Firebase Ready", AdsSegmentService.IsFirebaseReady);
            EditorGUILayout.Toggle("Fetch In Progress", AdsSegmentService.IsFetchInProgress);

            var c = AdsSegmentService.Current;
            EditorGUILayout.LabelField("Current Config", EditorStyles.boldLabel);
            EditorGUILayout.IntField(AdsSegmentConfig.KeyStartDelaySec, c.StartDelaySec);
            EditorGUILayout.IntField(AdsSegmentConfig.KeyIntervalSec, c.InterstitialIntervalSec);
            EditorGUILayout.TextField("Remote " + AdsSegmentConfig.KeyLevelSet, AdsSegmentService.RemoteLevelSet.ToString());

            EditorGUILayout.LabelField("Saved Config (PlayerPrefs)", EditorStyles.boldLabel);
            EditorGUILayout.TextArea(PlayerPrefs.GetString(ConfigPrefsKey, "(none)"));
        }
    }

    private void DrawOverride()
    {
        EditorGUILayout.LabelField("Override Config (không lưu PlayerPrefs)", EditorStyles.boldLabel);
        overrideConfig.StartDelaySec = EditorGUILayout.IntField(AdsSegmentConfig.KeyStartDelaySec, overrideConfig.StartDelaySec);
        overrideConfig.InterstitialIntervalSec = EditorGUILayout.IntField(AdsSegmentConfig.KeyIntervalSec, overrideConfig.InterstitialIntervalSec);
        overrideConfig.LevelSet = EditorGUILayout.TextField(AdsSegmentConfig.KeyLevelSet, overrideConfig.LevelSet);

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Apply Override"))
                AdsSegmentService.EditorOverrideConfig(AdsSegmentConfig.FromJson(overrideConfig.ToJson()));

            if (GUILayout.Button("Copy From Current"))
                overrideConfig = AdsSegmentConfig.FromJson(AdsSegmentService.Current.ToJson());
        }
    }

    private static void DrawActions()
    {
        EditorGUILayout.LabelField("Actions", EditorStyles.boldLabel);

        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            if (GUILayout.Button("Fetch Remote Config Now (Play Mode)"))
                FetchNowAsync();
        }

        if (GUILayout.Button("Reload Saved Config"))
            AdsSegmentService.EditorReloadSaved();

        if (GUILayout.Button("Clear Saved Config") &&
            EditorUtility.DisplayDialog("Ads Segment", "Xoá AdsSegment_Config trong PlayerPrefs?", "Xoá", "Huỷ"))
            AdsSegmentService.EditorClearSaved();
    }

    private static async void FetchNowAsync()
    {
        try
        {
            await AdsSegmentService.FetchAndActivateAsync();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[AdsSegment] Fetch failed: {e.Message}");
        }
    }
}
#endif
