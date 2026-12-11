// VFX kiếm Chrono bậc 2 (tím hồng) / 3 (băng + vàng). Spec 2026-12-11-chrono-knight-tiers.md bước 2.
// Rerun = dựng lại prefab/material trong Sword/Tiers (xoá bản cũ rồi copy lại), data trỏ lại theo tên.

const string CK = "Assets/_Game/Model_Spine/Character/Chrono Knight/";
const string SW = CK + "Particle System/Sword/";
const string T = SW + "Tiers/";
const string ACC = "Assets/_Game/Texture/VFX/Hero/ChronoKnight/Tiers/";
const string D = "Assets/_Game/Data/Configs/Hero/ChronoKnight/";
var log = new System.Text.StringBuilder();

// --- import texture ---
UnityEditor.AssetDatabase.Refresh();
foreach (var tag in new[] { "T2", "T3" })
    foreach (var n in new[] { "eff_sword_attacks_1", "eff_sword_attacks_3" })
    {
        var src = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(CK + n + ".png");
        var dst = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(T + n + "_" + tag + ".png");
        var s = new UnityEditor.TextureImporterSettings(); src.ReadTextureSettings(s); dst.SetTextureSettings(s);
        foreach (var plat in new[] { "Android", "iPhone", "Standalone" }) { var ps = src.GetPlatformTextureSettings(plat); ps.name = plat; dst.SetPlatformTextureSettings(ps); }
        dst.SaveAndReimport();
    }
foreach (var n in new[] { "chrono_shard_crystal_2x2", "chrono_shard_ice_2x2", "chrono_twinkle", "chrono_clock_rune_ring", "chrono_bolt_streak" })
{
    var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(ACC + n + ".png");
    ti.textureType = UnityEditor.TextureImporterType.Default; ti.alphaIsTransparency = true; ti.mipmapEnabled = false;
    ti.wrapMode = UnityEngine.TextureWrapMode.Clamp; ti.maxTextureSize = 512; ti.sRGBTexture = true;
    ti.SaveAndReimport();
}

System.Func<UnityEngine.Color, int, UnityEngine.Color> mapColor = (c, tier) =>
{
    UnityEngine.Color.RGBToHSV(c, out var h, out var s, out var v);
    if (tier == 2) { h = (h * 360f + 70f) / 360f; s = UnityEngine.Mathf.Min(1f, s * 1.05f); }
    else { float d = UnityEngine.Mathf.Repeat(h * 360f - 210f + 180f, 360f) - 180f; h = (198f + d * 0.3f) / 360f; s *= 0.72f; }
    var o = UnityEngine.Color.HSVToRGB(UnityEngine.Mathf.Repeat(h, 1f), s, v, true); o.a = c.a; return o;
};
System.Func<UnityEngine.Gradient, int, UnityEngine.Gradient> mapGrad = (g, tier) =>
{
    var keys = g.colorKeys;
    for (int i = 0; i < keys.Length; i++) keys[i].color = mapColor(keys[i].color, tier);
    var n = new UnityEngine.Gradient(); n.mode = g.mode; n.SetKeys(keys, g.alphaKeys); return n;
};
System.Func<UnityEngine.ParticleSystem.MinMaxGradient, int, UnityEngine.ParticleSystem.MinMaxGradient> mapMM = (m, tier) =>
{
    switch (m.mode)
    {
        case UnityEngine.ParticleSystemGradientMode.Color: return new UnityEngine.ParticleSystem.MinMaxGradient(mapColor(m.color, tier));
        case UnityEngine.ParticleSystemGradientMode.TwoColors: return new UnityEngine.ParticleSystem.MinMaxGradient(mapColor(m.colorMin, tier), mapColor(m.colorMax, tier));
        case UnityEngine.ParticleSystemGradientMode.Gradient: return new UnityEngine.ParticleSystem.MinMaxGradient(mapGrad(m.gradient, tier));
        case UnityEngine.ParticleSystemGradientMode.TwoGradients: return new UnityEngine.ParticleSystem.MinMaxGradient(mapGrad(m.gradientMin, tier), mapGrad(m.gradientMax, tier));
        default: return m;
    }
};

