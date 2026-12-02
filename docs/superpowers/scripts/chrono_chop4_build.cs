// Chop2 v3 (theo góp ý user 2026-12-02): đồng hồ nhỏ lóe trên lưỡi kiếm, bỏ vệt lao, vết chém chỉ dùng khung liền (0–7) rồi mờ,
// nổ sát đất đúng chỗ kiếm cắm (x≈-1.3): chớp sáng + vòng mặt đồng hồ + tia văng thấp. Bỏ gai + vòm. Ghi đè prefab (giữ GUID). Idempotent.
// Vị trí kiếm đo bằng chrono_sword_tip_probe.cs: 0.74s giữa lưỡi ≈(2.7,12.1); 0.84–1.0s tay ≈(-1.3,0.4), lưỡi cắm thẳng xuống.
var log = new System.Text.StringBuilder();
const string TexDir = "Assets/_Game/Texture/VFX/Hero/ChronoKnight/";
const string PsDir = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
const string Out = PsDir + "Sword/";
const string MatDir = Out + "Materials/";
System.Func<string, UnityEngine.Material> M = n => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(MatDir + "M_" + n + ".mat");
var mSlash = M("chrono_chop_slash_4x4"); var mRing = M("chrono_chop_ring"); var mSpark = M("chrono_spark_2x2"); var mGlyph = M("chrono_charge_glyph");
var addGlow = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(PsDir + "Materials/Soft_Glow_Add.mat");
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
System.Action<UnityEngine.ParticleSystem, float, int> burst = (ps, t, n) => ps.emission.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(t, (short)n) });
System.Action<UnityEngine.ParticleSystem, float> fixedTile2x2 = (ps, tile) =>
{
    var ts = ps.textureSheetAnimation; ts.enabled = true; ts.numTilesX = 2; ts.numTilesY = 2;
    ts.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve((tile + 0.5f) / 4f);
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
System.Func<UnityEngine.GameObject, UnityEngine.GameObject> save = go =>
{
    var path = Out + go.name + ".prefab";
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, path);
    UnityEngine.Object.DestroyImmediate(go);
    return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
};

// 1) Charge: dấu đồng hồ nhỏ lóe ngay trên lưỡi kiếm (0.1s) + chút sáng.
var charge = newRoot("Chop2_Charge_Chrono");
{
    var glyph = addPs(charge.transform, "Clock glyph", mGlyph, 12); var m = glyph.main;
    m.startLifetime = 0.12f; m.startSize = 1.5f; m.startColor = cyan; m.maxParticles = 1; burst(glyph, 0, 1);
    var rot = glyph.rotationOverLifetime; rot.enabled = true; rot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-720f * UnityEngine.Mathf.Deg2Rad);
    var sol = glyph.sizeOverLifetime; sol.enabled = true; sol.size = curve(new[] { 0f, 0.3f, 1f }, new[] { 0.6f, 1f, 0.3f });
    var col = glyph.colorOverLifetime; col.enabled = true; col.color = fade(0f, 0.25f, 0.6f);

    var glint = addPs(charge.transform, "Blade glint", addGlow, 11); m = glint.main;
    m.startLifetime = 0.12f; m.startSize = 1.6f; m.startColor = new UnityEngine.Color(0.7f, 0.97f, 1f, 0.8f); burst(glint, 0, 1);
    col = glint.colorOverLifetime; col.enabled = true; col.color = fade(0f, 0.3f, 0.5f);
}
var chargePf = save(charge);

// 2) Slash: khung 0–7 (cung liền) rồi giữ khung 7 và mờ dần; 2 bóng mờ nhẹ.
var slash = newRoot("Chop2_Slash_Chrono");
foreach (var (n, delay, alpha, scale, order) in new[] { ("Slash main", 0f, 0.95f, 1f, 7), ("Slash echo 1", 0.05f, 0.35f, 1.05f, 6), ("Slash echo 2", 0.1f, 0.18f, 1.1f, 5) })
{
    var s = addPs(slash.transform, n, mSlash, order); var m = s.main;
    m.startDelay = delay; m.startLifetime = 0.26f; m.startSize = 6.8f * scale; m.startColor = new UnityEngine.Color(1, 1, 1, alpha); burst(s, 0, 1);
    var ts = s.textureSheetAnimation; ts.enabled = true; ts.numTilesX = 4; ts.numTilesY = 4;
    ts.frameOverTime = curve(new[] { 0f, 0.55f, 1f }, new[] { 0f, 7.5f / 16f, 7.5f / 16f });
    var col = s.colorOverLifetime; col.enabled = true; col.color = fade(1f, 0.05f, 0.5f);
}
var slashPf = save(slash);

