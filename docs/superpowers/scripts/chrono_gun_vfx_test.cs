// Ảnh test VFX súng Chrono: hàng 1–2 nổ nòng thường (ban_sung1 @0.6) nhìn trái / phải; hàng 3 nổ nòng viên cuối Boss (ban_sung3 @1.433) nhìn phải;
// hàng 4 hit thường ở scale 0.8 / 1.5 / 2.5 + hit Boss + đạn thường / đạn cuối (đứng yên, không có đuôi).
var outDir = @"C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/e8fab47f-f88f-4932-98a7-1b2aa0544695/scratchpad/";
const string Ps = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
System.Func<string, UnityEngine.GameObject> L = p => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p);
var heroPf = L("Assets/_Game/Prefabs/Character/Heroes/Hero_ChronoKnight.prefab");
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>(); cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 5f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
const int W = 240; var rt = new UnityEngine.RenderTexture(W, W, 24); cam.targetTexture = rt;
var bgFloor = new UnityEngine.Color(0.78f, 0.69f, 0.58f, 1f); var bgDark = new UnityEngine.Color(0.16f, 0.18f, 0.22f, 1f);
const int Cols = 6, Rows = 4;
var sheet = new UnityEngine.Texture2D(W * Cols, W * Rows, UnityEngine.TextureFormat.RGBA32, false);
void Shot(int row, int col, UnityEngine.Color bg, UnityEngine.Vector3 camPos)
{
    cam.backgroundColor = bg; cam.transform.position = camPos; cam.Render();
    UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(W, W, UnityEngine.TextureFormat.RGBA32, false);
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, W), 0, 0); tex.Apply();
    sheet.SetPixels(col * W, (Rows - 1 - row) * W, W, W, tex.GetPixels());
}
void Muzzle(int row, string anim, float t0, string vfx, bool faceRight, float[] dts)
{
    for (int ci = 0; ci < dts.Length; ci++)
    {
        var model = new UnityEngine.GameObject("Model"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(model, scene);
        if (faceRight) model.transform.localScale = new UnityEngine.Vector3(-1f, 1f, 1f);
        var hero = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(heroPf, scene); hero.transform.SetParent(model.transform, false);
        foreach (var wn in new[] { "WingVfx_Front", "WingVfx_Back" }) { var wt = hero.transform.Find(wn); if (wt) wt.gameObject.SetActive(false); }
        var sa = hero.GetComponent<Spine.Unity.SkeletonAnimation>(); sa.Initialize(true);
        var skin = new Spine.Skin("c"); foreach (var n in new[] { "default", "clothes/skin_giap", "weapon/gun" }) { var sk = sa.Skeleton.Data.FindSkin(n); if (sk != null) skin.AddSkin(sk); }
        sa.Skeleton.SetSkin(skin); sa.Skeleton.SetSlotsToSetupPose();
        var te = sa.AnimationState.SetAnimation(0, anim, false); te.MixDuration = 0f; te.TrackTime = t0 + dts[ci]; te.TimeScale = 0f;
        sa.Update(0f); sa.LateUpdate();
        foreach (var bf in hero.GetComponentsInChildren<Spine.Unity.BoneFollower>(true)) { bf.Initialize(); bf.LateUpdate(); }
        var view = hero.GetComponentInChildren<HeroTower.Hero.HeroModelView>(true);
        var anchor = view != null && view.BowVfxAnchor != null ? view.BowVfxAnchor : hero.transform;
        var inst = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(L(Ps + "Gun/" + vfx + ".prefab"), anchor);
        inst.transform.localPosition = UnityEngine.Vector3.zero; inst.transform.localRotation = UnityEngine.Quaternion.identity; inst.transform.localScale = UnityEngine.Vector3.one * (vfx.Contains("Boss") ? 1.3f : 2.2f);
        inst.GetComponent<UnityEngine.ParticleSystem>().Simulate(dts[ci], true, true);
        if (ci == 1 || ci == 2)
        {
            var b = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(L(Ps + (vfx.Contains("Boss") ? "Chrono_Bullet_Final" : "Chrono_Bullet") + ".prefab"), anchor);
            UnityEditor.PrefabUtility.UnpackPrefabInstance(b, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
            foreach (var mb in b.GetComponents<UnityEngine.MonoBehaviour>()) UnityEngine.Object.DestroyImmediate(mb);
            b.transform.localPosition = new UnityEngine.Vector3(ci == 1 ? 0f : 1.5f, 0f, 0f); b.transform.localRotation = UnityEngine.Quaternion.identity; b.transform.localScale = UnityEngine.Vector3.one;
            foreach (var ps in b.GetComponentsInChildren<UnityEngine.ParticleSystem>()) ps.Simulate(0.05f, false, true);
        }
        Shot(row, ci, row == 1 ? bgDark : bgFloor, new UnityEngine.Vector3(faceRight ? 2f : -2f, 3.5f, -20f));
        UnityEngine.Object.DestroyImmediate(model);
    }
}
Muzzle(0, "anim_vk_moi/ban_sung1", 0.6f, "Gun_Muzzle_Chrono", false, new[] { 0f, 0.02f, 0.05f, 0.08f, 0.11f, 0.15f });
Muzzle(1, "anim_vk_moi/ban_sung1", 0.6f, "Gun_Muzzle_Chrono", true, new[] { 0f, 0.02f, 0.05f, 0.08f, 0.11f, 0.15f });
Muzzle(2, "anim_vk_moi/ban_sung3", 1.433f, "Gun_MuzzleBoss_Chrono", true, new[] { 0f, 0.05f, 0.1f, 0.17f, 0.25f, 0.33f });
var items = new (string pf, float scale, float t)[] { ("Gun/Gun_Hit_Chrono", 1f, 0.08f), ("Gun/Gun_Hit_Chrono", 1f, 0.26f), ("Gun/Gun_Hit_Chrono", 1f, 0.32f), ("Gun/Gun_HitBoss_Chrono", 1f, 0.45f), ("Chrono_Bullet", 1f, 0.1f), ("Chrono_Bullet_Final", 1f, 0.1f) };
for (int i = 0; i < items.Length; i++)
{
    var pf = L(Ps + items[i].pf + ".prefab");
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(pf, scene);
    UnityEditor.PrefabUtility.UnpackPrefabInstance(go, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
    foreach (var mb in go.GetComponents<UnityEngine.MonoBehaviour>()) UnityEngine.Object.DestroyImmediate(mb);
    go.transform.position = new UnityEngine.Vector3(100f, 3f, 0f); go.transform.localScale = pf.transform.localScale * items[i].scale;
    foreach (var ps in go.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) if (ps.transform.parent == null || ps.transform.parent == go.transform || ps.gameObject == go) { }
    var root = go.GetComponent<UnityEngine.ParticleSystem>();
    if (root) root.Simulate(items[i].t, true, true); else foreach (var ps in go.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) ps.Simulate(items[i].t, true, true);
    // Vạch quái chuẩn cao 6 * scale để so cỡ.
    var bar = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Quad); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(bar, scene);
    bar.transform.position = new UnityEngine.Vector3(100f - 4.2f, 3f, 1f); bar.transform.localScale = new UnityEngine.Vector3(0.15f, 6f * (items[i].pf.Contains("Bullet") ? 1f : items[i].scale) * (10f / (6f * 2.5f)) / (10f / (6f * 2.5f)), 1f);
    cam.orthographicSize = items[i].pf.Contains("Bullet") ? 2f : 5f * UnityEngine.Mathf.Max(1f, items[i].scale / 1.5f);
    Shot(3, i, bgDark, new UnityEngine.Vector3(100f, 3f, -20f));
    cam.orthographicSize = 5f;
    UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(bar);
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + "gun_test.png", sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return "ok";
