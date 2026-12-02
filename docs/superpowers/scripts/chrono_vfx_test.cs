// Ảnh test VFX Chrono: mỗi hàng 1 đòn, mỗi cột 1 thời điểm. Particle mô phỏng bằng Simulate, đạn nội suy nòng → mục tiêu.
var outDir = @"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\";
var log = new System.Text.StringBuilder();
const string PsDir = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
System.Func<string, UnityEngine.GameObject> P = n => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(PsDir + n + ".prefab");

// Vị trí vfxSlot so với model hero trong scene Main.
var slotLocal = new UnityEngine.Vector3(0f, 1.5f, 0f);
var pc = UnityEngine.Object.FindFirstObjectByType<HeroTower.Player.PlayerController>(UnityEngine.FindObjectsInactive.Include);
if (pc != null)
{
    var so = new UnityEditor.SerializedObject(pc);
    var slot = so.FindProperty("vfxSlot").objectReferenceValue as UnityEngine.Transform;
    var model = pc.GetComponentInChildren<HeroTower.Hero.HeroModelView>(true);
    if (slot != null && model != null) slotLocal = model.transform.InverseTransformPoint(slot.position);
    log.AppendLine("slotLocal=" + slotLocal + " modelScale=" + (model ? model.transform.lossyScale.ToString() : "-"));
}

var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 5.5f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.16f, 0.18f, 0.22f, 1f);
const int W = 300, H = 300;
var rt = new UnityEngine.RenderTexture(W, H, 24);
cam.targetTexture = rt;

