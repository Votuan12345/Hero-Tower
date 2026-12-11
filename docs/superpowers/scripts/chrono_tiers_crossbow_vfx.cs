// Nỏ Chrono (Weapon_Crossbow_Chrono): mũi tên ten.png + VFX cung băng đổi sang tông Chrono + vòng rune đồng hồ / sao vàng.
// Spec 2026-12-11-chrono-knight-tiers.md bước 3. Rerun = dựng lại toàn bộ trong Particle System/Crossbow, data trỏ lại theo Weapon_Bow_1.
var CK = "Assets/_Game/Model_Spine/Character/Chrono Knight/";
var O = CK + "Particle System/Crossbow/";
var ACC = "Assets/_Game/Texture/VFX/Hero/ChronoKnight/Tiers/";
var TIERS = CK + "Particle System/Sword/Tiers/";
var log = new System.Text.StringBuilder();
const float BoltCenter = 2.22f; // nửa chiều dài ten.png (444px): đuôi tên nằm ở bone arrow (dây nỏ)
if (!UnityEditor.AssetDatabase.IsValidFolder(O.TrimEnd('/'))) UnityEditor.AssetDatabase.CreateFolder(CK + "Particle System", "Crossbow");

System.Func<UnityEngine.Color, UnityEngine.Color> mapColor = c =>
{
    UnityEngine.Color.RGBToHSV(c, out var h, out var s, out var v);
    float d = UnityEngine.Mathf.Repeat(h * 360f - 220f + 180f, 360f) - 180f;
    h = (186f + d * 0.5f) / 360f;
    var o = UnityEngine.Color.HSVToRGB(UnityEngine.Mathf.Repeat(h, 1f), s, v, true); o.a = c.a; return o;
};
System.Func<UnityEngine.Gradient, UnityEngine.Gradient> mapGrad = g =>
{
    var keys = g.colorKeys;
    for (int i = 0; i < keys.Length; i++) keys[i].color = mapColor(keys[i].color);
    var n = new UnityEngine.Gradient(); n.mode = g.mode; n.SetKeys(keys, g.alphaKeys); return n;
};
System.Func<UnityEngine.ParticleSystem.MinMaxGradient, UnityEngine.ParticleSystem.MinMaxGradient> mapMM = m =>
{
    switch (m.mode)
    {
        case UnityEngine.ParticleSystemGradientMode.Color: return new UnityEngine.ParticleSystem.MinMaxGradient(mapColor(m.color));
        case UnityEngine.ParticleSystemGradientMode.TwoColors: return new UnityEngine.ParticleSystem.MinMaxGradient(mapColor(m.colorMin), mapColor(m.colorMax));
        case UnityEngine.ParticleSystemGradientMode.Gradient: return new UnityEngine.ParticleSystem.MinMaxGradient(mapGrad(m.gradient));
        case UnityEngine.ParticleSystemGradientMode.TwoGradients: return new UnityEngine.ParticleSystem.MinMaxGradient(mapGrad(m.gradientMin), mapGrad(m.gradientMax));
        default: return m;
    }
};
System.Action<UnityEngine.GameObject> recolor = root =>
{
    foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var main = ps.main; main.startColor = mapMM(main.startColor);
        var col = ps.colorOverLifetime; if (col.enabled) col.color = mapMM(col.color);
    }
};

// material
UnityEngine.Material copyMat(string src, string dst, string tex)
{
    UnityEditor.AssetDatabase.DeleteAsset(dst);
    UnityEditor.AssetDatabase.CopyAsset(src, dst);
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(dst);
    m.mainTexture = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(tex.StartsWith("Assets/") ? tex : ACC + tex);
    m.mainTextureScale = UnityEngine.Vector2.one; m.mainTextureOffset = UnityEngine.Vector2.zero;
    UnityEditor.EditorUtility.SetDirty(m);
    return m;
}
var matRing = copyMat(CK + "Particle System/Sword/Materials/M_chrono_debris_2x2.mat", O + "M_chrono_rune_ring.mat", "chrono_clock_rune_ring.png");
var matTwinkle = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(TIERS + "M_chrono_twinkle_add.mat");
// lớp phụ mũi tên dùng alpha blend để giữ màu tím/vàng trên nền map sáng
var DEBRIS = CK + "Particle System/Sword/Materials/M_chrono_debris_2x2.mat";
var matBoltTrail = copyMat(DEBRIS, O + "M_chrono_bolt_trail.mat", "chrono_bolt_streak.png");
var matBoltSpark = copyMat(DEBRIS, O + "M_chrono_bolt_spark.mat", "chrono_twinkle.png");
var matBoltAura = copyMat(DEBRIS, O + "M_chrono_bolt_aura.mat", "Assets/Epic Toon FX/Textures/glow1.png");
var matBoltGlowAdd = copyMat(TIERS + "M_chrono_twinkle_add.mat", O + "M_chrono_bolt_glow_add.mat", "Assets/Epic Toon FX/Textures/glow1.png");
var matBoltCoreAdd = copyMat(TIERS + "M_chrono_twinkle_add.mat", O + "M_chrono_bolt_core_add.mat", "chrono_bolt_streak.png");
var matCrystal = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(TIERS + "M_chrono_shard_crystal.mat");
var boltSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(CK + "ten.png");

