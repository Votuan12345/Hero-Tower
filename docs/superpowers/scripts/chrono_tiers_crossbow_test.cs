// Ảnh thử nỏ Chrono: hàng 1 hero cầm nỏ (bow_attacks_1) + mũi tên bay; hàng 2 hit thường; hàng 3 hit cuối. Nền be.
var outPath = @"C:\Users\VoTuan\AppData\Local\Temp\claude\s\405071078441\scratchpad\crossbow_test.png";
var O = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Crossbow/";
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 3.5f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.91f, 0.88f, 0.78f, 1f);
const int W = 220;
var rt = new UnityEngine.RenderTexture(W, W, 24); cam.targetTexture = rt;
var times = new[] { 0.03f, 0.08f, 0.14f, 0.22f, 0.32f, 0.45f };
var sheet = new UnityEngine.Texture2D(W * times.Length, W * 3, UnityEngine.TextureFormat.RGBA32, false);
void shoot(int row, int col)
{
    cam.Render(); UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(W, W, UnityEngine.TextureFormat.RGBA32, false);
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, W), 0, 0); tex.Apply();
    sheet.SetPixels(col * W, (2 - row) * W, W, W, tex.GetPixels());
}
// hàng 1: hero + bolt
var heroAnims = new[] { 0.2f, 0.4f, 0.55f, 0.7f };
for (int ci = 0; ci < times.Length; ci++)
{
    var holder = new UnityEngine.GameObject("h"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(holder, scene);
    if (ci < heroAnims.Length)
    {
        var hero = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Character/Heroes/ChronoKnight/Hero_ChronoKnight.prefab"), scene);
        hero.transform.SetParent(holder.transform, false); hero.transform.localScale = UnityEngine.Vector3.one * 0.6f;
        foreach (var wn in new[] { "WingVfx_Front", "WingVfx_Back", "ChronoTrail" }) { var wt = hero.transform.Find(wn); if (wt) wt.gameObject.SetActive(false); }
        var sa = hero.GetComponent<Spine.Unity.SkeletonAnimation>(); sa.Initialize(true);
        var skin = new Spine.Skin("combo");
        foreach (var n in new[] { "default", "clothes/skin_giap", "weapon/cung_no" }) { var sk = sa.Skeleton.Data.FindSkin(n); if (sk != null) skin.AddSkin(sk); }
        sa.Skeleton.SetSkin(skin); sa.Skeleton.SetSlotsToSetupPose();
        var te = sa.AnimationState.SetAnimation(0, "bow_attacks_1", false); te.MixDuration = 0; te.TrackTime = heroAnims[ci]; te.TimeScale = 0;
        sa.Update(0); sa.LateUpdate();
        cam.transform.position = new UnityEngine.Vector3(0.5f, 1.6f, -20f);
    }
    else
    {
        var b = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>((ci == 4 ? O + "Chrono_BoltFly.prefab" : "Assets/_Game/Prefabs/Arrow/Ice_ProjectileFly.prefab")), scene);
        b.transform.SetParent(holder.transform, false);
        foreach (var ps in b.GetComponentsInChildren<UnityEngine.ParticleSystem>()) ps.Simulate(0.15f, false, true);
        b.transform.position = new UnityEngine.Vector3(-1.5f, 0, 0);
        cam.transform.position = new UnityEngine.Vector3(2.4f, 0f, -20f);
    }
    shoot(0, ci);
    UnityEngine.Object.DestroyImmediate(holder);
}
// hàng 2, 3: hit
for (int row = 1; row <= 2; row++)
    for (int ci = 0; ci < times.Length; ci++)
    {
        var h = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(O + (row == 1 ? "Chrono_BoltHit.prefab" : "Chrono_BoltFinalHit.prefab")), scene);
        h.transform.position = UnityEngine.Vector3.zero;
        foreach (var ps in h.GetComponentsInChildren<UnityEngine.ParticleSystem>()) ps.Simulate(times[ci], false, true);
        cam.transform.position = new UnityEngine.Vector3(0f, 0.5f, -20f);
        shoot(row, ci);
        UnityEngine.Object.DestroyImmediate(h);
    }
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outPath, sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return "ok";
