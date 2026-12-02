// Chop4: chém bổ Chrono với texture ChatGPT round 2. Idempotent.
// Slash: Chop3_Slash_Chrono giữ mesh Slash3 + shader dissolve, thay material: mask = nét chém ChatGPT × vùng phủ Smoke12 (giữ độ dài cung như cũ),
//        emission = chrono_slash_emission.
// Ground: Chop4_Ground_Chrono = nứt tối (đọng) + glow trong khe (tắt dần) + tia điện bò + đá vụn + bụi elip + vòng đồng hồ mờ. Bỏ gai.
var log = new System.Text.StringBuilder();
UnityEditor.AssetDatabase.Refresh();
const string TexDir = "Assets/_Game/Texture/VFX/Hero/ChronoKnight/";
const string PsDir = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
const string Out = PsDir + "Sword/";
const string MatDir = Out + "Materials/";
const string OutTex = Out + "Textures/";
if (!UnityEditor.AssetDatabase.IsValidFolder(Out + "Textures")) UnityEditor.AssetDatabase.CreateFolder(Out.TrimEnd('/'), "Textures");

// Import texture mới: VFX (alpha trong suốt, không mipmap). Mask/emission dải chém: repeat theo chiều ngang.
foreach (var n in new[] { "chrono_ground_crack", "chrono_ground_crack_glow", "chrono_debris_2x2", "chrono_ground_arc_2x2", "chrono_dust_2x2", "chrono_slash_emission" })
{
    var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(TexDir + n + ".png");
    var wrap = n == "chrono_slash_emission" ? UnityEngine.TextureWrapMode.Repeat : UnityEngine.TextureWrapMode.Clamp;
    if (imp.mipmapEnabled || imp.wrapMode != wrap || !imp.alphaIsTransparency)
    { imp.mipmapEnabled = false; imp.wrapMode = wrap; imp.alphaIsTransparency = n != "chrono_slash_emission"; imp.SaveAndReimport(); }
}

// ---------- Mask dải chém ----------
var smokePath = "Assets/Hovl Studio/HSFiles/Textures/Smoke12.png";
var smokeImp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(smokePath);
var smoke = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.RGBA32, false);
UnityEngine.ImageConversion.LoadImage(smoke, System.IO.File.ReadAllBytes(smokePath));
var stripes = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.RGBA32, false);
UnityEngine.ImageConversion.LoadImage(stripes, System.IO.File.ReadAllBytes(TexDir + "chrono_slash_mask.png"));
const int MW = 1024, MH = 512;
var maskTex = new UnityEngine.Texture2D(MW, MH, UnityEngine.TextureFormat.RGBA32, false);
var px = new UnityEngine.Color[MW * MH];
for (int y = 0; y < MH; y++)
for (int x = 0; x < MW; x++)
{
    float u = (x + 0.5f) / MW, v = (y + 0.5f) / MH;
    var sm = smoke.GetPixelBilinear(u, v);
    float env = UnityEngine.Mathf.Clamp01(UnityEngine.Mathf.Max(sm.r, sm.a < 0.999f ? sm.a : 0f) * 20f); // giống _Opacity=20 cũ
    float st = stripes.GetPixelBilinear(u, v).r;
    px[y * MW + x] = new UnityEngine.Color(1, 1, 1, st * env);
}
maskTex.SetPixels(px); maskTex.Apply();
var maskPath = OutTex + "chrono_slash_mask_arc.png";
System.IO.File.WriteAllBytes(maskPath, UnityEngine.ImageConversion.EncodeToPNG(maskTex));
UnityEditor.AssetDatabase.ImportAsset(maskPath, UnityEditor.ImportAssetOptions.ForceUpdate);
{
    var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(maskPath);
    imp.mipmapEnabled = false; imp.alphaIsTransparency = true; imp.wrapMode = smokeImp.wrapMode; imp.alphaSource = UnityEditor.TextureImporterAlphaSource.FromInput;
    imp.SaveAndReimport();
}

// ---------- Material + prefab vết chém ----------
var slashPf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(Out + "Chop3_Slash_Chrono.prefab");
var slashMatPath = MatDir + "M_Chop4_Slash.mat";
{
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(Out + "Chop3_Slash_Chrono.prefab");
    var r = root.GetComponent<UnityEngine.ParticleSystemRenderer>();
    var baseMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/_Game/Materials/Particle/Sword/SwordSlash2_DarkBlue.mat");
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(slashMatPath);
    if (m == null) { m = new UnityEngine.Material(baseMat); UnityEditor.AssetDatabase.CreateAsset(m, slashMatPath); } else m.CopyPropertiesFromMaterial(baseMat);
    m.SetTexture("_MainTexture", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(maskPath));
    m.SetTexture("_EmissionTex", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(TexDir + "chrono_slash_emission.png"));
    m.SetFloat("_Opacity", 1.2f);
    m.SetFloat("_Emission", 1.35f);
    m.SetVector("_Remap", new UnityEngine.Vector4(0f, 1f, 0f, 0f));
    m.SetColor("_AddColor", new UnityEngine.Color(0.02f, 0.05f, 0.22f, 0f));
    UnityEditor.EditorUtility.SetDirty(m);
    r.sharedMaterial = m;
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, Out + "Chop3_Slash_Chrono.prefab");
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
}