UnityEngine.ParticleSystem addPs(UnityEngine.GameObject parent, string name, UnityEngine.Material mat, bool world)
{
    var go = new UnityEngine.GameObject(name);
    go.transform.SetParent(parent.transform, false);
    var ps = go.AddComponent<UnityEngine.ParticleSystem>();
    ps.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.sharedMaterial = mat; r.renderMode = UnityEngine.ParticleSystemRenderMode.Billboard; r.sortingLayerName = "VFX";
    var main = ps.main;
    main.loop = false; main.playOnAwake = true; main.duration = 0.8f;
    main.simulationSpace = world ? UnityEngine.ParticleSystemSimulationSpace.World : UnityEngine.ParticleSystemSimulationSpace.Local;
    main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    var em = ps.emission; em.rateOverTime = 0;
    var sh = ps.shape; sh.enabled = false;
    return ps;
}

// lớp phụ khi trúng: vòng rune đồng hồ bung ra + sao vàng + vài mảnh pha lê cyan
void addHitAccent(UnityEngine.GameObject root, float k)
{
    var ring = addPs(root, "Accent_RuneRing", matRing, false);
    var m = ring.main; m.startLifetime = 0.35f; m.startSpeed = 0f; m.startSize = 2.2f * k; m.startRotation = 0f;
    m.startColor = new UnityEngine.Color(0.80f, 0.70f, 1f, 1f);
    var e = ring.emission; e.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)1) });
    var sol = ring.sizeOverLifetime; sol.enabled = true;
    sol.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0, 0.35f, 0, 4f), new UnityEngine.Keyframe(0.4f, 1f), new UnityEngine.Keyframe(1, 1.15f)));
    var rot = ring.rotationOverLifetime; rot.enabled = true; rot.z = -3f;
    var col = ring.colorOverLifetime; col.enabled = true;
    var g = new UnityEngine.Gradient(); g.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1) },
                                                  new[] { new UnityEngine.GradientAlphaKey(1, 0), new UnityEngine.GradientAlphaKey(0.9f, 0.5f), new UnityEngine.GradientAlphaKey(0, 1) });
    col.color = g;
    ring.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingOrder = 3;

    var tw = addPs(root, "Accent_Twinkle", matTwinkle, true);
    var tm = tw.main; tm.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.25f, 0.45f);
    tm.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(1.5f * k, 3.5f * k); tm.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.6f * k, 1.1f * k);
    tm.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(new UnityEngine.Color(1f, 0.85f, 0.35f), new UnityEngine.Color(1f, 0.96f, 0.75f));
    var te = tw.emission; te.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)6) });
    var tsh = tw.shape; tsh.enabled = true; tsh.shapeType = UnityEngine.ParticleSystemShapeType.Sphere; tsh.radius = 0.6f * k;
    var tsol = tw.sizeOverLifetime; tsol.enabled = true;
    tsol.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0, 0), new UnityEngine.Keyframe(0.25f, 1), new UnityEngine.Keyframe(1, 0)));
    tw.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingOrder = 4;

    var sh = addPs(root, "Accent_Shards", matCrystal, true);
    var sm = sh.main; sm.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.4f, 0.6f);
    sm.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(3f * k, 6f * k); sm.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.5f * k, 0.9f * k);
    sm.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, UnityEngine.Mathf.PI * 2f); sm.gravityModifier = 1.4f;
    sm.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(new UnityEngine.Color(0.55f, 0.92f, 1f), new UnityEngine.Color(0.78f, 0.7f, 1f));
    var se = sh.emission; se.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)5) });
    var ssh = sh.shape; ssh.enabled = true; ssh.shapeType = UnityEngine.ParticleSystemShapeType.Sphere; ssh.radius = 0.4f * k;
    var srot = sh.rotationOverLifetime; srot.enabled = true; srot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-10f, 10f);
    var scol = sh.colorOverLifetime; scol.enabled = true; scol.color = g;
    var tsa = sh.textureSheetAnimation; tsa.enabled = true; tsa.numTilesX = 2; tsa.numTilesY = 2;
    tsa.animation = UnityEngine.ParticleSystemAnimationType.WholeSheet; tsa.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 0.999f); tsa.cycleCount = 1;
    sh.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingOrder = 2;
}

