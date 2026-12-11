// Shadow Prince bậc 2/3 — VFX đổi màu. Texture đã đổi màu bằng shadow_tiers_recolor_tex.py.
// Lưỡi hái: Particle Systems/Tiers/<vfx>_T2/_T3 (T2 xanh hồn ma, T3 xanh + vàng). Quả cầu: Vfx/Tiers/<vfx>_T2/_T3 (tím-lam; T3 = T2 + lớp phụ ở shadow_tiers_accents.cs).
// Prefab ghi đè tại chỗ (giữ GUID) từ bản bậc 1 → mất lớp phụ: chạy shadow_tiers_accents.cs SAU script này.
// Data bậc 2/3 trỏ theo propertyPath của bậc 1 (bí ngô giữ nguyên, bậc 3 đổi ở script accents).
const string D = "Assets/_Game/Data/Configs/Hero/ShadowPrince/";
const string SPS = "Assets/_Game/Model_Spine/Character/Shadow Prince/Particle Systems/";
const string SO = SPS + "Tiers/";
const string VFX = "Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Vfx/";
const string VO = VFX + "Tiers/";
const string MAT = "Assets/_Game/Materials/Particle/ShadowPrince/";
const string MO = MAT + "Tiers/";
const string TEX = "Assets/_Game/Texture/VFX/Hero/ShadowPrince/";
const string TO = TEX + "Tiers/";
var log = new System.Text.StringBuilder();
UnityEditor.AssetDatabase.Refresh();
if (!UnityEditor.AssetDatabase.IsValidFolder(VO.TrimEnd('/'))) UnityEditor.AssetDatabase.CreateFolder(VFX.TrimEnd('/'), "Tiers");
if (!UnityEditor.AssetDatabase.IsValidFolder(MO.TrimEnd('/'))) UnityEditor.AssetDatabase.CreateFolder(MAT.TrimEnd('/'), "Tiers");

UnityEngine.Texture2D importLike(string srcTex, string dstTex)
{
    var srcImp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(srcTex);
    var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(dstTex);
    if (srcImp == null || imp == null) throw new System.Exception("importer " + srcTex + " / " + dstTex);
    var settings = new UnityEditor.TextureImporterSettings(); srcImp.ReadTextureSettings(settings); imp.SetTextureSettings(settings);
    imp.SetPlatformTextureSettings(srcImp.GetDefaultPlatformTextureSettings());
    foreach (var plat in new[] { "Android", "iPhone" }) { var ps = srcImp.GetPlatformTextureSettings(plat); if (ps.overridden) imp.SetPlatformTextureSettings(ps); }
    imp.SaveAndReimport();
    return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(dstTex);
}

UnityEngine.Material matCopy(UnityEngine.Material src, string dstPath, UnityEngine.Texture2D tex)
{
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(dstPath);
    if (m == null) { m = new UnityEngine.Material(src); UnityEditor.AssetDatabase.CreateAsset(m, dstPath); }
    else { m.shader = src.shader; m.CopyPropertiesFromMaterial(src); }
    m.mainTexture = tex;
    UnityEditor.EditorUtility.SetDirty(m);
    return m;
}

// ghi đè prefab đích bằng bản gốc (giữ .meta → GUID), rồi sửa
void rebuild(string src, string dst, System.Action<UnityEngine.GameObject> edit)
{
    if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(dst) != null) { System.IO.File.Copy(src, dst, true); UnityEditor.AssetDatabase.ImportAsset(dst, UnityEditor.ImportAssetOptions.ForceUpdate); }
    else if (!UnityEditor.AssetDatabase.CopyAsset(src, dst)) throw new System.Exception("copy " + src);
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(dst);
    try { edit(root); UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, dst); }
    finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
}

