// So sánh VFX đấm: hàng 1 hero gốc (VFX cam), hàng 2 Shadow Prince (VFX tím). Dùng đúng offset/scale/delay trong WeaponDataSO.
var outDir = @"C:/Users/VoTuan/AppData/Local/Temp/claude/s/869922709609/scratchpad/";
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 3.6f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.16f, 0.18f, 0.22f, 1f);
const int W = 300;
var rt = new UnityEngine.RenderTexture(W, W, 24);
cam.targetTexture = rt;
var rows = new[] {
    ("Assets/_Game/Prefabs/Character/Heroes/Hero_Defalt/Hero_Default.prefab", "clothes/original", "Assets/_Game/Data/Configs/Hero/Hero_Default/Weapon_Data/Weapon_Unarmed.asset"),
    ("Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Hero_ShadowPrince.prefab", "clothes/co_ao_choang", "Assets/_Game/Data/Configs/Hero/ShadowPrince/Weapon_Unarmed_Shadow.asset"),
};
// (biến thể, chỉ số step, thời điểm tính từ đầu step)
var shots = new (int seq, int step, float t)[] { (0, 0, 0.2f), (0, 0, 0.3f), (0, 2, 0.35f), (0, 2, 0.45f), (1, 2, 0.15f), (1, 2, 0.25f), (1, 2, 0.35f) };
var sheet = new UnityEngine.Texture2D(W * shots.Length, W * rows.Length, UnityEngine.TextureFormat.RGBA32, false);
for (int ri = 0; ri < rows.Length; ri++)
{
    var (prefabPath, clothes, weaponPath) = rows[ri];
    var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(weaponPath);
    for (int ci = 0; ci < shots.Length; ci++)
    {
        var sh = shots[ci];
        var seq = sh.seq == 0 ? w.attackA : w.attackB;
        var step = seq.steps[sh.step];
        var model = new UnityEngine.GameObject("Model");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(model, scene);
        var hero = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(prefabPath), scene);
        hero.transform.SetParent(model.transform, false);
        var sa = hero.GetComponent<Spine.Unity.SkeletonAnimation>();
        sa.Initialize(true);
        var skin = new Spine.Skin("combo");
        foreach (var n in new[] { "default", clothes, "weapon/unarmed", "weapon/tay_khong" }) { var sk = sa.Skeleton.Data.FindSkin(n); if (sk != null) skin.AddSkin(sk); }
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
        cam.transform.position = new UnityEngine.Vector3(-1.2f, 2.8f, -20f);
        cam.Render();
        UnityEngine.RenderTexture.active = rt;
        var tex = new UnityEngine.Texture2D(W, W, UnityEngine.TextureFormat.RGBA32, false);
        tex.ReadPixels(new UnityEngine.Rect(0, 0, W, W), 0, 0); tex.Apply();
        sheet.SetPixels(ci * W, (rows.Length - 1 - ri) * W, W, W, tex.GetPixels());
        UnityEngine.Object.DestroyImmediate(model);
    }
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + "shadow_unarmed_test.png", sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
System.IO.File.WriteAllText(outDir + "shadow_unarmed_test.txt", "ok");
return "ok";