// mũi tên: sprite ten.png đúng kích thước gốc (ppu 100 = đơn vị Spine × 0.01), pivot giữa mũi tên, mũi nhọn ở +X.
// Lớp phụ (tông tím/vàng, tránh xanh trùng áo Chrono): aura quanh đầu pha lê (mọi bản), trail + hạt vàng (chỉ bản bay).
System.Action<UnityEngine.GameObject> recolorViolet = go =>
{
    System.Func<UnityEngine.Color, UnityEngine.Color> vi = c =>
    {
        UnityEngine.Color.RGBToHSV(c, out var h, out var sat, out var v);
        var o = UnityEngine.Color.HSVToRGB(0.76f, UnityEngine.Mathf.Max(sat, 0.35f), v, true); o.a = c.a; return o;
    };
    foreach (var ps in go.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var main = ps.main; var sc = main.startColor;
        if (sc.mode == UnityEngine.ParticleSystemGradientMode.Color) main.startColor = vi(sc.color);
        else if (sc.mode == UnityEngine.ParticleSystemGradientMode.TwoColors) main.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(vi(sc.colorMin), vi(sc.colorMax));
        var col = ps.colorOverLifetime;
        if (col.enabled && col.color.mode == UnityEngine.ParticleSystemGradientMode.Gradient)
        {
            var keys = col.color.gradient.colorKeys;
            for (int i = 0; i < keys.Length; i++) keys[i].color = vi(keys[i].color);
            var n = new UnityEngine.Gradient(); n.SetKeys(keys, col.color.gradient.alphaKeys); col.color = n;
        }
    }
};

