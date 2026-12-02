// Chop2 v2: dựng lại VFX chém bổ Chrono bằng texture ChatGPT (Texture/VFX/Hero/ChronoKnight). Ghi đè prefab Chop2_* (giữ GUID). Idempotent.
var log = new System.Text.StringBuilder();
const string TexDir = "Assets/_Game/Texture/VFX/Hero/ChronoKnight/";
const string PsDir = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
const string Out = PsDir + "Sword/";
const string MatDir = Out + "Materials/";
if (!UnityEditor.AssetDatabase.IsValidFolder(Out + "Materials")) UnityEditor.AssetDatabase.CreateFolder(Out.TrimEnd('/'), "Materials");

// Import: texture VFX (alpha trong suốt, không mipmap, clamp).
foreach (var n in new[] { "chrono_chop_slash_4x4", "chrono_chop_burst", "chrono_chop_ring", "chrono_spark_2x2", "chrono_charge_glyph", "chrono_dome_2x2" })
{
    var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(TexDir + n + ".png");
    bool dirty = imp.alphaIsTransparency != true || imp.mipmapEnabled || imp.wrapMode != UnityEngine.TextureWrapMode.Clamp;
    imp.alphaIsTransparency = true; imp.mipmapEnabled = false; imp.wrapMode = UnityEngine.TextureWrapMode.Clamp;
    if (dirty) imp.SaveAndReimport();
}
var alphaTemplate = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(PsDir + "Materials/Sword_Slash_26f_Alpha.mat");
var addGlow = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(PsDir + "Materials/Soft_Glow_Add.mat");
System.Func<string, UnityEngine.Material> mat = texName =>
{
    var path = MatDir + "M_" + texName + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (m == null) { m = new UnityEngine.Material(alphaTemplate); UnityEditor.AssetDatabase.CreateAsset(m, path); }
    else m.CopyPropertiesFromMaterial(alphaTemplate);
    m.SetTexture("_MainTex", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(TexDir + texName + ".png"));
    UnityEditor.EditorUtility.SetDirty(m);
    return m;
};
var mSlash = mat("chrono_chop_slash_4x4"); var mBurst = mat("chrono_chop_burst"); var mRing = mat("chrono_chop_ring");
var mSpark = mat("chrono_spark_2x2"); var mGlyph = mat("chrono_charge_glyph"); var mDome = mat("chrono_dome_2x2");
var cyan = new UnityEngine.Color(0.37f, 0.91f, 1f, 1f);

System.Func<float, float, float, UnityEngine.Gradient> fade = (a0, inT, outT) =>
{
    var g = new UnityEngine.Gradient();
    g.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1) },
              new[] { new UnityEngine.GradientAlphaKey(a0, 0), new UnityEngine.GradientAlphaKey(1, inT), new UnityEngine.GradientAlphaKey(1, outT), new UnityEngine.GradientAlphaKey(0, 1) });
    return g;
};
System.Func<float[], float[], UnityEngine.ParticleSystem.MinMaxCurve> curve = (ts, vs) =>
{
    var c = new UnityEngine.AnimationCurve(); for (int i = 0; i < ts.Length; i++) c.AddKey(ts[i], vs[i]);
    return new UnityEngine.ParticleSystem.MinMaxCurve(1f, c);
};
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
System.Action<UnityEngine.ParticleSystem, int, int> sheet = (ps, x, y) =>
{
    var ts = ps.textureSheetAnimation; ts.enabled = true; ts.numTilesX = x; ts.numTilesY = y;
};
System.Action<UnityEngine.ParticleSystem, float, int> burst = (ps, t, n) => ps.emission.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(t, (short)n) });
System.Func<string, UnityEngine.GameObject> newRoot = name =>
{
    var go = new UnityEngine.GameObject(name);
    var ps = go.AddComponent<UnityEngine.ParticleSystem>();
    var m = ps.main; m.loop = false; m.duration = 1f; m.playOnAwake = true;
    var em = ps.emission; em.enabled = false;
    go.GetComponent<UnityEngine.ParticleSystemRenderer>().enabled = false;
    return go;
};
System.Func<UnityEngine.GameObject, UnityEngine.GameObject> save = go =>
{
    var path = Out + go.name + ".prefab";
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, path);
    UnityEngine.Object.DestroyImmediate(go);
    return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
};