int swapMats(UnityEngine.GameObject root, System.Collections.Generic.Dictionary<UnityEngine.Material, UnityEngine.Material> map)
{
    int n = 0;
    foreach (var r in root.GetComponentsInChildren<UnityEngine.Renderer>(true))
    {
        var mats = r.sharedMaterials;
        for (int i = 0; i < mats.Length; i++) if (mats[i] != null && map.TryGetValue(mats[i], out var nm)) { mats[i] = nm; n++; }
        r.sharedMaterials = mats;
        if (r is UnityEngine.ParticleSystemRenderer pr && pr.trailMaterial != null && map.TryGetValue(pr.trailMaterial, out var tm)) { pr.trailMaterial = tm; n++; }
    }
    return n;
}

// màu quả cầu: cam/đỏ/vàng/lục → lam lạnh, tím → tím lam (cùng công thức với shadow_tiers_recolor_tex.py)
float signedDeg(float h, float c) => ((h - c + 540f) % 360f) - 180f;
UnityEngine.Color ghost(UnityEngine.Color c)
{
    UnityEngine.Color.RGBToHSV(c, out var h, out var s, out var v);
    if (s < 0.08f) return c;
    var deg = h * 360f;
    var warmOrGreen = deg >= 345f || deg < 200f;
    var nd = warmOrGreen ? 195f + signedDeg(deg, 40f) * 0.2f : 268f + signedDeg(deg, 285f) * 0.5f;
    var o = UnityEngine.Color.HSVToRGB(((nd % 360f) + 360f) % 360f / 360f, s, v, true);
    o.a = c.a;
    return o;
}
UnityEngine.Gradient gradRecolor(UnityEngine.Gradient g)
{
    if (g == null) return null;
    var keys = g.colorKeys;
    for (int i = 0; i < keys.Length; i++) keys[i].color = ghost(keys[i].color);
    var ng = new UnityEngine.Gradient { mode = g.mode };
    ng.SetKeys(keys, g.alphaKeys);
    return ng;
}
UnityEngine.ParticleSystem.MinMaxGradient mmg(UnityEngine.ParticleSystem.MinMaxGradient m)
{
    switch (m.mode)
    {
        case UnityEngine.ParticleSystemGradientMode.Color: return new UnityEngine.ParticleSystem.MinMaxGradient(ghost(m.color));
        case UnityEngine.ParticleSystemGradientMode.TwoColors: return new UnityEngine.ParticleSystem.MinMaxGradient(ghost(m.colorMin), ghost(m.colorMax));
        case UnityEngine.ParticleSystemGradientMode.Gradient: return new UnityEngine.ParticleSystem.MinMaxGradient(gradRecolor(m.gradient));
        case UnityEngine.ParticleSystemGradientMode.TwoGradients: return new UnityEngine.ParticleSystem.MinMaxGradient(gradRecolor(m.gradientMin), gradRecolor(m.gradientMax));
        case UnityEngine.ParticleSystemGradientMode.RandomColor: { var r = new UnityEngine.ParticleSystem.MinMaxGradient(gradRecolor(m.gradient)); r.mode = UnityEngine.ParticleSystemGradientMode.RandomColor; return r; }
    }
    return m;
}
void recolorParticles(UnityEngine.GameObject root)
{
    foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var main = ps.main; main.startColor = mmg(main.startColor);
        var col = ps.colorOverLifetime; if (col.enabled) col.color = mmg(col.color);
        var cbs = ps.colorBySpeed; if (cbs.enabled) cbs.color = mmg(cbs.color);
        var tr = ps.trails; if (tr.enabled) { tr.colorOverLifetime = mmg(tr.colorOverLifetime); tr.colorOverTrail = mmg(tr.colorOverTrail); }
    }
}

var remapByTier = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.Dictionary<string, string>>
{
    { 2, new System.Collections.Generic.Dictionary<string, string>() },
    { 3, new System.Collections.Generic.Dictionary<string, string>() },
};