// ---------- Ground ----------
var alphaTpl = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(PsDir + "Materials/Sword_Slash_26f_Alpha.mat");
var addTpl = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(PsDir + "Materials/Soft_Glow_Add.mat");
System.Func<string, UnityEngine.Material, string, UnityEngine.Material> mat = (name, tpl, tex) =>
{
    var path = MatDir + name + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (m == null) { m = new UnityEngine.Material(tpl); UnityEditor.AssetDatabase.CreateAsset(m, path); } else m.CopyPropertiesFromMaterial(tpl);
    m.SetTexture("_MainTex", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(TexDir + tex + ".png"));
    UnityEditor.EditorUtility.SetDirty(m); return m;
};
var mCrack = mat("M_chrono_ground_crack", alphaTpl, "chrono_ground_crack");
var mCrackGlow = mat("M_chrono_ground_crack_glow_add", addTpl, "chrono_ground_crack_glow");
var mArc = mat("M_chrono_ground_arc_2x2", alphaTpl, "chrono_ground_arc_2x2");
var mDebris = mat("M_chrono_debris_2x2", alphaTpl, "chrono_debris_2x2");
var mDust = mat("M_chrono_dust_2x2", alphaTpl, "chrono_dust_2x2");
var mRing = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(MatDir + "M_chrono_chop_ring.mat");

System.Func<string, UnityEngine.Color> hex = h => { UnityEngine.ColorUtility.TryParseHtmlString(h, out var c); return c; };
System.Func<(UnityEngine.Color c, float t)[], (float a, float t)[], UnityEngine.Gradient> grad = (cs, aas) =>
{
    var g = new UnityEngine.Gradient();
    g.SetKeys(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(cs, k => new UnityEngine.GradientColorKey(k.c, k.t))),
              System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(aas, k => new UnityEngine.GradientAlphaKey(k.a, k.t))));
    return g;
};
var white = new[] { (hex("#FFFFFF"), 0f), (hex("#FFFFFF"), 1f) };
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
System.Action<UnityEngine.ParticleSystem> randomTile2x2 = ps =>
{
    var ts = ps.textureSheetAnimation; ts.enabled = true; ts.mode = UnityEngine.ParticleSystemAnimationMode.Grid; ts.numTilesX = 2; ts.numTilesY = 2;
    ts.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 0.999f); // mỗi hạt 1 ô ngẫu nhiên, đứng yên
};