System.Func<string, string, UnityEngine.Material> copyMat = (src, dst) =>
{
    UnityEditor.AssetDatabase.DeleteAsset(dst);
    if (!UnityEditor.AssetDatabase.CopyAsset(src, dst)) throw new System.Exception("copy mat " + src);
    return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(dst);
};
var matCrystal = copyMat(SW + "Materials/M_chrono_debris_2x2.mat", T + "M_chrono_shard_crystal.mat");
matCrystal.mainTexture = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(ACC + "chrono_shard_crystal_2x2.png");
var matIce = copyMat(SW + "Materials/M_chrono_debris_2x2.mat", T + "M_chrono_shard_ice.mat");
matIce.mainTexture = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(ACC + "chrono_shard_ice_2x2.png");
var matTwinkle = copyMat(SW + "Materials/M_chrono_ground_crack_glow_add.mat", T + "M_chrono_twinkle_add.mat");
matTwinkle.mainTexture = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(ACC + "chrono_twinkle.png");
foreach (var m in new[] { matCrystal, matIce, matTwinkle }) { m.mainTextureScale = UnityEngine.Vector2.one; m.mainTextureOffset = UnityEngine.Vector2.zero; UnityEditor.EditorUtility.SetDirty(m); }

System.Func<UnityEngine.GameObject, string, UnityEngine.Material, UnityEngine.ParticleSystem> addPs = (parent, name, mat) =>
{
    var go = new UnityEngine.GameObject(name);
    go.transform.SetParent(parent.transform, false);
    var ps = go.AddComponent<UnityEngine.ParticleSystem>();
    ps.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.sharedMaterial = mat; r.renderMode = UnityEngine.ParticleSystemRenderMode.Billboard; r.sortingLayerName = "VFX";
    var main = ps.main;
    main.loop = false; main.playOnAwake = true; main.duration = 0.8f;
    main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World; main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    main.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, UnityEngine.Mathf.PI * 2f); main.maxParticles = 40;
    var em = ps.emission; em.rateOverTime = 0;
    var sh = ps.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Sphere;
    return ps;
};

// tier 2: pha lê tím + sao trắng hồng; tier 3: mảnh băng + sao vàng
System.Action<UnityEngine.GameObject, int, bool> addAccent = (root, tier, big) =>
{
    float k = big ? 1.5f : 1f;
    var shards = addPs(root, "Accent_Shards", tier == 2 ? matCrystal : matIce);
    var m = shards.main;
    m.startDelay = 0.1f; m.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.45f, 0.7f);
    m.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(5f * k, 10f * k); m.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.9f * k, 1.6f * k);
    m.gravityModifier = 1.6f;
    m.startColor = tier == 2 ? new UnityEngine.ParticleSystem.MinMaxGradient(new UnityEngine.Color(1f, 0.48f, 0.94f), new UnityEngine.Color(0.72f, 0.55f, 1f))
                             : new UnityEngine.ParticleSystem.MinMaxGradient(new UnityEngine.Color(0.78f, 0.96f, 1f), new UnityEngine.Color(0.52f, 0.86f, 1f));
    var e = shards.emission; e.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)(big ? 12 : 8)) });
    var sh = shards.shape; sh.radius = 1.2f * k;
    var rot = shards.rotationOverLifetime; rot.enabled = true; rot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-12f, 12f);
    var sol = shards.sizeOverLifetime; sol.enabled = true; sol.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.Linear(0, 1, 1, 0.55f));
    var col = shards.colorOverLifetime; col.enabled = true;
    var g = new UnityEngine.Gradient(); g.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1) },
                                      new[] { new UnityEngine.GradientAlphaKey(1, 0), new UnityEngine.GradientAlphaKey(1, 0.6f), new UnityEngine.GradientAlphaKey(0, 1) });
    col.color = g;
    var tsa = shards.textureSheetAnimation; tsa.enabled = true; tsa.numTilesX = 2; tsa.numTilesY = 2;
    tsa.animation = UnityEngine.ParticleSystemAnimationType.WholeSheet; tsa.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 0.999f); tsa.cycleCount = 1;
    shards.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingOrder = 2;

    var tw = addPs(root, "Accent_Twinkle", matTwinkle);
    var tm = tw.main;
    tm.startDelay = 0.08f; tm.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.25f, 0.45f);
    tm.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(1.5f * k, 4f * k); tm.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(1.0f * k, 1.8f * k);
    tm.startRotation = 0f;
    tm.startColor = tier == 2 ? new UnityEngine.ParticleSystem.MinMaxGradient(new UnityEngine.Color(1f, 0.9f, 1f), new UnityEngine.Color(1f, 0.6f, 0.96f))
                              : new UnityEngine.ParticleSystem.MinMaxGradient(new UnityEngine.Color(1f, 0.85f, 0.35f), new UnityEngine.Color(1f, 0.96f, 0.75f));
    var te = tw.emission; te.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)(big ? 9 : 6)) });
    var tsh = tw.shape; tsh.radius = 1.4f * k;
    var tsol = tw.sizeOverLifetime; tsol.enabled = true;
    tsol.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0, 0), new UnityEngine.Keyframe(0.25f, 1), new UnityEngine.Keyframe(1, 0)));
    tw.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingOrder = 3;
};

