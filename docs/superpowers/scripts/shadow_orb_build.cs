// Shadow Prince — đòn cầu (Sách B / Chest / Boss bước 1). Thay placeholder ETFX "ánh sáng đen" (Shadow_Orb / Shadow_OrbBoom).
// Texture: chạy docs/superpowers/scripts/shadow_orb_textures.py trước (tách alpha 2 flipbook art vfx_book_tu_luc1 / vfx_book_tu_luc_no1).
// Dựng 3 prefab trong ShadowPrince/Vfx/:
//   Shadow_BookCharge : xoáy tụ lực bám cuốn sách (BowVfxAnchor → bone vfx_book1) + chớp loé lúc phóng.
//   Shadow_OrbBolt    : cầu tím kéo đuôi (khung 0–1 flipbook nổ), xoay theo hướng bay, tia sáng rơi phía sau.
//   Shadow_OrbBurstArt: hit = khung 2–11 flipbook nổ của art (vòm tím), to, có lớp nền tím đậm cho dễ đọc trên map sáng.
// Rồi: đổi bone của BowVfxAnchor trên Hero_ShadowPrince → vfx_book1 (Shadow không dùng attachToBowAnchor ở đòn nào khác),
// và gán vào mọi step của Weapon_Book_Shadow đang dùng Shadow_Orb (vfxEvents, worldTargetVfxEvents, hitVfxPrefab).
// Chạy lại an toàn (giữ GUID prefab). Mốc: cầu bay @releaseT, bay travel → hit = releaseT + travel (giữ data hiện có).
var log = new System.Text.StringBuilder();
var texDir = "Assets/_Game/Texture/VFX/Hero/ShadowPrince/";
var matDir = "Assets/_Game/Materials/Particle/ShadowPrince/";
var vfxDir = "Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Vfx/";
var heroPath = "Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Hero_ShadowPrince.prefab";
var weaponPath = "Assets/_Game/Data/Configs/Hero/ShadowPrince/Weapon_Book_Shadow.asset";
var shader = UnityEngine.Shader.Find("HeroTower/VFX/Particle Blend");
const float chargeDelay = 0.05f;   // tính từ đầu step attack2.1
const float orbTargetY = 3.2f;     // worldOffset.y đích cầu (từ node quái) ≈ chiều cao hit GetAttackTargetPosition
const float burstAspect = 1.168f;  // ô nguồn flipbook nổ 411×352
const float chargeAspect = 0.967f; // ô nguồn flipbook tụ lực 356×368
UnityEditor.AssetDatabase.Refresh();

foreach (var n in new[] { "shadow_book_charge_4x4", "shadow_orb_burst_4x4" })
{
    var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(texDir + n + ".png");
    imp.textureType = UnityEditor.TextureImporterType.Default;
    imp.alphaIsTransparency = true; imp.wrapMode = UnityEngine.TextureWrapMode.Clamp; imp.mipmapEnabled = false; imp.maxTextureSize = 1024;
    foreach (var plat in new[] { "Android", "iPhone" })
    {
        var ps = imp.GetPlatformTextureSettings(plat);
        ps.overridden = true; ps.maxTextureSize = 1024; ps.format = UnityEditor.TextureImporterFormat.ASTC_6x6;
        imp.SetPlatformTextureSettings(ps);
    }
    imp.SaveAndReimport();
}
System.Func<string, string, UnityEngine.Material> mat = (matName, texName) =>
{
    var path = matDir + matName + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (m == null) { m = new UnityEngine.Material(shader); UnityEditor.AssetDatabase.CreateAsset(m, path); }
    m.shader = shader;
    m.SetTexture("_MainTex", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texDir + texName + ".png"));
    m.SetFloat("_Emission", 1f); m.SetFloat("_Opacity", 1f);
    m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 10f); m.SetFloat("_SrcBlendAlpha", 1f); m.SetFloat("_DstBlendAlpha", 10f);
    m.SetFloat("_ZWrite", 0f); m.renderQueue = 3000;
    UnityEditor.EditorUtility.SetDirty(m);
    return m;
};
var mCharge = mat("M_shadow_book_charge", "shadow_book_charge_4x4");
var mBurst = mat("M_shadow_orb_burst", "shadow_orb_burst_4x4");
var mSparkle = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/_Game/Materials/Particle/Pet/M_Frost_Sparkle.mat");
UnityEditor.AssetDatabase.SaveAssets();