// 1) Charge (0.3s): mặt đồng hồ xoay + co vào lưỡi kiếm, lõi sáng, sao lấp lánh hút vào.
var charge = newRoot("Chop2_Charge_Chrono");
{
    var glyph = addPs(charge.transform, "Clock glyph", mGlyph, 12); var m = glyph.main;
    m.startLifetime = 0.14f; m.startSize = 4.2f; m.startColor = cyan; m.maxParticles = 1; burst(glyph, 0, 1);
    var rot = glyph.rotationOverLifetime; rot.enabled = true; rot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-540f * UnityEngine.Mathf.Deg2Rad);
    var sol = glyph.sizeOverLifetime; sol.enabled = true; sol.size = curve(new[] { 0f, 0.7f, 1f }, new[] { 1f, 0.35f, 0.05f });
    var col = glyph.colorOverLifetime; col.enabled = true; col.color = fade(0f, 0.15f, 0.75f);

    var core = addPs(charge.transform, "Core glow", addGlow, 11); m = core.main;
    m.startLifetime = 0.16f; m.startSize = 2.2f; m.startColor = new UnityEngine.Color(0.6f, 0.95f, 1f, 0.9f); burst(core, 0, 1);
    sol = core.sizeOverLifetime; sol.enabled = true; sol.size = curve(new[] { 0f, 0.8f, 1f }, new[] { 0.3f, 1f, 0.4f });
    col = core.colorOverLifetime; col.enabled = true; col.color = fade(0f, 0.6f, 0.85f);

    var star = addPs(charge.transform, "Star glints", mSpark, 13); m = star.main;
    m.startLifetime = 0.16f; m.startSpeed = -9f; m.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.5f, 0.9f); m.maxParticles = 20; m.duration = 0.14f;
    var em = star.emission; em.rateOverTime = 55f;
    var sh = star.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; sh.radius = 1.8f; sh.radiusThickness = 0f;
    sheet(star, 2, 2); var tsa = star.textureSheetAnimation; tsa.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(2.5f / 4f); tsa.startFrame = new UnityEngine.ParticleSystem.MinMaxCurve(0f);
    col = star.colorOverLifetime; col.enabled = true; col.color = fade(0f, 0.3f, 0.8f);
}
var chargePf = save(charge);

// 2) Dive: vệt sáng (tile 2 của spark) dọc, lao xuống.
var dive = newRoot("Chop2_Dive_Chrono");
{
    var s = addPs(dive.transform, "Dive streak", mSpark, 8); var m = s.main;
    m.startLifetime = 0.16f; m.startSize3D = true; m.startSizeX = 11f; m.startSizeY = 11f; m.startSizeZ = 1f;
    m.startRotation = 90f * UnityEngine.Mathf.Deg2Rad; burst(s, 0, 1);
    sheet(s, 2, 2); var tsa = s.textureSheetAnimation; tsa.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(1.5f / 4f); tsa.startFrame = new UnityEngine.ParticleSystem.MinMaxCurve(0f);
    var col = s.colorOverLifetime; col.enabled = true; col.color = fade(1f, 0.05f, 0.4f);
}
var divePf = save(dive);

// 3) Slash: flipbook 16 khung + 2 bóng mờ trễ 0.06 / 0.12 ("vọng thời gian").
var slash = newRoot("Chop2_Slash_Chrono");
foreach (var (n, delay, alpha, scale, order) in new[] { ("Slash main", 0f, 1f, 1f, 7), ("Slash echo 1", 0.06f, 0.5f, 1.06f, 6), ("Slash echo 2", 0.12f, 0.28f, 1.12f, 5) })
{
    var s = addPs(slash.transform, n, mSlash, order); var m = s.main;
    m.startDelay = delay; m.startLifetime = 0.32f; m.startSize = 8f * scale; m.startColor = new UnityEngine.Color(1, 1, 1, alpha); burst(s, 0, 1);
    sheet(s, 4, 4); var tsa = s.textureSheetAnimation; tsa.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.Linear(0, 0, 1, 1));
}
var slashPf = save(slash);

