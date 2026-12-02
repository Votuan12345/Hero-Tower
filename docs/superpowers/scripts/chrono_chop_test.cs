// So sánh VFX chém bổ sword_attacks_1: từng cặp hàng hero gốc / Chrono cho Kiếm 1–3. Dùng đúng offset/scale/delay trong WeaponDataSO.
var outDir = @"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\";
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 3.8f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.16f, 0.18f, 0.22f, 1f);
const int W = 300;
var rt = new UnityEngine.RenderTexture(W, W, 24);
cam.targetTexture = rt;
var rows = new System.Collections.Generic.List<(string, string, string, string)>();
for (int k = 1; k <= 3; k++)
{
    rows.Add(("Assets/_Game/Prefabs/Character/Heroes/Hero_Default.prefab", "clothes/original", "Assets/_Game/Data/Configs/Hero/Hero_Default/Weapon_Data/Weapon_Sword_" + k + ".asset", "weapon/sword_" + k));
    rows.Add(("Assets/_Game/Prefabs/Character/Heroes/Hero_ChronoKnight.prefab", "clothes/skin_giap", "Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_" + k + "_Chrono.asset", "weapon/sword_kiem"));
}
var shots = new (int seq, int step, float t)[] { (0, 0, 0.35f), (0, 0, 0.7f), (0, 0, 0.97f), (0, 0, 1.05f), (0, 0, 1.15f), (0, 0, 1.3f) };
var sheet = new UnityEngine.Texture2D(W * shots.Length, W * rows.Count, UnityEngine.TextureFormat.RGBA32, false);
for (int ri = 0; ri < rows.Count; ri++)
{
    var (prefabPath, clothes, weaponPath, weaponSkin) = rows[ri];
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
        cam.transform.position = new UnityEngine.Vector3(-1.4f, 2.6f, -20f);
        cam.Render();
        UnityEngine.RenderTexture.active = rt;
        var tex = new UnityEngine.Texture2D(W, W, UnityEngine.TextureFormat.RGBA32, false);
        tex.ReadPixels(new UnityEngine.Rect(0, 0, W, W), 0, 0); tex.Apply();
        sheet.SetPixels(ci * W, (rows.Count - 1 - ri) * W, W, W, tex.GetPixels());
        UnityEngine.Object.DestroyImmediate(model);
    }
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + "chrono_chop_test.png", sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
System.IO.File.WriteAllText(outDir + "chrono_chop_test.txt", "ok");
return "ok";