System.Func<float, float, UnityEngine.ParticleSystem.MinMaxCurve> R = (a, b) => new UnityEngine.ParticleSystem.MinMaxCurve(a, b);
System.Func<UnityEngine.Color, float, float, UnityEngine.ParticleSystem.MinMaxGradient> fade = (c, fadeIn, holdUntil) =>
{
    var g = new UnityEngine.Gradient();
    g.SetKeys(new[] { new UnityEngine.GradientColorKey(c, 0f), new UnityEngine.GradientColorKey(c, 1f) },
        new[] { new UnityEngine.GradientAlphaKey(fadeIn > 0f ? 0f : 1f, 0f), new UnityEngine.GradientAlphaKey(1f, UnityEngine.Mathf.Max(fadeIn, 0.01f)), new UnityEngine.GradientAlphaKey(1f, holdUntil), new UnityEngine.GradientAlphaKey(0f, 1f) });
    return new UnityEngine.ParticleSystem.MinMaxGradient(g);
};
var white = UnityEngine.Color.white;
var backing = new UnityEngine.Color(0.28f, 0.06f, 0.43f, 0.55f); // lớp nền tím đậm sau texture sáng → có viền trên map be
var magenta = new UnityEngine.Color(1f, 0.55f, 1f, 1f);

// Một particle flipbook 4×4 (12 khung dùng), sống `life`, chạy khung first→last; local, renderer theo transform (Local) để xoay được.
System.Func<UnityEngine.Transform, string, UnityEngine.Material, int, float, float, float, int, int, UnityEngine.ParticleSystem> flip =
    (parent, name, m, order, delay, life, height, first, last) =>
{
    var go = new UnityEngine.GameObject(name);
    go.transform.SetParent(parent, false);
    var ps = go.AddComponent<UnityEngine.ParticleSystem>();
    var main = ps.main;
    main.loop = false; main.playOnAwake = true; main.duration = UnityEngine.Mathf.Max(0.05f, life);
    main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.Local;
    main.startDelay = delay; main.startLifetime = life; main.startSpeed = 0f; main.maxParticles = 4;
    main.startSize3D = true; main.startSizeX = height; main.startSizeY = height; main.startSizeZ = 1f;
    var e = ps.emission; e.enabled = true; e.rateOverTime = 0f; e.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)1) });
    var s = ps.shape; s.enabled = false;
    var t = ps.textureSheetAnimation; t.enabled = true; t.numTilesX = 4; t.numTilesY = 4;
    t.animation = UnityEngine.ParticleSystemAnimationType.WholeSheet;
    t.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.Linear(0f, first / 16f, 1f, (last + 0.999f) / 16f));
    t.startFrame = new UnityEngine.ParticleSystem.MinMaxCurve(0f); t.cycleCount = 1;
    var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.sharedMaterial = m; r.renderMode = UnityEngine.ParticleSystemRenderMode.Billboard;
    r.alignment = UnityEngine.ParticleSystemRenderSpace.Local;
    r.sortingLayerName = "VFX"; r.sortingOrder = order; r.maxParticleSize = 10f;
    return ps;
};
System.Action<UnityEngine.ParticleSystem, float, float> sizeWH = (ps, w, h) => { var m = ps.main; m.startSizeX = w; m.startSizeY = h; };
System.Action<UnityEngine.ParticleSystem, UnityEngine.ParticleSystem.MinMaxGradient> colorOL = (ps, g) => { var c = ps.colorOverLifetime; c.enabled = true; c.color = g; };
System.Action<UnityEngine.ParticleSystem, UnityEngine.AnimationCurve> sizeOL = (ps, curve) => { var s = ps.sizeOverLifetime; s.enabled = true; s.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, curve); };
// Lớp nền: bản sao tô tím đậm, to hơn 6%, vẽ ngay dưới.
System.Func<UnityEngine.ParticleSystem, UnityEngine.ParticleSystem> addBacking = src =>
{
    var copy = UnityEngine.Object.Instantiate(src.gameObject, src.transform.parent);
    copy.name = src.name + "_Backing";
    copy.transform.SetSiblingIndex(src.transform.GetSiblingIndex());
    var ps = copy.GetComponent<UnityEngine.ParticleSystem>();
    var m = ps.main; m.startColor = backing; m.startSizeXMultiplier *= 1.06f; m.startSizeYMultiplier *= 1.06f;
    copy.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingOrder = src.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingOrder - 1;
    return ps;
};
System.Action<string, System.Action<UnityEngine.Transform>> build = (path, fill) =>
{
    var guidBefore = UnityEditor.AssetDatabase.AssetPathToGUID(path);
    var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
    var root = new UnityEngine.GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
    fill(root.transform);
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
    log.AppendLine("built " + path + " guid " + guidBefore + " -> " + UnityEditor.AssetDatabase.AssetPathToGUID(path));
};

