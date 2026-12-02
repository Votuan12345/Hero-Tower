// Bản thử VFX chém bổ "Chop2" cho Chrono (chỉ gắn Kiếm 1). Idempotent.
// Charge (tụ năng lượng trên không) → Dive (vệt sáng lao xuống) → Slash (vết chém Chrono + 2 bóng mờ) → Impact (nổ điện, tách từ eff_ban_sung3).
var log = new System.Text.StringBuilder();
const string PsDir = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
const string Out = PsDir + "Sword/";
System.Func<string, UnityEngine.Material> M = n => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(PsDir + "Materials/" + n + ".mat");
System.Func<float, float, UnityEngine.Gradient> fade = (a0, peakT) =>
{
    var g = new UnityEngine.Gradient();
    g.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1) },
              new[] { new UnityEngine.GradientAlphaKey(a0, 0), new UnityEngine.GradientAlphaKey(1, peakT), new UnityEngine.GradientAlphaKey(0, 1) });
    return g;
};
System.Func<UnityEngine.Transform, string, UnityEngine.ParticleSystem> addPs = (parent, name) =>
{
    var go = new UnityEngine.GameObject(name); go.transform.SetParent(parent, false);
    var ps = go.AddComponent<UnityEngine.ParticleSystem>();
    ps.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    var m = ps.main; m.loop = false; m.playOnAwake = true; m.startSpeed = 0; m.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.Local;
    m.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    var em = ps.emission; em.rateOverTime = 0;
    var sh = ps.shape; sh.enabled = false;
    var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.sortingLayerName = "VFX";
    return ps;
};
System.Func<string, UnityEngine.GameObject> newRoot = name =>
{
    var go = new UnityEngine.GameObject(name);
    var ps = go.AddComponent<UnityEngine.ParticleSystem>();
    var m = ps.main; m.loop = false; m.duration = 1f; m.playOnAwake = true;
    var em = ps.emission; em.enabled = false;
    go.GetComponent<UnityEngine.ParticleSystemRenderer>().enabled = false;
    return go;
};
System.Func<UnityEngine.GameObject, string, UnityEngine.GameObject> save = (go, name) =>
{
    var path = Out + name + ".prefab";
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, path);
    UnityEngine.Object.DestroyImmediate(go);
    return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
};

// 1) Charge: lõi sáng lớn dần + tia hút vào + vòng xung, ~0.4s, đặt ở tay khi đang ở trên không.
var charge = newRoot("Chop2_Charge_Chrono");
{
    var core = addPs(charge.transform, "Core glow"); var m = core.main;
    m.duration = 0.3f; m.startLifetime = 0.3f; m.startSize = 2.6f; m.maxParticles = 2;
    core.emission.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, 1) });
    var sol = core.sizeOverLifetime; sol.enabled = true; sol.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0, 0.2f), new UnityEngine.Keyframe(0.85f, 1f), new UnityEngine.Keyframe(1, 0.6f)));
    var col = core.colorOverLifetime; col.enabled = true; col.color = fade(0.2f, 0.8f);
    var r = core.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.sharedMaterial = M("Soft_Glow_Add"); r.sortingOrder = 10;
    m.startColor = new UnityEngine.Color(0.55f, 0.95f, 1f, 1f);

    var spark = addPs(charge.transform, "Inward sparks"); m = spark.main;
    m.duration = 0.2f; m.startLifetime = 0.16f; m.startSpeed = -11f; m.startSize = 0.5f; m.maxParticles = 40;
    m.startColor = new UnityEngine.Color(0.6f, 1f, 1f, 1f);
    var em = spark.emission; em.rateOverTime = 70f;
    var sh = spark.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; sh.radius = 2.2f; sh.radiusThickness = 0f;
    var sc = spark.colorOverLifetime; sc.enabled = true; sc.color = fade(0f, 0.3f);
    r = spark.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.sharedMaterial = M("Shot_Streak_Add"); r.renderMode = UnityEngine.ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 1.5f; r.sortingOrder = 11;

    var ring = addPs(charge.transform, "Pulse ring"); m = ring.main;
    m.duration = 0.3f; m.startLifetime = 0.18f; m.startSize = 3.4f; m.maxParticles = 3; m.startDelay = 0.04f;
    ring.emission.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, 1), new UnityEngine.ParticleSystem.Burst(0.1f, 1) });
    var rs = ring.sizeOverLifetime; rs.enabled = true; rs.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0, 1f), new UnityEngine.Keyframe(1, 0.15f)));
    var rc = ring.colorOverLifetime; rc.enabled = true; rc.color = fade(0f, 0.4f);
    r = ring.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.sharedMaterial = M("Shot_Ring_Add"); r.sortingOrder = 12;
}
var chargePf = save(charge, "Chop2_Charge_Chrono");

