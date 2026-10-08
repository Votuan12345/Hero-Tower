#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

public class AdsSegmentDebugWindow : EditorWindow
{
    private const string ConfigPrefsKey = "AdsSegment_Config";

    [SerializeField] private string simulatedCampaign = "TJ_US_TEST_01";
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
        DrawSimulateCampaign();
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
            EditorGUILayout.Toggle("Refetch Pending", AdsSegmentService.IsRefetchPending);
            EditorGUILayout.TextField("Saved Campaign", AdsSegmentService.SavedCampaign);

            var c = AdsSegmentService.Current;
            EditorGUILayout.LabelField("Current Config", EditorStyles.boldLabel);
            EditorGUILayout.Toggle(AdsSegmentConfig.KeyAdsEnabled, c.AdsEnabled);
            EditorGUILayout.Toggle(AdsSegmentConfig.KeyInterstitialEnabled, c.InterstitialEnabled);
            EditorGUILayout.Toggle(AdsSegmentConfig.KeyRewardedEnabled, c.RewardedEnabled);
            EditorGUILayout.IntField(AdsSegmentConfig.KeyStartDelaySec, c.StartDelaySec);
            EditorGUILayout.IntField(AdsSegmentConfig.KeyIntervalSec, c.InterstitialIntervalSec);
            EditorGUILayout.Toggle(AdsSegmentConfig.KeyBackupInterEnabled, c.BackupInterEnabled);

            EditorGUILayout.LabelField("Can Show", EditorStyles.boldLabel);
            EditorGUILayout.Toggle("App Open", AdsSegmentService.CanShowAppOpen);
            EditorGUILayout.Toggle("Banner / MREC", AdsSegmentService.CanShowBanner);
            EditorGUILayout.Toggle("Interstitial", AdsSegmentService.CanShowInter);
            EditorGUILayout.Toggle("Rewarded", AdsSegmentService.CanShowRewarded);

            EditorGUILayout.LabelField("Saved Config (PlayerPrefs)", EditorStyles.boldLabel);
            EditorGUILayout.TextArea(PlayerPrefs.GetString(ConfigPrefsKey, "(none)"));
        }
    }

    private void DrawSimulateCampaign()
    {
        EditorGUILayout.LabelField("Simulate AppsFlyer Campaign", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Gọi OnConversionData với af_status = Non-organic. Đã có Saved Campaign thì bị bỏ qua (giữ campaign đầu). " +
            "Ngoài Play Mode Firebase chưa sẵn sàng → chỉ lưu.",
            MessageType.None);
        simulatedCampaign = EditorGUILayout.TextField("Campaign", simulatedCampaign);

        if (GUILayout.Button("Simulate Conversion Data"))
            AdsSegmentService.OnConversionData(AdsSegmentService.EditorBuildConversionJson(simulatedCampaign));
    }

    private void DrawOverride()
    {
        EditorGUILayout.LabelField("Override Config (không lưu PlayerPrefs)", EditorStyles.boldLabel);
        overrideConfig.AdsEnabled = EditorGUILayout.Toggle(AdsSegmentConfig.KeyAdsEnabled, overrideConfig.AdsEnabled);
        overrideConfig.InterstitialEnabled = EditorGUILayout.Toggle(AdsSegmentConfig.KeyInterstitialEnabled, overrideConfig.InterstitialEnabled);
        overrideConfig.RewardedEnabled = EditorGUILayout.Toggle(AdsSegmentConfig.KeyRewardedEnabled, overrideConfig.RewardedEnabled);
        overrideConfig.StartDelaySec = EditorGUILayout.IntField(AdsSegmentConfig.KeyStartDelaySec, overrideConfig.StartDelaySec);
        overrideConfig.InterstitialIntervalSec = EditorGUILayout.IntField(AdsSegmentConfig.KeyIntervalSec, overrideConfig.InterstitialIntervalSec);
        overrideConfig.BackupInterEnabled = EditorGUILayout.Toggle(AdsSegmentConfig.KeyBackupInterEnabled, overrideConfig.BackupInterEnabled);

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

        if (GUILayout.Button("Clear Saved Campaign + Config") &&
            EditorUtility.DisplayDialog("Ads Segment", "Xoá AdsSegment_Campaign và AdsSegment_Config trong PlayerPrefs?", "Xoá", "Huỷ"))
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