// Đọc mốc phóng / bay từ data hiện có (step đầu attackB).
var weapon = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(weaponPath);
var orbOld = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(vfxDir + "Shadow_Orb.prefab");
float releaseT = 0.45f, travel = 0.35f;
foreach (var ev in weapon.attackB.steps[0].worldTargetVfxEvents)
    if (ev.vfxPrefab == orbOld || (ev.vfxPrefab != null && ev.vfxPrefab.name == "Shadow_OrbBolt")) { releaseT = ev.delay; travel = ev.travelDuration; }
log.AppendLine($"releaseT {releaseT} travel {travel}");

// ===== 1. Tụ lực ở sách + loé lúc phóng (vfxEvent, gắn BowVfxAnchor) =====
build(vfxDir + "Shadow_BookCharge.prefab", root =>
{
    float chargeLife = releaseT - chargeDelay + 0.05f;
    var swirl = flip(root, "ChargeSwirl", mCharge, 61, 0f, chargeLife, 3.4f, 0, 11);
    sizeWH(swirl, 3.4f * chargeAspect, 3.4f);
    sizeOL(swirl, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0f, 0.6f), new UnityEngine.Keyframe(0.3f, 1f), new UnityEngine.Keyframe(1f, 0.85f)));
    colorOL(swirl, fade(white, 0.1f, 0.85f));
    var swirlBack = addBacking(swirl);

    var flash = flip(root, "ReleaseFlash", mBurst, 63, releaseT - chargeDelay - 0.02f, 0.16f, 2.4f, 3, 3);
    sizeWH(flash, 2.4f * burstAspect, 2.4f);
    sizeOL(flash, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0f, 0.5f, 0f, 6f), new UnityEngine.Keyframe(0.4f, 1.1f), new UnityEngine.Keyframe(1f, 1.25f)));
    colorOL(flash, fade(white, 0f, 0.3f));

    var motes = flip(root, "ChargeMotes", mSparkle, 62, 0.05f, 0.35f, 0.3f, 0, 0);
    var mm = motes.main; mm.loop = false; mm.duration = chargeLife - 0.1f; mm.startLifetime = R(0.25f, 0.4f); mm.startSize3D = false; mm.startSize = R(0.18f, 0.35f);
    mm.startColor = magenta; mm.maxParticles = 30; mm.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.Local;
    var me = motes.emission; me.SetBursts(new UnityEngine.ParticleSystem.Burst[0]); me.rateOverTime = 40f;
    var ms = motes.shape; ms.enabled = true; ms.shapeType = UnityEngine.ParticleSystemShapeType.Circle; ms.radius = 1.4f; ms.radiusThickness = 0.15f; ms.rotation = UnityEngine.Vector3.zero;
    mm.startSpeed = R(-3.5f, -2.5f); // âm = hút vào tâm
    var mts = motes.textureSheetAnimation; mts.numTilesX = 2; mts.numTilesY = 2; mts.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f); mts.startFrame = R(0f, 3.999f);
    motes.GetComponent<UnityEngine.ParticleSystemRenderer>().alignment = UnityEngine.ParticleSystemRenderSpace.View;
    colorOL(motes, fade(white, 0.2f, 0.7f));
});