var ground = new UnityEngine.GameObject("Chop4_Ground_Chrono");
{
    var rp = ground.AddComponent<UnityEngine.ParticleSystem>(); var rm = rp.main; rm.loop = false; rm.duration = 1.4f;
    var rem = rp.emission; rem.enabled = false; ground.GetComponent<UnityEngine.ParticleSystemRenderer>().enabled = false;

    // Vết nứt tối: bật ra nhanh, đọng ~0.9s rồi mờ.
    var crack = addPs(ground.transform, "Crack", mCrack, -3); { var m = crack.main;
        m.startLifetime = 1.3f; m.startSize3D = true; m.startSizeX = 6.2f; m.startSizeY = 3.1f; m.startSizeZ = 1f; burst(crack, 0, 1);
        var sol = crack.sizeOverLifetime; sol.enabled = true; sol.size = curve(new[] { 0f, 0.06f, 1f }, new[] { 0.55f, 1f, 1f });
        var col = crack.colorOverLifetime; col.enabled = true; col.color = grad(white, new[] { (1f, 0f), (1f, 0.65f), (0f, 1f) }); }
    // Glow trong khe: cyan sáng lúc chạm rồi tắt dần, để lại khe tối.
    var glow = addPs(ground.transform, "Crack glow", mCrackGlow, -2); { var m = glow.main;
        m.startLifetime = 0.7f; m.startSize3D = true; m.startSizeX = 6.2f; m.startSizeY = 3.1f; m.startSizeZ = 1f; burst(glow, 0, 1);
        var sol = glow.sizeOverLifetime; sol.enabled = true; sol.size = curve(new[] { 0f, 0.05f, 1f }, new[] { 0.55f, 1f, 1f });
        var col = glow.colorOverLifetime; col.enabled = true;
        col.color = grad(new[] { (hex("#E8FFFF"), 0f), (hex("#5FE8FF"), 0.25f), (hex("#1C8FE0"), 1f) }, new[] { (1f, 0f), (0.9f, 0.3f), (0f, 1f) }); }
    // Vòng đồng hồ mờ trên sàn.
    var ring = addPs(ground.transform, "Clock ring", mRing, -1); { var m = ring.main;
        m.startDelay = 0.02f; m.startLifetime = 0.55f; m.startSize3D = true; m.startSizeX = 5.2f; m.startSizeY = 2.6f; m.startSizeZ = 1f; m.startColor = hex("#5FE8FF"); burst(ring, 0, 1);
        var sol = ring.sizeOverLifetime; sol.enabled = true; sol.size = curve(new[] { 0f, 0.4f, 1f }, new[] { 0.45f, 1f, 1.15f });
        var col = ring.colorOverLifetime; col.enabled = true; col.color = grad(white, new[] { (0.45f, 0f), (0.4f, 0.4f), (0f, 1f) }); }
    // Tia điện bò dọc vết nứt (dẹt theo sàn).
    var arcs = addPs(ground.transform, "Ground arcs", mArc, 2); { var m = arcs.main;
        m.duration = 0.35f; m.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.08f, 0.14f); m.startSize3D = true;
        m.startSizeX = new UnityEngine.ParticleSystem.MinMaxCurve(1.4f, 2.2f); m.startSizeY = new UnityEngine.ParticleSystem.MinMaxCurve(0.7f, 1.1f); m.startSizeZ = 1f; m.maxParticles = 12;
        var em = arcs.emission; em.rateOverTime = 26f; burst(arcs, 0, 3);
        var sh = arcs.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Box; sh.scale = new UnityEngine.Vector3(4.6f, 1.0f, 0f);
        randomTile2x2(arcs);
        var col = arcs.colorOverLifetime; col.enabled = true; col.color = grad(white, new[] { (1f, 0f), (1f, 0.5f), (0f, 1f) }); }
    // Bụi lăn ra theo elip trên sàn.
    var dust = addPs(ground.transform, "Floor dust", mDust, 4); { var m = dust.main;
        m.startDelay = 0.03f; m.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.6f, 0.85f); m.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(2.2f, 3.4f);
        m.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(1.2f, 1.8f); m.maxParticles = 12; burst(dust, 0, 9);
        var sh = dust.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; sh.radius = 0.9f; sh.radiusThickness = 0f; sh.scale = new UnityEngine.Vector3(1f, 0.45f, 1f);
        var lv = dust.limitVelocityOverLifetime; lv.enabled = true; lv.limit = 0.3f; lv.dampen = 0.12f;
        var sol = dust.sizeOverLifetime; sol.enabled = true; sol.size = curve(new[] { 0f, 1f }, new[] { 0.6f, 1.2f });
        randomTile2x2(dust);
        var col = dust.colorOverLifetime; col.enabled = true; col.color = grad(white, new[] { (0f, 0f), (1f, 0.08f), (0.85f, 0.45f), (0f, 1f) });
        dust.transform.localPosition = new UnityEngine.Vector3(0f, 0.35f, 0f); }
    // Đá vụn màu sàn văng lên rồi rơi.
    var debris = addPs(ground.transform, "Debris", mDebris, 5); { var m = debris.main;
        m.startDelay = 0.01f; m.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.55f, 0.8f); m.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(5f, 8.5f);
        m.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.45f, 0.85f); m.gravityModifier = 2.8f; m.maxParticles = 12; m.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 6.28f); burst(debris, 0, 9);
        var sh = debris.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone; sh.angle = 50f; sh.radius = 0.6f; sh.rotation = new UnityEngine.Vector3(-90f, 0f, 0f);
        var rot = debris.rotationOverLifetime; rot.enabled = true; rot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-7f, 7f);
        randomTile2x2(debris);
        var col = debris.colorOverLifetime; col.enabled = true; col.color = grad(white, new[] { (1f, 0f), (1f, 0.8f), (0f, 1f) });
        debris.transform.localPosition = new UnityEngine.Vector3(0f, 0.2f, 0f); }
    // Chớp chạm rất ngắn.
    var flash = addPs(ground.transform, "Contact flash", addTpl, 3); { var m = flash.main;
        m.startLifetime = 0.08f; m.startSize3D = true; m.startSizeX = 2.6f; m.startSizeY = 1.2f; m.startSizeZ = 1f; m.startColor = hex("#BFF6FF"); burst(flash, 0, 1);
        var col = flash.colorOverLifetime; col.enabled = true; col.color = grad(white, new[] { (0.9f, 0f), (0f, 1f) }); }
}
var groundPath = Out + "Chop4_Ground_Chrono.prefab";
UnityEditor.PrefabUtility.SaveAsPrefabAsset(ground, groundPath);
UnityEngine.Object.DestroyImmediate(ground);
var groundPf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(groundPath);

// ---------- Data: thay Chop3_Ground bằng Chop4_Ground ----------
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_Chrono.asset");
var step = w.attackA.steps.Find(s => s.animationName == "sword_attacks_1");
foreach (var e in step.vfxEvents)
    if (e.vfxPrefab != null && (e.vfxPrefab.name.StartsWith("Chop3_Ground") || e.vfxPrefab.name.StartsWith("Chop4_Ground")))
    { e.vfxPrefab = groundPf; e.offset = new UnityEngine.Vector3(-2.2f, 0f, 0f); e.localScale = UnityEngine.Vector3.one; e.localRotation = UnityEngine.Vector3.zero; }
UnityEditor.EditorUtility.SetDirty(w);
UnityEditor.AssetDatabase.SaveAssets();
foreach (var e in step.vfxEvents) log.AppendLine(e.vfxPrefab.name + " d=" + e.delay + " off=" + e.offset);
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\chop6_build.txt", log.ToString());
return "ok";
