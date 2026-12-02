// Chop3: chém bổ Chrono theo kỹ thuật video tham khảo + khung hero gốc (user chốt 2026-12-02).
// Slash: copy "Sword Slash A -DarkBlue Variant" (mesh + shader dissolve), giữ vết chém/trail/sparks; nóng trắng-cyan → nguội cobalt.
//        Bỏ GroundCrack (đất) + Flash2 (chói); Derbis → mảnh lục giác; Smoke → bụi xám xanh lạnh.
// Ground: hàng gai điện nằm nghiêng dọc mặt đất theo hướng chém + vạch sáng chân (rất ngắn) + vòng đồng hồ mờ + bụi lạnh + mảnh lục giác.
// Data: Shafts (hero gốc, giữ nguyên) 0.3/0.65, Slash 0.95, Ground 0.95. Idempotent.
var log = new System.Text.StringBuilder();
const string PsDir = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
const string Out = PsDir + "Sword/";
const string MatDir = Out + "Materials/";
System.Func<string, UnityEngine.Material> M = n => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(MatDir + "M_" + n + ".mat");
var mSpark = M("chrono_spark_2x2"); var mRing = M("chrono_chop_ring"); var mBurst = M("chrono_chop_burst");
var addGlow = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(PsDir + "Materials/Soft_Glow_Add.mat");
var smokeMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Hovl Studio/HSFiles/Materials/Smoke24bcg.mat");
var defW = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/Hero_Default/Weapon_Data/Weapon_Sword_1.asset");
var defStep = defW.attackA.steps.Find(s => s.animationName == "sword_attacks_1");

System.Func<(UnityEngine.Color c, float t)[], (float a, float t)[], UnityEngine.Gradient> grad = (cs, aas) =>
{
    var g = new UnityEngine.Gradient();
    g.SetKeys(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(cs, k => new UnityEngine.GradientColorKey(k.c, k.t))),
              System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(aas, k => new UnityEngine.GradientAlphaKey(k.a, k.t))));
    return g;
};
System.Func<string, UnityEngine.Color> hex = h => { UnityEngine.ColorUtility.TryParseHtmlString(h, out var c); return c; };
System.Func<float[], float[], UnityEngine.ParticleSystem.MinMaxCurve> curve = (ts, vs) =>
{
    var c = new UnityEngine.AnimationCurve(); for (int i = 0; i < ts.Length; i++) c.AddKey(ts[i], vs[i]);
    return new UnityEngine.ParticleSystem.MinMaxCurve(1f, c);
};
System.Action<UnityEngine.ParticleSystem, float> tile2x2 = (ps, tile) =>
{
    var ts = ps.textureSheetAnimation; ts.enabled = true; ts.mode = UnityEngine.ParticleSystemAnimationMode.Grid; ts.numTilesX = 2; ts.numTilesY = 2;
    ts.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve((tile + 0.5f) / 4f);
};

