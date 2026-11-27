// Bộ quái Nấm (theme 5): nhân bản VFX có sẵn + đổi màu (hue) sang tông Nấm.
// Chạy: unity command eval_file <file>. Chỉ tạo file chưa có (không ghi đè VFX user đã chỉnh).
var log = new System.Text.StringBuilder();
var vfxDir = "Assets/_Game/Prefabs/Particle/Combat/Nam";
var matDir = "Assets/_Game/Materials/Particle/Nam";
var arrowDir = "Assets/_Game/Prefabs/Arrow";
if (!UnityEditor.AssetDatabase.IsValidFolder(vfxDir)) UnityEditor.AssetDatabase.CreateFolder("Assets/_Game/Prefabs/Particle/Combat", "Nam");
if (!UnityEditor.AssetDatabase.IsValidFolder(matDir)) UnityEditor.AssetDatabase.CreateFolder("Assets/_Game/Materials/Particle", "Nam");

System.Func<UnityEngine.Color, float, float, UnityEngine.Color> shift = (c, hue, satMul) =>
{
    UnityEngine.Color.RGBToHSV(c, out var h, out var s, out var v);
    if (s < 0.15f) return c;
    var n = UnityEngine.Color.HSVToRGB(hue, UnityEngine.Mathf.Clamp01(s * satMul), v);
    n.a = c.a;
    return n;
};
System.Func<UnityEngine.Gradient, float, float, UnityEngine.Gradient> shiftG = (g, hue, satMul) =>
{
    if (g == null) return null;
    var keys = g.colorKeys;
    for (int i = 0; i < keys.Length; i++) keys[i].color = shift(keys[i].color, hue, satMul);
    var ng = new UnityEngine.Gradient { mode = g.mode };
    ng.SetKeys(keys, g.alphaKeys);
    return ng;
};
System.Func<UnityEngine.ParticleSystem.MinMaxGradient, float, float, UnityEngine.ParticleSystem.MinMaxGradient> shiftM = (m, hue, satMul) =>
{
    switch (m.mode)
    {
        case UnityEngine.ParticleSystemGradientMode.Color: return new UnityEngine.ParticleSystem.MinMaxGradient(shift(m.color, hue, satMul));
        case UnityEngine.ParticleSystemGradientMode.TwoColors: return new UnityEngine.ParticleSystem.MinMaxGradient(shift(m.colorMin, hue, satMul), shift(m.colorMax, hue, satMul));
        case UnityEngine.ParticleSystemGradientMode.Gradient: return new UnityEngine.ParticleSystem.MinMaxGradient(shiftG(m.gradient, hue, satMul));
        case UnityEngine.ParticleSystemGradientMode.TwoGradients: return new UnityEngine.ParticleSystem.MinMaxGradient(shiftG(m.gradientMin, hue, satMul), shiftG(m.gradientMax, hue, satMul));
        default:
            var r = new UnityEngine.ParticleSystem.MinMaxGradient(shiftG(m.gradient, hue, satMul));
            r.mode = UnityEngine.ParticleSystemGradientMode.RandomColor;
            return r;
    }
};
var colorProps = new[] { "_TintColor", "_Color", "_BaseColor", "_EmissionColor" };
var matCache = new System.Collections.Generic.Dictionary<string, UnityEngine.Material>();
System.Func<UnityEngine.Material, string, float, float, UnityEngine.Material> shiftMat = (mat, suffix, hue, satMul) =>
{
    if (mat == null) return null;
    bool colored = false;
    foreach (var p in colorProps)
    {
        if (!mat.HasProperty(p)) continue;
        UnityEngine.Color.RGBToHSV(mat.GetColor(p), out var h, out var s, out var v);
        if (s >= 0.15f) colored = true;
    }
    if (!colored) return mat;
    var key = mat.name + "_" + suffix;
    if (matCache.TryGetValue(key, out var cached)) return cached;
    var path = matDir + "/" + key + ".mat";
    var existing = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (existing == null)
    {
        existing = new UnityEngine.Material(mat);
        foreach (var p in colorProps)
            if (existing.HasProperty(p)) existing.SetColor(p, shift(existing.GetColor(p), hue, satMul));
        UnityEditor.AssetDatabase.CreateAsset(existing, path);
        log.AppendLine("  mat " + path);
    }
    matCache[key] = existing;
    return existing;
};
System.Action<UnityEngine.GameObject, string, float, float> recolor = (root, suffix, hue, satMul) =>
{
    foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var main = ps.main; main.startColor = shiftM(main.startColor, hue, satMul);
        var col = ps.colorOverLifetime; if (col.enabled) col.color = shiftM(col.color, hue, satMul);
        var cbs = ps.colorBySpeed; if (cbs.enabled) cbs.color = shiftM(cbs.color, hue, satMul);
        var tr = ps.trails; if (tr.enabled) { tr.colorOverLifetime = shiftM(tr.colorOverLifetime, hue, satMul); tr.colorOverTrail = shiftM(tr.colorOverTrail, hue, satMul); }
        var lights = ps.lights; if (lights.enabled && lights.light != null) { }
    }
    foreach (var t in root.GetComponentsInChildren<UnityEngine.TrailRenderer>(true)) t.colorGradient = shiftG(t.colorGradient, hue, satMul);
    foreach (var l in root.GetComponentsInChildren<UnityEngine.LineRenderer>(true)) l.colorGradient = shiftG(l.colorGradient, hue, satMul);
    foreach (var sr in root.GetComponentsInChildren<UnityEngine.SpriteRenderer>(true)) sr.color = shift(sr.color, hue, satMul);
    foreach (var lt in root.GetComponentsInChildren<UnityEngine.Light>(true)) lt.color = shift(lt.color, hue, satMul);
    foreach (var r in root.GetComponentsInChildren<UnityEngine.Renderer>(true))
    {
        if (r is UnityEngine.SpriteRenderer) continue;
        var mats = r.sharedMaterials;
        for (int i = 0; i < mats.Length; i++) mats[i] = shiftMat(mats[i], suffix, hue, satMul);
        r.sharedMaterials = mats;
        if (r is UnityEngine.ParticleSystemRenderer pr && pr.trailMaterial != null) pr.trailMaterial = shiftMat(pr.trailMaterial, suffix, hue, satMul);
    }
};
System.Action<string, string, string, float, float> make = (src, dst, suffix, hue, satMul) =>
{
    if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(dst) != null) { log.AppendLine("skip (exists) " + dst); return; }
    if (!UnityEditor.AssetDatabase.CopyAsset(src, dst)) { log.AppendLine("COPY FAILED " + src); return; }
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(dst);
    if (hue >= 0f) recolor(root, suffix, hue, satMul);
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, dst);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log.AppendLine("made " + dst);
};

