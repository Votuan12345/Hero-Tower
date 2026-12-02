// Đo mũi kiếm + giữa lưỡi kiếm Chrono (slot hand, attachment hand_sword_1) theo thời gian trong sword_attacks_1 (chỉ đọc).
var log = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var heroPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Character/Heroes/Hero_ChronoKnight.prefab");
var hero = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(heroPrefab, scene);
var sa = hero.GetComponent<Spine.Unity.SkeletonAnimation>(); sa.Initialize(true);
var skin = new Spine.Skin("c"); foreach (var n in new[] { "default", "clothes/skin_giap", "weapon/sword_kiem" }) skin.AddSkin(sa.Skeleton.Data.FindSkin(n));
sa.Skeleton.SetSkin(skin); sa.Skeleton.SetSlotsToSetupPose();
foreach (var t in new[] { 0.6f, 0.66f, 0.7f, 0.74f, 0.78f, 0.8f, 0.82f, 0.84f, 0.86f, 0.9f, 0.95f, 1.0f })
{
    sa.AnimationState.ClearTracks(); sa.Skeleton.SetToSetupPose();
    var te = sa.AnimationState.SetAnimation(0, "sword_attacks_1", false); te.MixDuration = 0; te.TrackTime = t; te.TimeScale = 0;
    sa.Update(0); sa.LateUpdate();
    var slot = sa.Skeleton.FindSlot("hand");
    var bone = slot.Bone;
    float[] v;
    if (slot.Attachment is Spine.RegionAttachment ra) { v = new float[8]; ra.ComputeWorldVertices(slot, v, 0); }
    else if (slot.Attachment is Spine.VertexAttachment va) { v = new float[va.WorldVerticesLength]; va.ComputeWorldVertices(slot, v); }
    else { log.AppendLine("t=" + t + " no attachment"); continue; }
    int n2 = v.Length / 2; int far = 0; float best = -1;
    for (int i = 0; i < n2; i++) { var d = (v[i * 2] - bone.WorldX) * (v[i * 2] - bone.WorldX) + (v[i * 2 + 1] - bone.WorldY) * (v[i * 2 + 1] - bone.WorldY); if (d > best) { best = d; far = i; } }
    // Mũi = trung điểm 2 đỉnh xa nhất; giữa lưỡi = trung điểm tay–mũi.
    int far2 = -1; float best2 = -1;
    for (int i = 0; i < n2; i++) { if (i == far) continue; var d = (v[i * 2] - bone.WorldX) * (v[i * 2] - bone.WorldX) + (v[i * 2 + 1] - bone.WorldY) * (v[i * 2 + 1] - bone.WorldY); if (d > best2) { best2 = d; far2 = i; } }
    var tip = new UnityEngine.Vector2((v[far * 2] + v[far2 * 2]) / 2, (v[far * 2 + 1] + v[far2 * 2 + 1]) / 2);
    var hand = new UnityEngine.Vector2(bone.WorldX, bone.WorldY);
    var mid = (tip + hand) / 2;
    float minY = float.MaxValue, maxY = float.MinValue, minX = float.MaxValue, maxX = float.MinValue;
    for (int i = 0; i < n2; i++) { minX = UnityEngine.Mathf.Min(minX, v[i * 2]); maxX = UnityEngine.Mathf.Max(maxX, v[i * 2]); minY = UnityEngine.Mathf.Min(minY, v[i * 2 + 1]); maxY = UnityEngine.Mathf.Max(maxY, v[i * 2 + 1]); }
    log.AppendLine("t=" + t.ToString("0.00") + " attach=" + slot.Attachment.Name + " hand=" + hand.ToString("0.00") + " tip=" + tip.ToString("0.00") + " mid=" + mid.ToString("0.00") + " box x[" + minX.ToString("0.0") + "," + maxX.ToString("0.0") + "] y[" + minY.ToString("0.0") + "," + maxY.ToString("0.0") + "]");
}
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\sword_tip.txt", log.ToString());
return "ok";