// ---------- 1) Slash ----------
var slashPath = Out + "Chop3_Slash_Chrono.prefab";
{
    var src = defStep.vfxEvents.Find(e => e.vfxPrefab != null && e.vfxPrefab.name.StartsWith("Sword Slash A")).vfxPrefab;
    var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
    var inst = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(src, scene);
    UnityEditor.PrefabUtility.UnpackPrefabInstance(inst, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
    inst.name = "Chop3_Slash_Chrono";
    foreach (var n in new[] { "GroundCrack", "Flash2" }) { var t = inst.transform.Find(n); if (t) UnityEngine.Object.DestroyImmediate(t.gameObject); }
    var main = inst.GetComponent<UnityEngine.ParticleSystem>();
    { var m = main.main; m.startColor = hex("#C8F8FF");
      var col = main.colorOverLifetime; col.enabled = true;
      col.color = grad(new[] { (hex("#FFFFFF"), 0f), (hex("#FFFFFF"), 0.16f), (hex("#3D7BFF"), 0.42f), (hex("#14307E"), 1f) }, new[] { (1f, 0f), (1f, 0.6f), (0f, 1f) }); }
    System.Action<string, string, string> tint = (n, start, end) =>
    {
        var t = inst.transform.Find(n); if (!t) return;
        var ps = t.GetComponent<UnityEngine.ParticleSystem>(); var m = ps.main; m.startColor = hex(start);
        if (end != null) { var col = ps.colorOverLifetime; var old = col.color.gradient; col.enabled = true;
            col.color = grad(new[] { (hex("#FFFFFF"), 0f), (hex(end), 1f) }, old != null ? System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(old.alphaKeys, k => (k.alpha, k.time))) : new[] { (1f, 0f), (0f, 1f) }); }
    };
    tint("Trail", "#BFF6FF", "#1E4FD0");
    tint("Sparks", "#5FE8FF", null);
    tint("SparksCore", "#7FEFFF", "#1C8FE0");
    tint("Flash1", "#4FD8FF", null);
    tint("Flash3", "#4FD8FF", null);
    tint("Glow", "#003A6A", null);
    tint("Fire", "#3D7BFF", null);
    var der = inst.transform.Find("Derbis");
    if (der)
    {
        var ps = der.GetComponent<UnityEngine.ParticleSystem>(); var m = ps.main; m.startColor = hex("#FFFFFF");
        m.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.25f, 0.45f);
        der.GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial = mSpark; tile2x2(ps, 3f);
        var col = ps.colorOverLifetime; col.enabled = true; col.color = grad(new[] { (hex("#FFFFFF"), 0f), (hex("#FFFFFF"), 1f) }, new[] { (1f, 0f), (1f, 0.7f), (0f, 1f) });
    }
    var smoke = inst.transform.Find("Smoke");
    if (smoke)
    {
        var ps = smoke.GetComponent<UnityEngine.ParticleSystem>(); var col = ps.colorOverLifetime; var a = col.color.gradient.alphaKeys;
        col.color = grad(new[] { (hex("#B4C6DA"), 0f), (hex("#7D8CA3"), 1f) }, System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(a, k => (k.alpha * 0.8f, k.time))));
    }
    foreach (var r in inst.GetComponentsInChildren<UnityEngine.ParticleSystemRenderer>(true)) r.maxParticleSize = 5f;
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(inst, slashPath);
    UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
}
var slashPf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(slashPath);

