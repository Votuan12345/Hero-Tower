// Dò góc xoay vết chém Sword_Slash_26f cho đòn bổ + vị trí tay cầm kiếm (chỉ đọc, chỉ chụp ảnh).
var outDir = @"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\";
var log = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 3.8f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.16f, 0.18f, 0.22f, 1f);
const int W = 260;
var rt = new UnityEngine.RenderTexture(W, W, 24); cam.targetTexture = rt;
var heroPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Character/Heroes/Hero_ChronoKnight.prefab");
var src = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/eff_sword_attacks_3.prefab");
var arcSrc = src.transform.Find("Finisher arc").gameObject;
float[] rots = { 0f, 35f, 70f, 105f, 140f };
bool[] flips = { false, true };
var sheet = new UnityEngine.Texture2D(W * rots.Length, W * flips.Length, UnityEngine.TextureFormat.RGBA32, false);
System.Func<float, UnityEngine.GameObject> spawnHero = t =>
{
    var hero = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(heroPrefab, scene);
    var sa = hero.GetComponent<Spine.Unity.SkeletonAnimation>(); sa.Initialize(true);
    var skin = new Spine.Skin("c"); foreach (var n in new[] { "default", "clothes/skin_giap", "weapon/sword_kiem" }) skin.AddSkin(sa.Skeleton.Data.FindSkin(n));
    sa.Skeleton.SetSkin(skin); sa.Skeleton.SetSlotsToSetupPose();
    var te = sa.AnimationState.SetAnimation(0, "sword_attacks_1", false); te.MixDuration = 0; te.TrackTime = t; te.TimeScale = 0;
    sa.Update(0); sa.LateUpdate();
    return hero;
};
// Vị trí tay sau (cầm kiếm) theo thời gian
{
    foreach (var t in new[] { 0.3f, 0.45f, 0.6f, 0.75f, 0.85f, 0.95f, 1.05f })
    {
        var h = spawnHero(t); var sa = h.GetComponent<Spine.Unity.SkeletonAnimation>();
        var b = sa.Skeleton.FindBone("arm_re_2_original2");
        var slot = sa.Skeleton.FindSlot("hand");
        log.AppendLine("t=" + t + " hand=" + new UnityEngine.Vector2(b.WorldX, b.WorldY) + " rot=" + b.WorldRotationX.ToString("0") + " attach=" + (slot.Attachment != null ? slot.Attachment.Name : "-"));
        UnityEngine.Object.DestroyImmediate(h);
    }
}
for (int fi = 0; fi < flips.Length; fi++)
for (int ri = 0; ri < rots.Length; ri++)
{
    var hero = spawnHero(0.97f);
    var arc = UnityEngine.Object.Instantiate(arcSrc);
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(arc, scene);
    arc.transform.position = new UnityEngine.Vector3(-1.6f, 2.4f, 0f);
    arc.transform.localScale = new UnityEngine.Vector3(flips[fi] ? -0.45f : 0.45f, 0.45f, 0.45f);
    arc.transform.eulerAngles = new UnityEngine.Vector3(0, 0, rots[ri]);
    var ps = arc.GetComponent<UnityEngine.ParticleSystem>();
    var m = ps.main; m.startDelay = 0f;
    ps.Simulate(0.13f, true, true);
    cam.transform.position = new UnityEngine.Vector3(-1.2f, 2.6f, -20f);
    cam.Render();
    UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(W, W, UnityEngine.TextureFormat.RGBA32, false);
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, W), 0, 0); tex.Apply();
    sheet.SetPixels(ri * W, (flips.Length - 1 - fi) * W, W, W, tex.GetPixels());
    UnityEngine.Object.DestroyImmediate(hero); UnityEngine.Object.DestroyImmediate(arc);
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + "chop2_probe.png", sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
System.IO.File.WriteAllText(outDir + "chop2_probe.txt", log.ToString());
return "ok";