void makeBolt(UnityEngine.GameObject root, float scale, bool fly)
{
    // bản bay giữ lớp gió xoắn (Wind) của mũi tên băng, đổi sang tím — tạo khối khi bay
    UnityEngine.Transform wind = null;
    if (fly)
    {
        foreach (var t in root.GetComponentsInChildren<UnityEngine.Transform>(true))
        {
            if (t.name != "Wind") continue;
            var inst = UnityEditor.PrefabUtility.GetOutermostPrefabInstanceRoot(t.gameObject);
            if (inst != null) UnityEditor.PrefabUtility.UnpackPrefabInstance(inst, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
            wind = t; break;
        }
        if (wind != null) { wind.SetParent(root.transform, true); wind.localPosition += new UnityEngine.Vector3(2.2f * scale, 0f, 0f); recolorViolet(wind.gameObject); }
    }
    for (int i = root.transform.childCount - 1; i >= 0; i--)
        if (root.transform.GetChild(i) != wind) UnityEngine.Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
    log.Append(root.name + (wind != null ? " wind ok; " : " no wind; "));
    var bolt = new UnityEngine.GameObject("Bolt");
    bolt.transform.SetParent(root.transform, false);
    var sr = bolt.AddComponent<UnityEngine.SpriteRenderer>();
    sr.sprite = boltSprite; sr.flipX = true; sr.sortingLayerName = "VFX"; sr.sortingOrder = 2;
    bolt.transform.localScale = UnityEngine.Vector3.one * scale;
    float len = boltSprite.bounds.size.x * scale;
    float k = fly ? scale : 0.7f;

    var aura = addPs(root, "Aura", matBoltAura, false);
    aura.transform.localPosition = new UnityEngine.Vector3(len * 0.5f - 0.35f * scale, 0f, 0f);
    var am = aura.main; am.loop = true; am.duration = 1f; am.startLifetime = 0.6f; am.startSpeed = 0f;
    am.startSize = 2.4f * k; am.maxParticles = 3; am.prewarm = true;
    am.startColor = new UnityEngine.Color(0.78f, 0.55f, 1f, 1f);
    var ae = aura.emission; ae.rateOverTime = 4f;
    var asol = aura.sizeOverLifetime; asol.enabled = true;
    asol.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0, 0.75f), new UnityEngine.Keyframe(0.5f, 1.1f), new UnityEngine.Keyframe(1, 0.85f)));
    var acol = aura.colorOverLifetime; acol.enabled = true;
    var ag = new UnityEngine.Gradient(); ag.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1) },
                                                    new[] { new UnityEngine.GradientAlphaKey(0, 0), new UnityEngine.GradientAlphaKey(1, 0.4f), new UnityEngine.GradientAlphaKey(0, 1) });
    acol.color = ag;
    aura.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingOrder = 1;
    if (!fly) return;

    // glow additive ôm cả thân tên, nằm dưới sprite để mũi tên vẫn sắc nét
    var glow = addPs(root, "ShaftGlow", matBoltGlowAdd, false);
    glow.transform.localPosition = new UnityEngine.Vector3(len * 0.1f, 0f, 0f);
    var gm = glow.main; gm.loop = true; gm.duration = 1f; gm.startLifetime = 1f; gm.startSpeed = 0f; gm.maxParticles = 1; gm.prewarm = true;
    gm.startSize3D = true; gm.startSizeX = len * 1.35f; gm.startSizeY = 1.3f * scale; gm.startSizeZ = 1f;
    gm.startColor = new UnityEngine.Color(0.62f, 0.42f, 1f, 1f);
    var ge = glow.emission; ge.rateOverTime = 1f;
    var gr = glow.GetComponent<UnityEngine.ParticleSystemRenderer>(); gr.alignment = UnityEngine.ParticleSystemRenderSpace.Local; gr.sortingOrder = 0;

    // trail: 1 hạt kéo dài sau đuôi, quay theo mũi tên (alignment Local)
    float trailLen = len * 1.3f;
    var tr = addPs(root, "Trail", matBoltTrail, false);
    tr.transform.localPosition = new UnityEngine.Vector3(-len * 0.5f - trailLen * 0.5f + 1.1f * scale, 0f, 0f);
    var tm = tr.main; tm.loop = true; tm.duration = 1f; tm.startLifetime = 1f; tm.startSpeed = 0f; tm.maxParticles = 1; tm.prewarm = true;
    tm.startSize3D = true; tm.startSizeX = trailLen; tm.startSizeY = 1.5f * scale; tm.startSizeZ = 1f;
    tm.startColor = new UnityEngine.Color(0.82f, 0.66f, 1f, 1f);
    var te = tr.emission; te.rateOverTime = 1f;
    var trr = tr.GetComponent<UnityEngine.ParticleSystemRenderer>(); trr.alignment = UnityEngine.ParticleSystemRenderSpace.Local; trr.sortingOrder = -1;

    var core = addPs(root, "TrailCore", matBoltCoreAdd, false);
    float coreLen = trailLen * 0.8f;
    core.transform.localPosition = new UnityEngine.Vector3(-len * 0.5f - coreLen * 0.5f + 1.1f * scale, 0f, 0f);
    var cm = core.main; cm.loop = true; cm.duration = 1f; cm.startLifetime = 1f; cm.startSpeed = 0f; cm.maxParticles = 1; cm.prewarm = true;
    cm.startSize3D = true; cm.startSizeX = coreLen; cm.startSizeY = 0.45f * scale; cm.startSizeZ = 1f;
    cm.startColor = new UnityEngine.Color(1f, 0.95f, 1f, 1f);
    var ce = core.emission; ce.rateOverTime = 1f;
    var cr = core.GetComponent<UnityEngine.ParticleSystemRenderer>(); cr.alignment = UnityEngine.ParticleSystemRenderSpace.Local; cr.sortingOrder = 0;

    // vòng rune đồng hồ để lại theo đường bay
    var rr = addPs(root, "RuneTrail", matRing, true);
    rr.transform.localPosition = new UnityEngine.Vector3(-len * 0.45f, 0f, 0f);
    var rm = rr.main; rm.loop = true; rm.duration = 1f; rm.startLifetime = 0.42f; rm.startSpeed = 0f; rm.maxParticles = 12;
    rm.startSize = 1.6f * scale; rm.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, UnityEngine.Mathf.PI * 2f);
    rm.startColor = new UnityEngine.Color(0.76f, 0.58f, 1f, 1f);
    var re = rr.emission; re.rateOverTime = 0f; re.rateOverDistance = 0.32f / scale;
    var rsol = rr.sizeOverLifetime; rsol.enabled = true;
    rsol.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0, 0.5f), new UnityEngine.Keyframe(1, 1.25f)));
    var rrot = rr.rotationOverLifetime; rrot.enabled = true; rrot.z = -4f;
    var rcol = rr.colorOverLifetime; rcol.enabled = true;
    var rg = new UnityEngine.Gradient(); rg.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1) },
                                                    new[] { new UnityEngine.GradientAlphaKey(1, 0), new UnityEngine.GradientAlphaKey(0, 1) });
    rcol.color = rg;
    rr.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingOrder = -2;

    // hạt vàng rơi theo đường bay
    var sp = addPs(root, "Sparks", matBoltSpark, true);
    sp.transform.localPosition = new UnityEngine.Vector3(-len * 0.3f, 0f, 0f);
    var sm = sp.main; sm.loop = true; sm.duration = 1f;
    sm.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.2f, 0.32f);
    sm.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(0.3f, 1.2f);
    sm.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.6f * scale, 1.1f * scale);
    sm.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(new UnityEngine.Color(1f, 0.82f, 0.3f), new UnityEngine.Color(1f, 0.93f, 0.6f));
    sm.maxParticles = 30;
    var se = sp.emission; se.rateOverTime = 0f; se.rateOverDistance = 1.8f * scale;
    var ssh = sp.shape; ssh.enabled = true; ssh.shapeType = UnityEngine.ParticleSystemShapeType.Sphere; ssh.radius = 0.25f * scale;
    var ssol = sp.sizeOverLifetime; ssol.enabled = true;
    ssol.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0, 0), new UnityEngine.Keyframe(0.3f, 1), new UnityEngine.Keyframe(1, 0)));
    sp.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingOrder = 3;
}