// (tên, áo, vũ khí, anim, lật, [vfx: prefab, neo(tip/slot/target), bắt đầu], [đạn: lúc bắn, final], các thời điểm)
var rows = new System.Collections.Generic.List<(string name, string clothes, string weapon, string anim, bool flip, (string fx, string anchor, float t)[] fx, (float t, bool fin)[] shots, float[] times)>
{
    ("Sung A ban_sung1", "clothes/skin_giap", "weapon/gun", "anim_vk_moi/ban_sung1", false,
        new[] { ("eff_attack1", "tip", 0.6f), ("vet_no", "target", 0.88f) }, new[] { (0.6f, false) }, new[] { 0.55f, 0.62f, 0.7f, 0.8f, 0.92f, 1.0f }),
    ("Sung A lat trai", "clothes/skin_giap", "weapon/gun", "anim_vk_moi/ban_sung1", true,
        new[] { ("eff_attack1", "tip", 0.6f), ("vet_no", "target", 0.88f) }, new[] { (0.6f, false) }, new[] { 0.55f, 0.62f, 0.7f, 0.8f, 0.92f, 1.0f }),
    ("Sung B ban_sung2", "clothes/skin_giap", "weapon/gun", "anim_vk_moi/ban_sung2", false,
        new[] { ("eff_attack2", "tip", 0.4667f), ("eff_attack2", "tip", 0.6333f), ("vet_no", "target", 0.75f), ("vet_no", "target", 0.91f) }, new[] { (0.4667f, false), (0.6333f, false) }, new[] { 0.48f, 0.55f, 0.65f, 0.72f, 0.8f, 0.95f }),
    ("Sung Boss ban_sung3", "clothes/skin_giap", "weapon/gun", "anim_vk_moi/ban_sung3", false,
        new[] { ("eff_attack2", "tip", 1.1667f), ("eff_attack2", "tip", 1.3f), ("eff_ban_sung3_InGame", "tip", 1.4333f), ("vet_no", "target", 1.71f) }, new[] { (1.1667f, false), (1.3f, false), (1.4333f, true) }, new[] { 1.2f, 1.32f, 1.46f, 1.55f, 1.66f, 1.75f }),
    ("Kiem A sword_attacks_1", "clothes/skin_giap", "weapon/sword_kiem", "sword_attacks_1", false,
        new[] { ("eff_combo_sword_attacks", "slot", 0f) }, new (float, bool)[0], new[] { 0.15f, 0.4f, 0.6f, 0.95f, 1.15f, 1.35f }),
    ("Kiem sword_attacks_3", "clothes/skin_giap", "weapon/sword_kiem", "sword_attacks_3", false,
        new[] { ("eff_sword_attacks_3", "slot", 0f) }, new (float, bool)[0], new[] { 0.3f, 0.5f, 0.6f, 0.68f, 0.78f, 0.9f }),
    ("Bay (giap)", "clothes/skin_swing", "weapon/gun", "anim_vk_moi/fly", false,
        new (string, string, float)[0], new (float, bool)[0], new[] { 0.1f, 0.25f, 0.4f, 0.55f, 0.7f, 0.85f }),
};
var cols = 6;
var sheet = new UnityEngine.Texture2D(W * cols, H * rows.Count, UnityEngine.TextureFormat.RGBA32, false);
var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Character/Heroes/Hero_ChronoKnight.prefab");
var bulletPrefab = P("Chrono_Bullet"); var bulletFinalPrefab = P("Chrono_Bullet_Final");
for (int ri = 0; ri < rows.Count; ri++)
{
    var row = rows[ri];
    for (int ci = 0; ci < row.times.Length && ci < cols; ci++)
    {
        float t = row.times[ci];
        var modelGo = new UnityEngine.GameObject("Model");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(modelGo, scene);
        modelGo.transform.localScale = new UnityEngine.Vector3(row.flip ? -1f : 1f, 1f, 1f);
        var hero = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene);
        hero.transform.SetParent(modelGo.transform, false);
        var sa = hero.GetComponent<Spine.Unity.SkeletonAnimation>();
        sa.Initialize(true);
        var skin = new Spine.Skin("combo");
        foreach (var n in new[] { "default", row.clothes, row.weapon }) { var sk = sa.Skeleton.Data.FindSkin(n); if (sk != null) skin.AddSkin(sk); }
        sa.Skeleton.SetSkin(skin); sa.Skeleton.SetSlotsToSetupPose();
        var te = sa.AnimationState.SetAnimation(0, row.anim, false); te.MixDuration = 0f; te.TrackTime = t; te.TimeScale = 0f;
        sa.Update(0f); sa.LateUpdate();
        foreach (var bf in hero.GetComponentsInChildren<Spine.Unity.BoneFollower>(true)) { bf.Initialize(); bf.LateUpdate(); }
        var toggle = hero.GetComponent<HeroTower.Hero.SpineAnimationActiveObjects>();
        foreach (var wn in new[] { "WingVfx_Front", "WingVfx_Back" }) { var w = hero.transform.Find(wn); if (w) w.gameObject.SetActive(row.anim == "anim_vk_moi/fly"); }
        var tip = hero.transform.Find("GunMuzzle/Tip");
        var slot = new UnityEngine.GameObject("SlotVFX").transform; slot.SetParent(modelGo.transform, false); slot.localPosition = slotLocal;
        var target = new UnityEngine.GameObject("Target").transform; target.SetParent(modelGo.transform, false); target.localPosition = new UnityEngine.Vector3(-6f, 1.6f, 0f);
        // VFX
        foreach (var f in row.fx)
        {
            if (t < f.t) continue;
            var parent = f.anchor == "tip" ? tip : f.anchor == "slot" ? slot : null;
            UnityEngine.GameObject inst;
            if (parent != null) { inst = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(P(f.fx), parent); inst.transform.localPosition = UnityEngine.Vector3.zero; inst.transform.localRotation = UnityEngine.Quaternion.identity; if (f.anchor == "slot") inst.transform.localScale = new UnityEngine.Vector3(-1f, 1f, 1f); }
            else { inst = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(P(f.fx), scene); inst.transform.position = target.position; }
            var ps = inst.GetComponent<UnityEngine.ParticleSystem>();
            if (ps != null) ps.Simulate(t - f.t, true, true);
        }
        foreach (var wn in new[] { "WingVfx_Front", "WingVfx_Back" })
        {
            var w = hero.transform.Find(wn);
            if (w && w.gameObject.activeSelf) foreach (var ps in w.GetComponentsInChildren<UnityEngine.ParticleSystem>()) { ps.Simulate(t + 0.6f, false, true); if (ci == 0) log.AppendLine("  " + wn + "/" + ps.name + " pos=" + ps.transform.position + " count=" + ps.particleCount + " active=" + ps.gameObject.activeInHierarchy); }
        }
        // Đạn: bay từ nòng tới mục tiêu 18 đv/s.
        foreach (var s in row.shots)
        {
            if (t < s.t || tip == null) continue;
            var from = tip.position; var to = target.position;
            var k = (t - s.t) * 18f / UnityEngine.Mathf.Max(0.01f, UnityEngine.Vector3.Distance(from, to));
            if (k > 1f) continue;
            var b = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(s.fin ? bulletFinalPrefab : bulletPrefab, scene);
            b.transform.position = UnityEngine.Vector3.Lerp(from, to, k);
            var d = to - from; b.transform.rotation = UnityEngine.Quaternion.Euler(0, 0, UnityEngine.Mathf.Atan2(d.y, d.x) * UnityEngine.Mathf.Rad2Deg);
            foreach (var ps in b.GetComponentsInChildren<UnityEngine.ParticleSystem>()) ps.Simulate(0.05f, false, true);
        }
        var center = modelGo.transform.TransformPoint(new UnityEngine.Vector3(-1.8f, 3.4f, 0f));
        cam.transform.position = new UnityEngine.Vector3(center.x, center.y, -20f);
        cam.Render();
        UnityEngine.RenderTexture.active = rt;
        var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGBA32, false);
        tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0);
        var tsp = cam.WorldToScreenPoint(target.position);
        for (int dx = -6; dx <= 6; dx++) { tex.SetPixel((int)tsp.x + dx, (int)tsp.y, UnityEngine.Color.red); tex.SetPixel((int)tsp.x, (int)tsp.y + dx, UnityEngine.Color.red); }
        tex.Apply();
        sheet.SetPixels(ci * W, (rows.Count - 1 - ri) * H, W, H, tex.GetPixels());
        foreach (var go in scene.GetRootGameObjects()) if (go != camGo) UnityEngine.Object.DestroyImmediate(go);
    }
    log.AppendLine(ri + ": " + row.name + " @ " + string.Join(", ", row.times));
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + "chrono_vfx_test.png", sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
System.IO.File.WriteAllText(outDir + "chrono_vfx_test.txt", log.ToString());
return "ok";