// 3) Impact sát đất tại chỗ kiếm cắm: chớp sáng thấp + vòng mặt đồng hồ + tia văng ngang thấp.
var impact = newRoot("Chop2_Impact_Chrono");
{
    var flash = addPs(impact.transform, "Contact flash", addGlow, 9); var m = flash.main;
    m.startLifetime = 0.14f; m.startSize3D = true; m.startSizeX = 3.2f; m.startSizeY = 1.4f; m.startSizeZ = 1f;
    m.startColor = new UnityEngine.Color(0.75f, 0.98f, 1f, 1f); burst(flash, 0, 1);
    flash.transform.localPosition = new UnityEngine.Vector3(0f, 0.3f, 0f);
    var col = flash.colorOverLifetime; col.enabled = true; col.color = fade(1f, 0.05f, 0.3f);

    var ring = addPs(impact.transform, "Clock ring", mRing, 8); m = ring.main;
    m.startLifetime = 0.42f; m.startSize3D = true; m.startSizeX = 4.4f; m.startSizeY = 2.2f; m.startSizeZ = 1f; m.startColor = cyan; burst(ring, 0, 1);
    var sol = ring.sizeOverLifetime; sol.enabled = true; sol.size = curve(new[] { 0f, 0.35f, 1f }, new[] { 0.3f, 1f, 1.2f });
    col = ring.colorOverLifetime; col.enabled = true; col.color = fade(1f, 0.05f, 0.45f);

    var sp = addPs(impact.transform, "Ground sparks", mSpark, 10); m = sp.main;
    m.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.22f, 0.36f); m.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(6f, 11f);
    m.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.45f, 0.8f); m.gravityModifier = 1.5f; m.maxParticles = 20;
    burst(sp, 0f, 12);
    var sh = sp.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone; sh.angle = 80f; sh.radius = 0.3f; sh.rotation = new UnityEngine.Vector3(-90f, 0f, 0f);
    fixedTile2x2(sp, 0f); // tia điện có nhánh
    var r = sp.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.renderMode = UnityEngine.ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1.2f;
    col = sp.colorOverLifetime; col.enabled = true; col.color = fade(1f, 0.05f, 0.55f);
    sp.transform.localPosition = new UnityEngine.Vector3(0f, 0.15f, 0f);

    var chips = addPs(impact.transform, "Hex chips", mSpark, 10); m = chips.main;
    m.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.3f, 0.45f); m.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(3f, 6f);
    m.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.3f, 0.5f); m.gravityModifier = 2f; m.maxParticles = 10; m.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 6.28f);
    burst(chips, 0.02f, 6);
    sh = chips.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone; sh.angle = 60f; sh.radius = 0.3f; sh.rotation = new UnityEngine.Vector3(-90f, 0f, 0f);
    fixedTile2x2(chips, 3f);
    col = chips.colorOverLifetime; col.enabled = true; col.color = fade(1f, 0.05f, 0.6f);
    chips.transform.localPosition = new UnityEngine.Vector3(0f, 0.2f, 0f);

    // Combo_Ground_Burst (vàng, tỏa sang phải) → bản cyan; 2 bản đối xứng tỏa ra hai bên từ chỗ kiếm cắm.
    const string srcTex = PsDir + "Textures/Combo_Ground_Burst.png";
    const string cyanTex = Out + "Textures/Combo_Ground_Burst_Cyan.png";
    if (!UnityEditor.AssetDatabase.IsValidFolder(Out + "Textures")) UnityEditor.AssetDatabase.CreateFolder(Out.TrimEnd('/'), "Textures");
    var raw = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.RGBA32, false);
    UnityEngine.ImageConversion.LoadImage(raw, System.IO.File.ReadAllBytes(srcTex));
    var px = raw.GetPixels();
    for (int i = 0; i < px.Length; i++)
    {
        UnityEngine.Color.RGBToHSV(px[i], out _, out var s, out var v);
        if (s < 0.08f) continue;
        var o = UnityEngine.Color.HSVToRGB(0.53f, s, v, true); o.a = px[i].a; px[i] = o;
    }
    raw.SetPixels(px); raw.Apply();
    if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(cyanTex) == null) UnityEditor.AssetDatabase.CopyAsset(srcTex, cyanTex);
    System.IO.File.WriteAllBytes(cyanTex, UnityEngine.ImageConversion.EncodeToPNG(raw));
    UnityEditor.AssetDatabase.ImportAsset(cyanTex, UnityEditor.ImportAssetOptions.ForceUpdate);
    var gbPath = MatDir + "M_Combo_Ground_Burst_Cyan.mat";
    var gbSrc = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(PsDir + "Materials/Combo_Ground_Burst_Alpha.mat");
    var mGb = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(gbPath);
    if (mGb == null) { mGb = new UnityEngine.Material(gbSrc); UnityEditor.AssetDatabase.CreateAsset(mGb, gbPath); } else mGb.CopyPropertiesFromMaterial(gbSrc);
    mGb.SetTexture("_MainTex", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(cyanTex));
    UnityEditor.EditorUtility.SetDirty(mGb);

    const float gbW = 3.6f, gbH = 3.1f; // texture 259×223, lõi nổ ở ~27% từ trái, ~42% từ dưới
    foreach (var (n, side) in new[] { ("Ground burst R", 1f), ("Ground burst L", -1f) })
    {
        var holder = new UnityEngine.GameObject(n + " (flip)"); holder.transform.SetParent(impact.transform, false);
        holder.transform.localScale = new UnityEngine.Vector3(side, 1f, 1f);
        var gb = addPs(holder.transform, n, mGb, 9); m = gb.main;
        m.startLifetime = 0.32f; m.startSize3D = true; m.startSizeX = gbW; m.startSizeY = gbH; m.startSizeZ = 1f; burst(gb, 0, 1);
        gb.transform.localPosition = new UnityEngine.Vector3((0.5f - 0.27f) * gbW, (0.5f - 0.42f) * gbH + 0.1f, 0f);
        sol = gb.sizeOverLifetime; sol.enabled = true; sol.size = curve(new[] { 0f, 0.25f, 1f }, new[] { 0.55f, 1f, 1.1f });
        col = gb.colorOverLifetime; col.enabled = true; col.color = fade(1f, 0.05f, 0.4f);
    }
}
var impactPf = save(impact);

// Data: Weapon_Sword_Chrono, bước sword_attacks_1 (bỏ Dive).
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_Chrono.asset");
var step = w.attackA.steps.Find(s => s.animationName == "sword_attacks_1");
step.vfxEvents.Clear();
System.Action<UnityEngine.GameObject, float, UnityEngine.Vector3> add = (pf, d, off) =>
    step.vfxEvents.Add(new HeroTower.Entities.WeaponAttackVFXEvent { vfxPrefab = pf, delay = d, offset = off, localScale = UnityEngine.Vector3.one });
add(chargePf, 0.62f, new UnityEngine.Vector3(2.6f, 12.0f, 0f));
add(slashPf, 0.8f, new UnityEngine.Vector3(-1.5f, 3.1f, 0f));
add(impactPf, 0.84f, new UnityEngine.Vector3(-1.3f, 0f, 0f));
UnityEditor.EditorUtility.SetDirty(w);
var divePath = Out + "Chop2_Dive_Chrono.prefab";
if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(divePath) != null) UnityEditor.AssetDatabase.DeleteAsset(divePath);
UnityEditor.AssetDatabase.SaveAssets();
log.AppendLine("ok " + step.vfxEvents.Count);
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\chop4_build.txt", log.ToString());
return "ok";