void addReleaseAccent(UnityEngine.GameObject root)
{
    var ring = addPs(root, "Accent_RuneRing", matRing, false);
    var m = ring.main; m.startLifetime = 0.3f; m.startSpeed = 0f; m.startSize = 0.9f;
    m.startColor = new UnityEngine.Color(0.86f, 0.74f, 1f, 1f);
    var e = ring.emission; e.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)1) });
    var sol = ring.sizeOverLifetime; sol.enabled = true;
    sol.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0, 0.3f, 0, 4f), new UnityEngine.Keyframe(0.45f, 1f), new UnityEngine.Keyframe(1, 1.2f)));
    var rot = ring.rotationOverLifetime; rot.enabled = true; rot.z = 5f;
    var col = ring.colorOverLifetime; col.enabled = true;
    var g = new UnityEngine.Gradient(); g.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1) },
                                                  new[] { new UnityEngine.GradientAlphaKey(1, 0), new UnityEngine.GradientAlphaKey(0, 1) });
    col.color = g;
    ring.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingOrder = 3;

    var tw = addPs(root, "Accent_Twinkle", matTwinkle, false);
    var tm = tw.main; tm.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.2f, 0.35f);
    tm.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(1.2f, 2.6f); tm.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.3f, 0.55f);
    tm.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(new UnityEngine.Color(1f, 0.82f, 0.3f), new UnityEngine.Color(1f, 0.95f, 0.7f));
    var te = tw.emission; te.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)9) });
    var tsh = tw.shape; tsh.enabled = true; tsh.shapeType = UnityEngine.ParticleSystemShapeType.Sphere; tsh.radius = 0.15f;
    var tsol = tw.sizeOverLifetime; tsol.enabled = true;
    tsol.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0, 0), new UnityEngine.Keyframe(0.25f, 1), new UnityEngine.Keyframe(1, 0)));
    tw.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingOrder = 4;
}