// ---------- 2) Ground ----------
System.Func<UnityEngine.Transform, string, UnityEngine.Material, int, UnityEngine.ParticleSystem> addPs = (parent, name, m, order) =>
{
    var go = new UnityEngine.GameObject(name); go.transform.SetParent(parent, false);
    var ps = go.AddComponent<UnityEngine.ParticleSystem>();
    ps.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    var mm = ps.main; mm.loop = false; mm.playOnAwake = true; mm.startSpeed = 0; mm.duration = 1f;
    mm.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.Local; mm.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    var em = ps.emission; em.rateOverTime = 0;
    var sh = ps.shape; sh.enabled = false;
    var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.sharedMaterial = m; r.sortingLayerName = "VFX"; r.sortingOrder = order; r.maxParticleSize = 5f;
    return ps;
};
System.Action<UnityEngine.ParticleSystem, float, int> burst = (ps, t, n) => ps.emission.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(t, (short)n) });
var ground = new UnityEngine.GameObject("Chop3_Ground_Chrono");
{
    var rp = ground.AddComponent<UnityEngine.ParticleSystem>(); var rm = rp.main; rm.loop = false; rm.duration = 1.2f;
    var rem = rp.emission; rem.enabled = false; ground.GetComponent<UnityEngine.ParticleSystemRenderer>().enabled = false;

    // Hàng gai điện nằm nghiêng theo hướng chém (hero nhìn -x): gai đầu to nhất, các gai sau nhỏ dần, xuất hiện nối tiếp.
    var cool = new[] { (hex("#FFFFFF"), 0f), (hex("#FFFFFF"), 0.12f), (hex("#7FA6F0"), 0.45f), (hex("#3A5BB0"), 1f) };
    var shardSpecs = new[] { (0f, 0f, 1f), (-1.5f, 0.04f, 0.8f), (-2.7f, 0.08f, 0.6f) };
    for (int i = 0; i < shardSpecs.Length; i++)
    {
        var (x, d, s) = shardSpecs[i];
        var sp = addPs(ground.transform, "Shard " + (i + 1), mBurst, 8 - i); var m = sp.main;
        m.startDelay = d; m.startLifetime = 0.38f; m.startSize3D = true; m.startSizeX = 3.4f * s; m.startSizeY = 2.8f * s; m.startSizeZ = 1f;
        m.startRotation = 22f * UnityEngine.Mathf.Deg2Rad; burst(sp, 0, 1);
        sp.transform.localPosition = new UnityEngine.Vector3(x, 0.35f * s, 0f);
        var sol = sp.sizeOverLifetime; sol.enabled = true; sol.separateAxes = true;
        sol.x = new UnityEngine.ParticleSystem.MinMaxCurve(1f); sol.z = new UnityEngine.ParticleSystem.MinMaxCurve(1f);
        sol.y = curve(new[] { 0f, 0.14f, 1f }, new[] { 0.15f, 1f, 0.85f });
        var col = sp.colorOverLifetime; col.enabled = true; col.color = grad(cool, new[] { (1f, 0f), (1f, 0.55f), (0f, 1f) });
    }
    // Vạch sáng ở chân gai — chỉ khoảnh khắc chạm (0.1s).
    var line = addPs(ground.transform, "Contact line", addGlow, 9); { var m = line.main;
        m.startLifetime = 0.1f; m.startSize3D = true; m.startSizeX = 4.2f; m.startSizeY = 0.45f; m.startSizeZ = 1f; m.startColor = hex("#BFF6FF"); burst(line, 0, 1);
        line.transform.localPosition = new UnityEngine.Vector3(-1f, 0.1f, 0f);
        var col = line.colorOverLifetime; col.enabled = true; col.color = grad(new[] { (hex("#FFFFFF"), 0f), (hex("#FFFFFF"), 1f) }, new[] { (1f, 0f), (0f, 1f) }); }
    // Vòng mặt đồng hồ mờ dưới lớp bụi.
    var ring = addPs(ground.transform, "Clock ring", mRing, 2); { var m = ring.main;
        m.startDelay = 0.03f; m.startLifetime = 0.5f; m.startSize3D = true; m.startSizeX = 4.4f; m.startSizeY = 2.2f; m.startSizeZ = 1f; m.startColor = hex("#5FE8FF"); burst(ring, 0, 1);
        var sol = ring.sizeOverLifetime; sol.enabled = true; sol.size = curve(new[] { 0f, 0.4f, 1f }, new[] { 0.4f, 1f, 1.15f });
        var col = ring.colorOverLifetime; col.enabled = true; col.color = grad(new[] { (hex("#FFFFFF"), 0f), (hex("#FFFFFF"), 1f) }, new[] { (0.5f, 0f), (0.45f, 0.4f), (0f, 1f) }); }
    // Bụi lạnh cuộn thấp.
    var dust = addPs(ground.transform, "Cold dust", smokeMat, 5); { var m = dust.main;
        m.startDelay = 0.02f; m.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.6f, 0.9f); m.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(1.5f, 3.5f);
        m.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(1.4f, 2.4f); m.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 6.28f); m.maxParticles = 20; burst(dust, 0, 16);
        var sh = dust.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone; sh.angle = 75f; sh.radius = 0.6f; sh.rotation = new UnityEngine.Vector3(-90f, 0f, 0f);
        var lv = dust.limitVelocityOverLifetime; lv.enabled = true; lv.limit = 0.5f; lv.dampen = 0.15f;
        var sol = dust.sizeOverLifetime; sol.enabled = true; sol.size = curve(new[] { 0f, 1f }, new[] { 0.6f, 1.3f });
        var col = dust.colorOverLifetime; col.enabled = true; col.color = grad(new[] { (hex("#7186A6"), 0f), (hex("#3F4B60"), 1f) }, new[] { (0f, 0f), (0.8f, 0.06f), (0.65f, 0.4f), (0f, 1f) });
        dust.transform.localPosition = new UnityEngine.Vector3(-0.6f, 0.2f, 0f); }
    // Mảnh tinh thể lục giác văng ra rồi rơi.
    var chips = addPs(ground.transform, "Hex chips", mSpark, 7); { var m = chips.main;
        m.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.45f, 0.7f); m.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(5f, 9f);
        m.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.4f, 0.7f); m.gravityModifier = 2.6f; m.maxParticles = 14; m.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 6.28f); burst(chips, 0.01f, 10);
        var sh = chips.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone; sh.angle = 55f; sh.radius = 0.4f; sh.rotation = new UnityEngine.Vector3(-90f, 0f, 0f);
        var rot = chips.rotationOverLifetime; rot.enabled = true; rot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-6f, 6f);
        tile2x2(chips, 3f);
        var col = chips.colorOverLifetime; col.enabled = true; col.color = grad(new[] { (hex("#FFFFFF"), 0f), (hex("#9FC0FF"), 1f) }, new[] { (1f, 0f), (1f, 0.75f), (0f, 1f) });
        chips.transform.localPosition = new UnityEngine.Vector3(-0.4f, 0.2f, 0f); }
    // Đốm cyan nhỏ bay lên.
    var embers = addPs(ground.transform, "Embers", mSpark, 9); { var m = embers.main;
        m.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.4f, 0.7f); m.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(2f, 4.5f);
        m.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.18f, 0.3f); m.gravityModifier = -0.2f; m.maxParticles = 12; burst(embers, 0.03f, 8);
        var sh = embers.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone; sh.angle = 35f; sh.radius = 0.8f; sh.rotation = new UnityEngine.Vector3(-90f, 0f, 0f);
        tile2x2(embers, 2f);
        var col = embers.colorOverLifetime; col.enabled = true; col.color = grad(new[] { (hex("#FFFFFF"), 0f), (hex("#5FE8FF"), 1f) }, new[] { (1f, 0f), (0f, 1f) });
        embers.transform.localPosition = new UnityEngine.Vector3(-0.6f, 0.3f, 0f); }
}
var groundPath = Out + "Chop3_Ground_Chrono.prefab";
UnityEditor.PrefabUtility.SaveAsPrefabAsset(ground, groundPath);
UnityEngine.Object.DestroyImmediate(ground);
var groundPf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(groundPath);