var remap = new System.Collections.Generic.Dictionary<string, string>[] { null, null, new(), new() };
System.Func<string, string, int, UnityEngine.GameObject> copyPrefab = (src, name, tier) =>
{
    var dst = T + name + "_T" + tier + ".prefab";
    UnityEditor.AssetDatabase.DeleteAsset(dst);
    if (!UnityEditor.AssetDatabase.CopyAsset(src, dst)) throw new System.Exception("copy prefab " + src);
    remap[tier][src] = dst;
    return null;
};

foreach (var tier in new[] { 2, 3 })
{
    // flipbook A: đổi texture + lớp phụ
    foreach (var fb in new[] { ("eff_sword_attacks_1", SW + "AttackFlipbooks/eff_sword_attacks_1.prefab", SW + "AttackFlipbooks/eff_sword_attacks_1.mat", false),
                               ("Chrono_Attack3", SW + "AttackFlipbooks/Chrono_Attack3.prefab", SW + "AttackFlipbooks/Chrono_Attack3_RevealPreview.mat", true) })
    {
        copyPrefab(fb.Item2, fb.Item1, tier);
        var mat = copyMat(fb.Item3, T + fb.Item1 + "_T" + tier + ".mat");
        var texName = fb.Item1 == "Chrono_Attack3" ? "eff_sword_attacks_3" : "eff_sword_attacks_1";
        mat.SetTexture("_MainTex", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(T + texName + "_T" + tier + ".png"));
        UnityEditor.EditorUtility.SetDirty(mat);
        var path = T + fb.Item1 + "_T" + tier + ".prefab";
        var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
        try
        {
            root.GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial = mat;
            addAccent(root, tier, fb.Item4);
            UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
    }
    // Shafts + Flash: chỉ đổi màu
    foreach (var cp in new[] { ("Shafts", "Assets/_Game/Prefabs/Particle/Combat/Shafts Streched DarkBlue Variant.prefab"),
                               ("Flash", "Assets/_Game/Prefabs/Particle/Combat/Player/Sword/FlashDarkBlue Variant.prefab") })
    {
        copyPrefab(cp.Item2, cp.Item1, tier);
        var path = T + cp.Item1 + "_T" + tier + ".prefab";
        var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
        try
        {
            foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
            {
                var main = ps.main; main.startColor = mapMM(main.startColor, tier);
                var col = ps.colorOverLifetime; if (col.enabled) col.color = mapMM(col.color, tier);
            }
            UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
    }

    // data: đọc ref từ asset bậc 1 (bậc 2/3 là bản copy, cùng propertyPath) vì prefab Tiers đổi GUID mỗi lần chạy lại
    var src1 = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(D + "Weapon_Sword_Chrono.asset"));
    var so = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(D + "Weapon_Sword_Chrono_" + tier + ".asset"));
    var it = src1.GetIterator(); int count = 0;
    while (it.Next(true))
    {
        if (it.propertyType != UnityEditor.SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
        var p = UnityEditor.AssetDatabase.GetAssetPath(it.objectReferenceValue);
        if (!remap[tier].TryGetValue(p, out var np)) continue;
        var target = so.FindProperty(it.propertyPath);
        if (target == null) { log.Append("MISSING " + it.propertyPath + "; "); continue; }
        target.objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(np); count++;
    }
    so.ApplyModifiedPropertiesWithoutUndo();
    log.Append("tier" + tier + " refs " + count + "; ");
}

UnityEditor.AssetDatabase.SaveAssets();
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\s\405071078441\scratchpad\sword_vfx.txt", log.ToString());
return log.ToString();