// ===== 2. Cầu bay =====
build(vfxDir + "Shadow_OrbBolt.prefab", root =>
{
    var core = flip(root, "OrbCore", mBurst, 61, 0f, travel + 0.05f, 2.6f, 0, 1);
    sizeWH(core, 2.6f * burstAspect, 2.6f);
    core.transform.localPosition = new UnityEngine.Vector3(-0.45f, 0f, 0f); // tâm cầu nằm lệch phải trong ô → kéo về gốc
    colorOL(core, fade(white, 0f, 1f));
    addBacking(core);

    var trail = flip(root, "TrailSparks", mSparkle, 60, 0f, 0.3f, 0.3f, 0, 0);
    var tm = trail.main; tm.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World; tm.duration = travel; tm.maxParticles = 40;
    tm.startSize3D = false; tm.startSize = R(0.15f, 0.4f); tm.startLifetime = R(0.2f, 0.35f); tm.startColor = magenta;
    var te = trail.emission; te.SetBursts(new UnityEngine.ParticleSystem.Burst[0]); te.rateOverDistance = 9f;
    var ts = trail.shape; ts.enabled = true; ts.shapeType = UnityEngine.ParticleSystemShapeType.Circle; ts.radius = 0.35f; ts.rotation = UnityEngine.Vector3.zero;
    var tts = trail.textureSheetAnimation; tts.numTilesX = 2; tts.numTilesY = 2; tts.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f); tts.startFrame = R(0f, 3.999f);
    trail.GetComponent<UnityEngine.ParticleSystemRenderer>().alignment = UnityEngine.ParticleSystemRenderSpace.View;
    sizeOL(trail, UnityEngine.AnimationCurve.Linear(0f, 1f, 1f, 0f));
    colorOL(trail, fade(white, 0f, 0.5f));
});

// ===== 3. Hit: vòm nổ của art =====
build(vfxDir + "Shadow_OrbBurstArt.prefab", root =>
{
    var burst = flip(root, "Burst", mBurst, 61, 0f, 0.8f, 5f, 2, 11);
    sizeWH(burst, 5f * burstAspect, 5f);
    var tsa = burst.textureSheetAnimation; // nhanh đầu (chớp + vòm), chậm cuối (tan)
    float s1 = (7f / 16f - 2f / 16f) / 0.35f, s2 = (11.999f / 16f - 7f / 16f) / 0.65f; // 2 đoạn thẳng: khung 2→7 trong 35% đầu
    tsa.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(
        new UnityEngine.Keyframe(0f, 2f / 16f, 0f, s1), new UnityEngine.Keyframe(0.35f, 7f / 16f, s1, s2), new UnityEngine.Keyframe(1f, 11.999f / 16f, s2, 0f)));
    sizeOL(burst, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0f, 0.75f, 0f, 3f), new UnityEngine.Keyframe(0.25f, 1f), new UnityEngine.Keyframe(1f, 1.05f)));
    colorOL(burst, fade(white, 0f, 0.8f));
    burst.transform.localPosition = new UnityEngine.Vector3(0f, 0.3f, 0f);
    addBacking(burst);
    // Gốc prefab phải là particle dài nhất để Stop Action Disable tắt cả cụm khi xong (EnemyEntity dùng lại instance bằng SetActive).
    var rootPs = root.gameObject.AddComponent<UnityEngine.ParticleSystem>();
    var rm = rootPs.main; rm.loop = false; rm.duration = 0.85f; rm.startLifetime = 0.85f; rm.playOnAwake = true; rm.maxParticles = 1;
    rm.stopAction = UnityEngine.ParticleSystemStopAction.Disable;
    var re = rootPs.emission; re.enabled = false;
    var rs = rootPs.shape; rs.enabled = false;
    root.GetComponent<UnityEngine.ParticleSystemRenderer>().enabled = false;
});
UnityEditor.AssetDatabase.SaveAssets();