const float Purple = 0.80f;
const float Toxic = 0.27f;
const float Amber = 0.10f;
var combat = "Assets/_Game/Prefabs/Particle/Combat/";
make(combat + "SwordSlashThinGreen - Goblin.prefab", vfxDir + "/SwordSlashThin - Nam.prefab", "Nam", Purple, 1f);
make(combat + "Boss/CFXR4 Sword Slash POISON (180 Thick) Variant.prefab", vfxDir + "/CFXR4 Sword Slash - Nam Boss.prefab", "NamBoss", Purple, 1f);
make(combat + "CFXR3 LightGlow A (Loop)_Enemy Goblin Variant Variant.prefab", vfxDir + "/LightGlow - Nam Staff.prefab", "NamStaff", Purple, 1f);
make(combat + "CFXR3 LightGlow A (Loop)_Enemy Goblin Variant Variant.prefab", vfxDir + "/LightGlow - Nam Poison.prefab", "NamPoison", Toxic, 1.1f);
make(combat + "FireBall Hit - Green  Variant.prefab", vfxDir + "/FireBall Hit - Nam.prefab", "NamHit", Purple, 1f);
make(combat + "Player/BulletFatExplosion - Red Variant.prefab", vfxDir + "/Bullet Hit - Nam.prefab", "NamBullet", Amber, 1f);
make("Assets/Epic Toon FX/Prefabs/Combat/Explosions (Misc)/PoisonExplosionSoft.prefab", vfxDir + "/Poison Hit - Nam.prefab", "NamPoisonHit", -1f, 1f);
make("Assets/Epic Toon FX/Prefabs/Combat/Muzzleflash/- Misc/StandardMuzzle/StandardMuzzleYellow.prefab", vfxDir + "/Muzzle - Nam Gun.prefab", "NamMuzzle", -1f, 1f);
make(arrowDir + "/FireBall_GoblinEnemy.prefab", arrowDir + "/FireBall_NamEnemy.prefab", "NamBall", Purple, 1f);
make(arrowDir + "/FireBall_GoblinEnemy.prefab", arrowDir + "/PoisonBall_NamEnemy.prefab", "NamPoisonBall", Toxic, 1.1f);
make(arrowDir + "/FireBall_SkeletonEnemy.prefab", arrowDir + "/Bullet_NamEnemy.prefab", "NamBulletFly", Amber, 1f);
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