// 2) Dive: vệt sáng dọc lao từ trên không xuống đất.
var dive = newRoot("Chop2_Dive_Chrono");
{
    var streak = addPs(dive.transform, "Dive streak"); var m = streak.main;
    m.duration = 0.25f; m.startLifetime = 0.2f; m.maxParticles = 2;
    m.startSize3D = true; m.startSizeX = 12f; m.startSizeY = 1.6f; m.startSizeZ = 1f;
    m.startRotation = 90f * UnityEngine.Mathf.Deg2Rad;
    m.startColor = new UnityEngine.Color(0.6f, 1f, 1f, 1f);
    streak.emission.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, 1) });
    var c = streak.colorOverLifetime; c.enabled = true; c.color = fade(1f, 0.05f);
    var s = streak.sizeOverLifetime; s.enabled = true; s.separateAxes = true;
    s.x = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0, 1f), new UnityEngine.Keyframe(1, 1f)));
    s.y = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0, 1f), new UnityEngine.Keyframe(1, 0.2f)));
    s.z = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0, 1f), new UnityEngine.Keyframe(1, 1f)));
    var r = streak.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.sharedMaterial = M("Shot_Streak_Add"); r.sortingOrder = 8;
}
var divePf = save(dive, "Chop2_Dive_Chrono");

// 3) Slash: vết chém Chrono (Finisher arc) xoay dọc + 2 bóng mờ trễ (motif "vọng thời gian").
var slash = newRoot("Chop2_Slash_Chrono");
{
    var src = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(PsDir + "eff_sword_attacks_3.prefab").transform.Find("Finisher arc").gameObject;
    var specs = new[] { ("Slash main", 0f, 1f, 1f, 0), ("Slash echo 1", 0.06f, 0.55f, 1.08f, -1), ("Slash echo 2", 0.12f, 0.3f, 1.16f, -2) };
    foreach (var (n, delay, alpha, scale, order) in specs)
    {
        var go = UnityEngine.Object.Instantiate(src, slash.transform); go.name = n;
        go.transform.localPosition = UnityEngine.Vector3.zero; go.transform.localEulerAngles = UnityEngine.Vector3.zero;
        go.transform.localScale = UnityEngine.Vector3.one * scale;
        var ps = go.GetComponent<UnityEngine.ParticleSystem>(); var m = ps.main;
        m.startDelay = delay;
        var c = m.startColor.color; c.a *= alpha; m.startColor = c;
        go.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingOrder = 6 + order;
    }
}
var slashPf = save(slash, "Chop2_Slash_Chrono");

// 4) Impact: phần nổ điện của eff_ban_sung3 (gốc x=4.2) dời về 0, mặt đất = Ground ripple, delay trừ 0.2.
var impactPath = Out + "Chop2_Impact_Chrono.prefab";
UnityEditor.AssetDatabase.CopyAsset(PsDir + "eff_ban_sung3.prefab", impactPath);
{
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(impactPath);
    root.name = "Chop2_Impact_Chrono";
    foreach (var n in new[] { "Muzzle flash", "Charged bolt" }) { var t = root.transform.Find(n); if (t) UnityEngine.Object.DestroyImmediate(t.gameObject); }
    foreach (UnityEngine.Transform c in root.transform)
    {
        var p = c.localPosition; c.localPosition = new UnityEngine.Vector3(0f, p.y + 0.36f, 0f);
        var m = c.GetComponent<UnityEngine.ParticleSystem>().main;
        var d = m.startDelay; d.constant = UnityEngine.Mathf.Max(0f, d.constant - 0.2f); m.startDelay = d;
    }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, impactPath);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
}
var impactPf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(impactPath);

// Gắn vào Kiếm 1 Chrono, bước sword_attacks_1 (thay toàn bộ VFX của bước).
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_1_Chrono.asset");
var step = w.attackA.steps.Find(s => s.animationName == "sword_attacks_1");
step.vfxEvents.Clear();
System.Action<UnityEngine.GameObject, float, UnityEngine.Vector3, float, float> add = (pf, delay, off, rotZ, sc) =>
    step.vfxEvents.Add(new HeroTower.Entities.WeaponAttackVFXEvent { vfxPrefab = pf, delay = delay, offset = off, localRotation = new UnityEngine.Vector3(0, 0, rotZ), localScale = UnityEngine.Vector3.one * sc });
add(chargePf, 0.7f, new UnityEngine.Vector3(-2.7f, 11.0f, 0f), 0f, 1f);
add(divePf, 0.78f, new UnityEngine.Vector3(-1.2f, 6.5f, 0f), 0f, 1f);
add(slashPf, 0.8f, new UnityEngine.Vector3(-2.4f, 3.4f, 0f), 70f, 1.4f);
add(impactPf, 0.86f, new UnityEngine.Vector3(-2.9f, 0f, 0f), 0f, 2.4f);
UnityEditor.EditorUtility.SetDirty(w);
UnityEditor.AssetDatabase.SaveAssets();
log.AppendLine("ok " + step.vfxEvents.Count);
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\chop2_build.txt", log.ToString());
return "ok";
