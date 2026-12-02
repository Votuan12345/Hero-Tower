// Tạo VFX đấm màu xanh cho Chrono (copy prefab hero gốc, đổi hue particle sang cyan) + Weapon_Unarmed_Chrono. Idempotent.
var log = new System.Text.StringBuilder();
const float TargetHue = 0.53f; // cyan-xanh, hợp tông Chrono
const string OutDir = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Unarmed";
const string SrcWeapon = "Assets/_Game/Data/Configs/Hero/Hero_Default/Weapon_Data/Weapon_Unarmed.asset";
const string DstWeapon = "Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Unarmed_Chrono.asset";
if (!UnityEditor.AssetDatabase.IsValidFolder(OutDir))
    UnityEditor.AssetDatabase.CreateFolder("Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System", "Unarmed");

System.Func<UnityEngine.Color, UnityEngine.Color> shift = c =>
{
    UnityEngine.Color.RGBToHSV(c, out var h, out var s, out var v);
    if (s < 0.08f) return c;
    var o = UnityEngine.Color.HSVToRGB(TargetHue, s, v, true);
    o.a = c.a;
    return o;
};
System.Func<UnityEngine.Gradient, UnityEngine.Gradient> shiftG = g =>
{
    if (g == null) return null;
    var keys = g.colorKeys;
    for (int i = 0; i < keys.Length; i++) keys[i].color = shift(keys[i].color);
    var n = new UnityEngine.Gradient { mode = g.mode };
    n.SetKeys(keys, g.alphaKeys);
    return n;
};
System.Func<UnityEngine.ParticleSystem.MinMaxGradient, UnityEngine.ParticleSystem.MinMaxGradient> shiftMM = mm =>
{
    switch (mm.mode)
    {
        case UnityEngine.ParticleSystemGradientMode.Color: return new UnityEngine.ParticleSystem.MinMaxGradient(shift(mm.color));
        case UnityEngine.ParticleSystemGradientMode.TwoColors: return new UnityEngine.ParticleSystem.MinMaxGradient(shift(mm.colorMin), shift(mm.colorMax));
        case UnityEngine.ParticleSystemGradientMode.Gradient: return new UnityEngine.ParticleSystem.MinMaxGradient(shiftG(mm.gradient));
        case UnityEngine.ParticleSystemGradientMode.TwoGradients: return new UnityEngine.ParticleSystem.MinMaxGradient(shiftG(mm.gradientMin), shiftG(mm.gradientMax));
        default: return mm;
    }
};

var map = new System.Collections.Generic.Dictionary<UnityEngine.GameObject, UnityEngine.GameObject>();
foreach (var (src, dstName) in new[] {
    ("Assets/_Game/Prefabs/Particle/Combat/Punch Hit.prefab", "Punch Hit_Chrono"),
    ("Assets/_Game/Prefabs/Particle/Combat/CFXR4 Sword Trail SLASH (180 Thin Spiral).prefab", "Punch Slash_Chrono") })
{
    var dst = OutDir + "/" + dstName + ".prefab";
    UnityEditor.AssetDatabase.CopyAsset(src, dst); // luôn copy lại từ gốc để đổi màu không cộng dồn
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(dst);
    root.name = dstName;
    foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var main = ps.main; main.startColor = shiftMM(main.startColor);
        var col = ps.colorOverLifetime; if (col.enabled) col.color = shiftMM(col.color);
        var cbs = ps.colorBySpeed; if (cbs.enabled) cbs.color = shiftMM(cbs.color);
        var tr = ps.trails; if (tr.enabled) { tr.colorOverLifetime = shiftMM(tr.colorOverLifetime); tr.colorOverTrail = shiftMM(tr.colorOverTrail); }
        log.AppendLine(dstName + "/" + ps.name + " start=#" + UnityEngine.ColorUtility.ToHtmlStringRGBA(main.startColor.color));
    }
    foreach (var sr in root.GetComponentsInChildren<UnityEngine.SpriteRenderer>(true)) sr.color = shift(sr.color);
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, dst);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    map[UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(src)] = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(dst);
}

var srcW = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(SrcWeapon);
if (UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(DstWeapon) == null)
    UnityEditor.AssetDatabase.CopyAsset(SrcWeapon, DstWeapon);
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(DstWeapon);
int swapped = 0;
foreach (var seq in new[] { w.attackA, w.attackB, w.attackC, w.attackChest, w.attackTrap })
    if (seq?.steps != null)
        foreach (var st in seq.steps)
        {
            foreach (var e in st.vfxEvents) if (e.vfxPrefab != null && map.TryGetValue(e.vfxPrefab, out var nv)) { e.vfxPrefab = nv; swapped++; }
            foreach (var h in st.hitEvents) if (h.hitVfxPrefab != null && map.TryGetValue(h.hitVfxPrefab, out var nh)) { h.hitVfxPrefab = nh; swapped++; }
        }
UnityEditor.EditorUtility.SetDirty(w);

var hero = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Hero.HeroDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Hero_ChronoKnight.asset");
foreach (var p in hero.weapons) if (p.source == srcW) p.hero = w;
UnityEditor.EditorUtility.SetDirty(hero);
UnityEditor.AssetDatabase.SaveAssets();
log.AppendLine("swapped " + swapped);
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\chrono_unarmed.txt", log.ToString());
return "ok";