// ---------- 3) Data ----------
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_Chrono.asset");
var step = w.attackA.steps.Find(s => s.animationName == "sword_attacks_1");
step.vfxEvents.Clear();
foreach (var e in defStep.vfxEvents)
{
    if (e.vfxPrefab == null) continue;
    var c = new HeroTower.Entities.WeaponAttackVFXEvent();
    UnityEditor.EditorJsonUtility.FromJsonOverwrite(UnityEditor.EditorJsonUtility.ToJson(e), c);
    if (e.vfxPrefab.name.StartsWith("Sword Slash A")) c.vfxPrefab = slashPf;
    else if (e.vfxPrefab.name.StartsWith("Crater")) { c.vfxPrefab = groundPf; c.localRotation = UnityEngine.Vector3.zero; c.localScale = UnityEngine.Vector3.one; c.offset = new UnityEngine.Vector3(-2.6f, 0f, 0f); }
    step.vfxEvents.Add(c); // Shafts giữ nguyên prefab hero gốc
}
UnityEditor.EditorUtility.SetDirty(w);
UnityEditor.AssetDatabase.SaveAssets();
foreach (var e in step.vfxEvents) log.AppendLine(e.vfxPrefab.name + " d=" + e.delay + " off=" + e.offset + " sc=" + e.localScale);
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\chop5_build.txt", log.ToString());
return "ok";