// 4) Impact: gai điện bung lên + vòng mặt đồng hồ lan ra + tia lửa văng + vòm lục giác nhấp nháy.
var impact = newRoot("Chop2_Impact_Chrono");
{
    var b = addPs(impact.transform, "Spike burst", mBurst, 9); var m = b.main;
    m.startLifetime = 0.34f; m.startSize = 3.4f; burst(b, 0, 1);
    b.transform.localPosition = new UnityEngine.Vector3(0f, 3.4f * 0.2f, 0f); // đáy gai nằm ở 30% từ dưới ảnh → tâm cao hơn mặt đất 0.2 size
    var sol = b.sizeOverLifetime; sol.enabled = true; sol.separateAxes = true;
    sol.x = curve(new[] { 0f, 0.25f, 1f }, new[] { 0.6f, 1.05f, 1.1f });
    sol.y = curve(new[] { 0f, 0.2f, 1f }, new[] { 0.2f, 1.1f, 0.9f });
    sol.z = new UnityEngine.ParticleSystem.MinMaxCurve(1f);
    var col = b.colorOverLifetime; col.enabled = true; col.color = fade(1f, 0.05f, 0.55f);

    var ring = addPs(impact.transform, "Clock ring", mRing, 8); m = ring.main;
    m.startDelay = 0.03f; m.startLifetime = 0.45f; m.startSize3D = true; m.startSizeX = 5f; m.startSizeY = 2.5f; m.startSizeZ = 1f; m.startColor = cyan; burst(ring, 0, 1);
    sol = ring.sizeOverLifetime; sol.enabled = true; sol.size = curve(new[] { 0f, 0.4f, 1f }, new[] { 0.35f, 1f, 1.25f });
    col = ring.colorOverLifetime; col.enabled = true; col.color = fade(1f, 0.05f, 0.5f);
    var rot = ring.rotationOverLifetime; rot.enabled = false;

    var sp = addPs(impact.transform, "Sparks", mSpark, 10); m = sp.main;
    m.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.3f, 0.45f); m.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(5f, 10f);
    m.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.4f, 0.8f); m.gravityModifier = 2.2f; m.maxParticles = 20;
    m.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 6.28f); burst(sp, 0.02f, 14);
    var sh = sp.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone; sh.angle = 50f; sh.radius = 0.4f; sh.rotation = new UnityEngine.Vector3(-90f, 0f, 0f);
    sheet(sp, 2, 2); var tsa = sp.textureSheetAnimation; tsa.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f);
    tsa.startFrame = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 3.99f);
    col = sp.colorOverLifetime; col.enabled = true; col.color = fade(1f, 0.05f, 0.6f);
    sp.transform.localPosition = new UnityEngine.Vector3(0f, 0.2f, 0f);

    var dome = addPs(impact.transform, "Hex dome", mDome, 7); m = dome.main;
    m.startDelay = 0.08f; m.startLifetime = 0.42f; m.startSize = 3.6f; burst(dome, 0, 1);
    dome.transform.localPosition = new UnityEngine.Vector3(0f, 3.6f * 0.12f, 0f);
    sheet(dome, 2, 2); tsa = dome.textureSheetAnimation; tsa.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.Linear(0, 0, 1, 1)); tsa.cycleCount = 3;
    sol = dome.sizeOverLifetime; sol.enabled = true; sol.size = curve(new[] { 0f, 0.25f, 1f }, new[] { 0.5f, 1f, 1.05f });
    col = dome.colorOverLifetime; col.enabled = true; col.color = fade(0f, 0.15f, 0.55f);
}
var impactPf = save(impact);

// Data: Weapon_Sword_Chrono, bước sword_attacks_1.
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_Chrono.asset");
var step = w.attackA.steps.Find(s => s.animationName == "sword_attacks_1");
step.vfxEvents.Clear();
System.Action<UnityEngine.GameObject, float, UnityEngine.Vector3> add = (pf, d, off) =>
    step.vfxEvents.Add(new HeroTower.Entities.WeaponAttackVFXEvent { vfxPrefab = pf, delay = d, offset = off, localScale = UnityEngine.Vector3.one });
add(chargePf, 0.7f, new UnityEngine.Vector3(-2.7f, 11.0f, 0f));
add(divePf, 0.78f, new UnityEngine.Vector3(-1.4f, 6.5f, 0f));
add(slashPf, 0.8f, new UnityEngine.Vector3(-2.6f, 3.2f, 0f));
add(impactPf, 0.86f, new UnityEngine.Vector3(-3.0f, 0f, 0f));
UnityEditor.EditorUtility.SetDirty(w);
UnityEditor.AssetDatabase.SaveAssets();
log.AppendLine("ok " + step.vfxEvents.Count);
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\chop3_build.txt", log.ToString());
return "ok";
