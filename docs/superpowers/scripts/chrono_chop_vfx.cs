// Đòn chém bổ sword_attacks_1 của Chrono: copy VFX hero gốc (Kiếm 1–3, bước sword_attacks_1) → đổi hue cyan,
// thêm điểm nhấn Ground burst + Ground embers (tách từ eff_combo_sword_attacks) lúc chạm đất. Chỉ sửa bước sword_attacks_1.
var log = new System.Text.StringBuilder();
const float TargetHue = 0.53f;
const string PsDir = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System";
const string OutDir = PsDir + "/Sword";
const string MatDir = OutDir + "/Materials";
if (!UnityEditor.AssetDatabase.IsValidFolder(OutDir)) UnityEditor.AssetDatabase.CreateFolder(PsDir, "Sword");
if (!UnityEditor.AssetDatabase.IsValidFolder(MatDir)) UnityEditor.AssetDatabase.CreateFolder(OutDir, "Materials");

System.Func<UnityEngine.Color, UnityEngine.Color> shift = c =>
{
    UnityEngine.Color.RGBToHSV(c, out var h, out var s, out var v);
    if (s < 0.08f) return c;
    var o = UnityEngine.Color.HSVToRGB(TargetHue, s, v, true); o.a = c.a; return o;
};
System.Func<UnityEngine.Gradient, UnityEngine.Gradient> shiftG = g =>
{
    if (g == null) return null;
    var keys = g.colorKeys; for (int i = 0; i < keys.Length; i++) keys[i].color = shift(keys[i].color);
    var n = new UnityEngine.Gradient { mode = g.mode }; n.SetKeys(keys, g.alphaKeys); return n;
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
var matCache = new System.Collections.Generic.Dictionary<UnityEngine.Material, UnityEngine.Material>();
System.Func<UnityEngine.Material, UnityEngine.Material> shiftMat = m =>
{
    if (m == null) return null;
    if (matCache.TryGetValue(m, out var cached)) return cached;
    bool tinted = false;
    foreach (var pn in new[] { "_Color", "_TintColor", "_BaseColor" })
        if (m.HasProperty(pn)) { UnityEngine.Color.RGBToHSV(m.GetColor(pn), out _, out var s, out _); if (s >= 0.08f) tinted = true; }
    if (!tinted) { matCache[m] = m; return m; }
    var path = MatDir + "/" + m.name + "_Chrono.mat";
    var nm = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (nm == null) { nm = new UnityEngine.Material(m); UnityEditor.AssetDatabase.CreateAsset(nm, path); }
    else nm.CopyPropertiesFromMaterial(m);
    foreach (var pn in new[] { "_Color", "_TintColor", "_BaseColor" }) if (nm.HasProperty(pn)) nm.SetColor(pn, shift(m.GetColor(pn)));
    UnityEditor.EditorUtility.SetDirty(nm);
    matCache[m] = nm; log.AppendLine("  mat " + m.name + " -> " + nm.name);
    return nm;
};
var prefabCache = new System.Collections.Generic.Dictionary<UnityEngine.GameObject, UnityEngine.GameObject>();
System.Func<UnityEngine.GameObject, UnityEngine.GameObject> recolor = src =>
{
    if (src == null) return null;
    if (prefabCache.TryGetValue(src, out var done)) return done;
    var srcPath = UnityEditor.AssetDatabase.GetAssetPath(src);
    var name = src.name.Replace(" DarkBlue Variant", "").Replace(" -DarkBlue Variant", "").Replace("_DarkBlue Variant", "").Trim() + "_Chrono";
    var dst = OutDir + "/" + name + ".prefab";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(srcPath);
    root.name = name;
    foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var main = ps.main; main.startColor = shiftMM(main.startColor);
        var col = ps.colorOverLifetime; if (col.enabled) col.color = shiftMM(col.color);
        var cbs = ps.colorBySpeed; if (cbs.enabled) cbs.color = shiftMM(cbs.color);
        var tr = ps.trails; if (tr.enabled) { tr.colorOverLifetime = shiftMM(tr.colorOverLifetime); tr.colorOverTrail = shiftMM(tr.colorOverTrail); }
        var r = ps.GetComponent<UnityEngine.ParticleSystemRenderer>();
        if (r != null) { r.sharedMaterial = shiftMat(r.sharedMaterial); if (r.trailMaterial) r.trailMaterial = shiftMat(r.trailMaterial); }
    }
    foreach (var sr in root.GetComponentsInChildren<UnityEngine.SpriteRenderer>(true)) { sr.color = shift(sr.color); sr.sharedMaterial = shiftMat(sr.sharedMaterial); }
    foreach (var mr in root.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)) mr.sharedMaterial = shiftMat(mr.sharedMaterial);
    // Lưu thành prefab độc lập (không phải variant của prefab hero gốc).
    if (UnityEditor.PrefabUtility.IsPartOfPrefabInstance(root)) UnityEditor.PrefabUtility.UnpackPrefabInstance(root, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, dst);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    var res = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(dst);
    prefabCache[src] = res; log.AppendLine("prefab " + src.name + " -> " + dst);
    return res;
};

