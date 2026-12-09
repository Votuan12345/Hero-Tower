// Probe đòn cầu (Sách B): render hero attack2.1/attack2.2 theo thời gian + vị trí bone book / vfx_book1 / slot guangqiu, và VFX tạm hiện tại (Shadow_Orb, Shadow_OrbBoom).
var outDir = @"C:/Users/VoTuan/AppData/Local/Temp/claude/s/375208197309/scratchpad/";
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 3.2f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.91f, 0.88f, 0.78f);
cam.transform.position = new UnityEngine.Vector3(0f, 2.6f, -20f);
const int W = 300, H = 320;
var rt = new UnityEngine.RenderTexture(W, H, 24); cam.targetTexture = rt;
var log = new System.Text.StringBuilder();
var shots = new (string anim, float t)[] { ("anim_tam_xa/attack2.1", 0f), ("anim_tam_xa/attack2.1", 0.15f), ("anim_tam_xa/attack2.1", 0.3f), ("anim_tam_xa/attack2.1", 0.4f), ("anim_tam_xa/attack2.1", 0.5f), ("anim_tam_xa/attack2.1", 0.6f), ("anim_tam_xa/attack2.1", 0.7f), ("anim_tam_xa/attack2.2", 0.2f), ("anim_tam_xa/attack2.2", 0.45f) };
var sheet = new UnityEngine.Texture2D(W * shots.Length, H * 2, UnityEngine.TextureFormat.RGBA32, false);
System.Action<int, int> grab = (col, row) =>
{
    cam.Render(); UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGBA32, false);
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply();
    sheet.SetPixels(col * W, (1 - row) * H, W, H, tex.GetPixels());
};
for (int i = 0; i < shots.Length; i++)
{
    var hero = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Hero_ShadowPrince.prefab"), scene);
    var sa = hero.GetComponentInChildren<Spine.Unity.SkeletonAnimation>();
    sa.Initialize(true);
    var skin = new Spine.Skin("combo");
    foreach (var n in new[] { "default", "clothes/co_ao_choang" }) { var sk = sa.Skeleton.Data.FindSkin(n); if (sk != null) skin.AddSkin(sk); }
    sa.Skeleton.SetSkin(skin); sa.Skeleton.SetSlotsToSetupPose();
    var te = sa.AnimationState.SetAnimation(0, shots[i].anim, false); te.MixDuration = 0f; te.TrackTime = shots[i].t; te.TimeScale = 0f;
    sa.Update(0f); sa.LateUpdate();
    foreach (var bn in new[] { "book", "vfx_book1" })
    {
        var b = sa.Skeleton.FindBone(bn);
        var wp = sa.transform.TransformPoint(b.WorldX, b.WorldY, 0f);
        log.Append($"{shots[i].anim}@{shots[i].t:0.00} {bn} ({wp.x:0.00},{wp.y:0.00}) ");
    }
    var gs = sa.Skeleton.FindSlot("guangqiu");
    log.Append($"guangqiu a={gs.A:0.00} att={(gs.Attachment != null ? gs.Attachment.Name : "-")} bone={gs.Bone.Data.Name}\n");
    if (i == 0) log.AppendLine($"hero scale {hero.transform.lossyScale} sa scale {sa.transform.lossyScale} skel scaleX {sa.Skeleton.ScaleX}");
    grab(i, 0);
    UnityEngine.Object.DestroyImmediate(hero);
}
// Hàng 2: VFX tạm hiện tại.
var orb = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Vfx/Shadow_Orb.prefab");
var boom = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Vfx/Shadow_OrbBoom.prefab");
var vet = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Model_Spine/Character/Shadow Prince/Particle Systems/eff_vet_no.prefab");
var row2 = new (UnityEngine.GameObject pf, float t)[] { (orb, 0.1f), (orb, 0.3f), (boom, 0.05f), (boom, 0.15f), (boom, 0.3f), (vet, 0.05f), (vet, 0.15f), (vet, 0.25f) };
for (int i = 0; i < row2.Length; i++)
{
    var inst = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(row2[i].pf, scene);
    inst.transform.position = new UnityEngine.Vector3(0f, 2.6f, 0f);
    foreach (var ps in inst.GetComponentsInChildren<UnityEngine.ParticleSystem>()) ps.Simulate(row2[i].t, false, true);
    grab(i, 1);
    UnityEngine.Object.DestroyImmediate(inst);
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + "shadow_orb_probe.png", sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
System.IO.File.WriteAllText(outDir + "shadow_orb_probe.txt", log.ToString());
return log.ToString();