var remap = new System.Collections.Generic.Dictionary<string, string>();
UnityEngine.GameObject build(string src, string name, System.Action<UnityEngine.GameObject> edit)
{
    var dst = O + name + ".prefab";
    // ghi đè nội dung, giữ .meta cũ → GUID không đổi, ref gán tay trong Inspector không bị mất
    if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(dst) != null)
    {
        System.IO.File.Copy(src, dst, true);
        UnityEditor.AssetDatabase.ImportAsset(dst, UnityEditor.ImportAssetOptions.ForceUpdate);
    }
    else if (!UnityEditor.AssetDatabase.CopyAsset(src, dst)) throw new System.Exception("copy " + src);
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(dst);
    try { edit(root); UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, dst); }
    finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
    remap[src] = dst;
    return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(dst);
}

const string AR = "Assets/_Game/Prefabs/Arrow/";
const string BW = "Assets/_Game/Prefabs/Particle/Combat/Player/Bow/";
build(AR + "Ice_ProjectileIdle.prefab", "Chrono_BoltIdle", r => makeBolt(r, 1f, false));
build(AR + "Ice_ProjectileFly.prefab", "Chrono_BoltFly", r => makeBolt(r, 1f, true));
build(AR + "Ice_ProjectileFly_Final.prefab", "Chrono_BoltFly_Final", r => makeBolt(r, 1.3f, true));
build(BW + "Ice/IceHit.prefab", "Chrono_BoltHit", r => { recolor(r); addHitAccent(r, 1f); });
build(BW + "Ice/Ice_FinalHit.prefab", "Chrono_BoltFinalHit", r => { recolor(r); addHitAccent(r, 1.6f); });
var releaseGo = build(BW + "Light/LightShockWave.prefab", "Chrono_BoltRelease", r => { recolor(r); addReleaseAccent(r); });
UnityEditor.AssetDatabase.DeleteAsset(O + "Chrono_BoltTrails.prefab");
remap[BW + "Light/Light Trails.prefab"] = null; // trail xanh trên người trùng màu Chrono → bỏ (event để trống = runtime bỏ qua)

// data: ref theo Weapon_Bow_1 (nỏ là bản copy của nó, cùng propertyPath)
var src1 = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath("Assets/_Game/Data/Configs/Hero/Hero_Default/Weapon_Data/Weapon_Bow_1.asset"));
var so = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Crossbow_Chrono.asset"));
var it = src1.GetIterator(); int count = 0;
while (it.Next(true))
{
    if (it.propertyType != UnityEditor.SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
    var p = UnityEditor.AssetDatabase.GetAssetPath(it.objectReferenceValue);
    if (!remap.TryGetValue(p, out var np)) continue;
    var target = so.FindProperty(it.propertyPath);
    if (target == null) { log.Append("MISSING " + it.propertyPath + "; "); continue; }
    var go = np != null ? UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(np) : null;
    target.objectReferenceValue = go == null ? null : it.objectReferenceValue is UnityEngine.Component c ? (UnityEngine.Object)go.GetComponent(c.GetType()) : go;
    count++;
}
var cit = so.GetIterator();
while (cit.Next(true))
{
    if (cit.propertyType != UnityEditor.SerializedPropertyType.ObjectReference || !cit.propertyPath.EndsWith(".vfxPrefab")) continue;
    if (cit.propertyPath.Contains("eleaseVfxEvents")) { cit.objectReferenceValue = releaseGo; count++; }
}
// nỏ dùng anim cung (event arrow_release), phóng từ tư thế lắp tên — prefab Chrono mặc định cấu hình cho súng
so.FindProperty("releaseEventOverride").stringValue = "arrow_release";
so.FindProperty("launchOrigin").intValue = (int)HeroTower.Entities.BowLaunchOrigin.NockedArrow;
foreach (var tp in new[] { "idleArrowTransform", "flyArrowTransform" })
{
    var t = so.FindProperty(tp);
    t.FindPropertyRelative("localPosition").vector3Value = new UnityEngine.Vector3(BoltCenter, 0f, 0f);
    t.FindPropertyRelative("localRotation").vector3Value = UnityEngine.Vector3.zero;
    t.FindPropertyRelative("localScale").vector3Value = UnityEngine.Vector3.one;
}
so.ApplyModifiedPropertiesWithoutUndo();
log.Append("refs " + count + "; ");
UnityEditor.AssetDatabase.SaveAssets();
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\s\405071078441\scratchpad\crossbow_vfx.txt", log.ToString());
return log.ToString();
