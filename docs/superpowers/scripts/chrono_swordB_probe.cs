// Đo tay/mũi kiếm Chrono theo thời gian trong sword_attacks_2_3 và sword_attacks_3 (chỉ đọc).
var log = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var heroPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Character/Heroes/Hero_ChronoKnight.prefab");
var hero = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(heroPrefab, scene);
var sa = hero.GetComponent<Spine.Unity.SkeletonAnimation>(); sa.Initialize(true);
var skin = new Spine.Skin("c"); foreach (var n in new[] { "default", "clothes/skin_giap", "weapon/sword_kiem" }) skin.AddSkin(sa.Skeleton.Data.FindSkin(n));
sa.Skeleton.SetSkin(skin); sa.Skeleton.SetSlotsToSetupPose();
foreach (var an in new[] { "sword_attacks_2/sword_attacks_2_3", "sword_attacks_3" })
{
    float end = sa.Skeleton.Data.FindAnimation(an).Duration;
    log.AppendLine("== " + an + " dur=" + end.ToString("0.000"));
    for (float t = 0f; t <= end + 0.001f; t += 1f / 30f)
    {
        sa.AnimationState.ClearTracks(); sa.Skeleton.SetToSetupPose();
        var te = sa.AnimationState.SetAnimation(0, an, false); te.MixDuration = 0; te.TrackTime = t; te.TimeScale = 0;
        sa.Update(0); sa.LateUpdate();
        var slot = sa.Skeleton.FindSlot("hand");
        var bone = slot.Bone;
        float[] v;
        if (slot.Attachment is Spine.RegionAttachment ra) { v = new float[8]; ra.ComputeWorldVertices(slot, v, 0); }
        else if (slot.Attachment is Spine.VertexAttachment va) { v = new float[va.WorldVerticesLength]; va.ComputeWorldVertices(slot, v); }
        else { log.AppendLine("t=" + t.ToString("0.000") + " no attachment"); continue; }
        int n2 = v.Length / 2; int far = 0; float best = -1;
        for (int i = 0; i < n2; i++) { var d = (v[i * 2] - bone.WorldX) * (v[i * 2] - bone.WorldX) + (v[i * 2 + 1] - bone.WorldY) * (v[i * 2 + 1] - bone.WorldY); if (d > best) { best = d; far = i; } }
        int far2 = -1; float best2 = -1;
        for (int i = 0; i < n2; i++) { if (i == far) continue; var d = (v[i * 2] - bone.WorldX) * (v[i * 2] - bone.WorldX) + (v[i * 2 + 1] - bone.WorldY) * (v[i * 2 + 1] - bone.WorldY); if (d > best2) { best2 = d; far2 = i; } }
        var tip = new UnityEngine.Vector2((v[far * 2] + v[far2 * 2]) / 2, (v[far * 2 + 1] + v[far2 * 2 + 1]) / 2);
        var hand = new UnityEngine.Vector2(bone.WorldX, bone.WorldY);
        float ang = UnityEngine.Mathf.Atan2(tip.y - hand.y, tip.x - hand.x) * UnityEngine.Mathf.Rad2Deg;
        var root = sa.Skeleton.RootBone;
        log.AppendLine("t=" + t.ToString("0.000") + " attach=" + slot.Attachment.Name + " hand=" + hand.ToString("0.00") + " tip=" + tip.ToString("0.00") + " angle=" + ang.ToString("0") + " root=(" + root.WorldX.ToString("0.00") + "," + root.WorldY.ToString("0.00") + ")");
    }
}
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\9ba340b5-37b6-45c4-b227-2f9986f21c40\scratchpad\sword_tip_B.txt", log.ToString());
return "ok";
