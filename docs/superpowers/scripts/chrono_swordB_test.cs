// Render đòn B kiếm (attackB step 0 = sword_attacks_2_3, step 1 = sword_attacks_3): hàng hero gốc / Chrono / Chrono lật. Dùng đúng offset/scale/delay trong WeaponDataSO.
var outDir = @"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\9ba340b5-37b6-45c4-b227-2f9986f21c40\scratchpad\";
var outName = "swordB_test";
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 6.5f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.16f, 0.18f, 0.22f, 1f);
const int W = 220;
var rt = new UnityEngine.RenderTexture(W, W, 24);
cam.targetTexture = rt;
var rows = new System.Collections.Generic.List<(string, string, string, string, bool)>
{
    ("Assets/_Game/Prefabs/Character/Heroes/Hero_Default.prefab", "clothes/original", "Assets/_Game/Data/Configs/Hero/Hero_Default/Weapon_Data/Weapon_Sword_1.asset", "weapon/sword_1", false),
    ("Assets/_Game/Prefabs/Character/Heroes/Hero_ChronoKnight.prefab", "clothes/skin_giap", "Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_Chrono.asset", "weapon/sword_kiem", false),
    ("Assets/_Game/Prefabs/Character/Heroes/Hero_ChronoKnight.prefab", "clothes/skin_giap", "Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_Chrono.asset", "weapon/sword_kiem", true),
};
var shots = new (int step, float t)[] { (0, 0.1f), (0, 0.14f), (0, 0.17f), (0, 0.2f), (1, 0.1f), (1, 0.3f), (1, 0.35f), (1, 0.38f), (1, 0.42f), (1, 0.5f), (1, 0.6f), (1, 0.75f) };
var sheet = new UnityEngine.Texture2D(W * shots.Length, W * rows.Count, UnityEngine.TextureFormat.RGBA32, false);
for (int ri = 0; ri < rows.Count; ri++)
{
    var (prefabPath, clothes, weaponPath, weaponSkin, flip) = rows[ri];
    var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(weaponPath);
    for (int ci = 0; ci < shots.Length; ci++)
    {
        var sh = shots[ci];
        var step = w.attackB.steps[sh.step];
        var model = new UnityEngine.GameObject("Model");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(model, scene); if (flip) model.transform.localScale = new UnityEngine.Vector3(-1f, 1f, 1f);
        var hero = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(prefabPath), scene);
        hero.transform.SetParent(model.transform, false); foreach (var wn in new[] { "WingVfx_Front", "WingVfx_Back" }) { var wt = hero.transform.Find(wn); if (wt) wt.gameObject.SetActive(false); }
        var sa = hero.GetComponent<Spine.Unity.SkeletonAnimation>();
        sa.Initialize(true);
        var skin = new Spine.Skin("combo");
        foreach (var n in new[] { "default", clothes, weaponSkin }) { var sk = sa.Skeleton.Data.FindSkin(n); if (sk != null) skin.AddSkin(sk); }
        sa.Skeleton.SetSkin(skin); sa.Skeleton.SetSlotsToSetupPose();
        var te = sa.AnimationState.SetAnimation(0, step.animationName, false); te.MixDuration = 0f; te.TrackTime = sh.t; te.TimeScale = 0f;
        sa.Update(0f); sa.LateUpdate();
        foreach (var e in step.vfxEvents)
        {
            if (e.vfxPrefab == null || sh.t < e.delay) continue;
            var inst = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(e.vfxPrefab, model.transform);
            inst.transform.localPosition = e.offset; inst.transform.localEulerAngles = e.localRotation; inst.transform.localScale = e.localScale;
            var ps = inst.GetComponent<UnityEngine.ParticleSystem>();
            if (ps != null) ps.Simulate(sh.t - e.delay, true, true);
        }
        cam.transform.position = new UnityEngine.Vector3(flip ? 2.5f : -2.5f, 3.5f, -20f);
        cam.Render();
        UnityEngine.RenderTexture.active = rt;
        var tex = new UnityEngine.Texture2D(W, W, UnityEngine.TextureFormat.RGBA32, false);
        tex.ReadPixels(new UnityEngine.Rect(0, 0, W, W), 0, 0); tex.Apply();
        sheet.SetPixels(ci * W, (rows.Count - 1 - ri) * W, W, W, tex.GetPixels());
        UnityEngine.Object.DestroyImmediate(model);
    }
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + outName + ".png", sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return "ok";