// Điểm nhấn chạm đất: tách Ground burst + Ground embers khỏi eff_combo_sword_attacks, dời về gốc, delay về 0.
var accentPath = OutDir + "/Chop_GroundBurst_Chrono.prefab";
{
    var combo = UnityEditor.PrefabUtility.LoadPrefabContents(PsDir + "/eff_combo_sword_attacks.prefab");
    var keep = new[] { "Ground burst", "Ground embers" };
    for (int i = combo.transform.childCount - 1; i >= 0; i--)
    {
        var c = combo.transform.GetChild(i);
        if (System.Array.IndexOf(keep, c.name) < 0) { UnityEngine.Object.DestroyImmediate(c.gameObject); continue; }
        var baseY = c.name == "Ground burst" ? 1.28f : 1.02f;
        c.localPosition = new UnityEngine.Vector3(0f, c.localPosition.y - 1.02f, 0f);
        var m = c.GetComponent<UnityEngine.ParticleSystem>().main;
        var d = m.startDelay; d.constant = UnityEngine.Mathf.Max(0f, d.constant - 0.0667f); m.startDelay = d;
    }
    combo.name = "Chop_GroundBurst_Chrono";
    var rootMain = combo.GetComponent<UnityEngine.ParticleSystem>().main; rootMain.duration = 0.5f;
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(combo, accentPath);
    UnityEditor.PrefabUtility.UnloadPrefabContents(combo);
}
var accent = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(accentPath);

for (int i = 1; i <= 3; i++)
{
    var src = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/Hero_Default/Weapon_Data/Weapon_Sword_" + i + ".asset");
    var dst = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_" + i + "_Chrono.asset");
    var srcStep = src.attackA.steps.Find(s => s.animationName == "sword_attacks_1");
    var dstStep = dst.attackA.steps.Find(s => s.animationName == "sword_attacks_1");
    if (srcStep == null || dstStep == null) { log.AppendLine("skip " + i); continue; }
    dstStep.vfxEvents.Clear();
    float impactDelay = 0f; UnityEngine.Vector3 craterOffset = new UnityEngine.Vector3(-2.9f, 0f, 0f);
    foreach (var e in srcStep.vfxEvents)
    {
        var c = new HeroTower.Entities.WeaponAttackVFXEvent();
        UnityEditor.EditorJsonUtility.FromJsonOverwrite(UnityEditor.EditorJsonUtility.ToJson(e), c);
        c.vfxPrefab = recolor(e.vfxPrefab);
        dstStep.vfxEvents.Add(c);
        if (e.vfxPrefab != null && e.vfxPrefab.name.StartsWith("Crater")) { impactDelay = e.delay; craterOffset = e.offset; }
        impactDelay = UnityEngine.Mathf.Max(impactDelay, e.delay);
    }
    dstStep.vfxEvents.Add(new HeroTower.Entities.WeaponAttackVFXEvent
    {
        vfxPrefab = accent, delay = impactDelay, offset = craterOffset + new UnityEngine.Vector3(0f, 0.2f, 0f),
        localScale = new UnityEngine.Vector3(-0.8f, 0.8f, 0.8f)
    });
    UnityEditor.EditorUtility.SetDirty(dst);
    log.AppendLine(dst.name + ": " + dstStep.vfxEvents.Count + " vfx, impact " + impactDelay);
}
UnityEditor.AssetDatabase.SaveAssets();
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\chrono_chop.txt", log.ToString());
return "ok";