// ===== 4. BowVfxAnchor của Shadow → bone cuốn sách =====
{
    var contents = UnityEditor.PrefabUtility.LoadPrefabContents(heroPath);
    foreach (var bf in contents.GetComponentsInChildren<Spine.Unity.BoneFollower>(true))
        if (bf.name == "BowVfxAnchor") { log.AppendLine("BowVfxAnchor bone " + bf.boneName + " -> vfx_book1"); bf.boneName = "vfx_book1"; bf.followBoneRotation = false; }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(contents, heroPath);
    UnityEditor.PrefabUtility.UnloadPrefabContents(contents);
}

// ===== 5. Gán data =====
var charge = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(vfxDir + "Shadow_BookCharge.prefab");
var bolt = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(vfxDir + "Shadow_OrbBolt.prefab");
var hitArt = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(vfxDir + "Shadow_OrbBurstArt.prefab");
var boomOld = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(vfxDir + "Shadow_OrbBoom.prefab");
UnityEditor.Undo.RecordObject(weapon, "Shadow orb VFX");
var seqs = new (string, HeroTower.Entities.WeaponAttackSequence)[] { ("A", weapon.attackA), ("B", weapon.attackB), ("C", weapon.attackC), ("Chest", weapon.attackChest), ("Trap", weapon.attackTrap) };
foreach (var (name, seq) in seqs)
{
    if (seq?.steps == null) continue;
    for (int i = 0; i < seq.steps.Count; i++)
    {
        var step = seq.steps[i];
        HeroTower.Entities.WeaponAttackWorldVFXEvent orbEv = null;
        foreach (var ev in step.worldTargetVfxEvents)
            if (ev.vfxPrefab == orbOld || ev.vfxPrefab == bolt) orbEv = ev;
        if (orbEv == null) continue;
        orbEv.vfxPrefab = bolt;
        orbEv.travelFromCaster = true; orbEv.travelFromBowAnchor = true; orbEv.alignToTravel = true;
        orbEv.worldOffset = new UnityEngine.Vector3(0f, orbTargetY, 0f);
        orbEv.localRotation = UnityEngine.Vector3.zero; orbEv.localScale = UnityEngine.Vector3.one;
        orbEv.autoDestroyAfter = orbEv.travelDuration; // cầu biến mất đúng lúc chạm, vòm nổ thay chỗ
        step.vfxEvents.RemoveAll(v => v.vfxPrefab == charge);
        step.vfxEvents.Add(new HeroTower.Entities.WeaponAttackVFXEvent
        {
            vfxPrefab = charge, delay = chargeDelay, offset = UnityEngine.Vector3.zero, localScale = UnityEngine.Vector3.one,
            attachToBowAnchor = true, autoDisableAfter = orbEv.delay + 0.3f - chargeDelay
        });
        foreach (var hit in step.hitEvents)
            if (hit.hitVfxPrefab == boomOld || hit.hitVfxPrefab == hitArt || hit.hitVfxPrefab == null) hit.hitVfxPrefab = hitArt;
        log.AppendLine($"{name}[{i}] {step.animationName}: orb @{orbEv.delay} travel {orbEv.travelDuration}, hits {string.Join(",", step.hitEvents.ConvertAll(h => h.delay.ToString("0.00")))}");
    }
}
UnityEditor.EditorUtility.SetDirty(weapon);
UnityEditor.AssetDatabase.SaveAssetIfDirty(weapon);
System.IO.File.WriteAllText(@"C:/Users/VoTuan/AppData/Local/Temp/claude/s/375208197309/scratchpad/shadow_orb_build.txt", log.ToString());
return log.ToString();