// ---- Lưỡi hái: mỗi bậc 1 texture + 1 material
var scythe = new[] { ("Scythe/Shadow_ScytheSlashA", "Scythe/shadow_scythe_slash", "Scythe/shadow_scythe_slash.mat"), ("vfx_attack2", "vfx_attack2_Flipbook", "vfx_attack2.mat"), ("vfx_attack3", "vfx_attack3_Flipbook", "vfx_attack3.mat") };
foreach (var (prefab, tex, mat) in scythe)
{
    var srcMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(SPS + mat);
    var baseName = System.IO.Path.GetFileName(prefab);
    foreach (var t in new[] { 2, 3 })
    {
        var tag = "_T" + t;
        var texT = importLike(SPS + tex + ".png", SO + System.IO.Path.GetFileName(tex) + tag + ".png");
        var m = matCopy(srcMat, SO + System.IO.Path.GetFileNameWithoutExtension(mat) + tag + ".mat", texT);
        var dst = SO + baseName + tag + ".prefab";
        int n = 0;
        rebuild(SPS + prefab + ".prefab", dst, r => n = swapMats(r, new System.Collections.Generic.Dictionary<UnityEngine.Material, UnityEngine.Material> { { srcMat, m } }));
        if (n == 0) throw new System.Exception("no material swapped in " + dst);
        remapByTier[t][SPS + prefab + ".prefab"] = dst;
        log.Append(baseName + tag + "; ");
    }
}

// ---- Quả cầu: 1 bộ texture/material "ghost" dùng chung T2/T3
var orbMats = new System.Collections.Generic.Dictionary<UnityEngine.Material, UnityEngine.Material>();
foreach (var (matName, tex) in new[] { ("M_shadow_book_charge", "shadow_book_charge_4x4"), ("M_shadow_orb_burst", "shadow_orb_burst_4x4"), ("M_shadow_orb_core", "shadow_orb_core"), ("M_shadow_orb_trail_2x2", "shadow_orb_trail_2x2"), ("M_shadow_orb_wisps", "shadow_orb_wisps"), ("M_shadow_orb_impact_star", "shadow_orb_impact_star") })
{
    var srcMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(MAT + matName + ".mat");
    if (srcMat == null) throw new System.Exception("mat " + matName);
    var texT = importLike(TEX + tex + ".png", TO + tex + "_ghost.png");
    orbMats[srcMat] = matCopy(srcMat, MO + matName + "_ghost.mat", texT);
}
foreach (var name in new[] { "Shadow_BookCharge", "Shadow_OrbProjectile", "Shadow_OrbBurstAir" })
    foreach (var t in new[] { 2, 3 })
    {
        var dst = VO + name + "_T" + t + ".prefab";
        int n = 0;
        rebuild(VFX + name + ".prefab", dst, r => { n = swapMats(r, orbMats); recolorParticles(r); });
        remapByTier[t][VFX + name + ".prefab"] = dst;
        log.Append(name + "_T" + t + " mats " + n + "; ");
    }

// ---- data: ref theo bậc 1 cùng propertyPath (ArrowProjectile → component trên prefab mới)
void rewire(string srcAsset, string dstAsset, System.Collections.Generic.Dictionary<string, string> remap)
{
    var s1 = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(srcAsset));
    var so = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(dstAsset));
    var it = s1.GetIterator(); int n = 0;
    while (it.Next(true))
    {
        if (it.propertyType != UnityEditor.SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
        if (!remap.TryGetValue(UnityEditor.AssetDatabase.GetAssetPath(it.objectReferenceValue), out var np)) continue;
        var target = so.FindProperty(it.propertyPath);
        if (target == null) { log.Append("MISSING " + it.propertyPath + "; "); continue; }
        var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(np);
        target.objectReferenceValue = it.objectReferenceValue is UnityEngine.Component c ? (UnityEngine.Object)go.GetComponent(c.GetType()) : go;
        n++;
    }
    so.ApplyModifiedPropertiesWithoutUndo();
    log.Append(System.IO.Path.GetFileNameWithoutExtension(dstAsset) + " refs " + n + "; ");
}
foreach (var t in new[] { 2, 3 })
{
    rewire(D + "Weapon_Scythe_Shadow_1.asset", D + "Weapon_Scythe_Shadow_" + t + ".asset", remapByTier[t]);
    rewire(D + "Weapon_Book_Shadow_1.asset", D + "Weapon_Orb_Shadow_" + t + ".asset", remapByTier[t]);
}
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
