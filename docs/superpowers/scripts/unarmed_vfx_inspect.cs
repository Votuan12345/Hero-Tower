// Dò VFX đòn tay không của hero gốc (chỉ đọc): event + cấu trúc prefab + màu/material.
var log = new System.Text.StringBuilder();
var guid = UnityEditor.AssetDatabase.FindAssets("Weapon_Unarmed t:WeaponDataSO");
HeroTower.Entities.WeaponDataSO w = null;
foreach (var g in guid) { var p = UnityEditor.AssetDatabase.GUIDToAssetPath(g); log.AppendLine("asset " + p); if (System.IO.Path.GetFileNameWithoutExtension(p) == "Weapon_Unarmed") w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(p); }
var prefabs = new System.Collections.Generic.HashSet<UnityEngine.GameObject>();
foreach (var (n, seq) in new[] { ("A", w.attackA), ("B", w.attackB), ("C", w.attackC), ("Chest", w.attackChest), ("Trap", w.attackTrap) })
{
    if (seq?.steps == null) continue;
    foreach (var st in seq.steps)
    {
        log.AppendLine(n + " " + st.animationName);
        foreach (var e in st.vfxEvents) { log.AppendLine("   vfx " + (e.vfxPrefab ? UnityEditor.AssetDatabase.GetAssetPath(e.vfxPrefab) : "null") + " off=" + e.offset + " d=" + e.delay + " rot=" + e.localRotation + " sc=" + e.localScale); if (e.vfxPrefab) prefabs.Add(e.vfxPrefab); }
        foreach (var h in st.hitEvents) { log.AppendLine("   hit d=" + h.delay + " hitVfx=" + (h.hitVfxPrefab ? UnityEditor.AssetDatabase.GetAssetPath(h.hitVfxPrefab) : "null")); if (h.hitVfxPrefab) prefabs.Add(h.hitVfxPrefab); }
    }
}
System.Func<UnityEngine.Gradient, string> grad = g => g == null ? "-" : string.Join(",", System.Linq.Enumerable.Select(g.colorKeys, k => "#" + UnityEngine.ColorUtility.ToHtmlStringRGB(k.color)));
foreach (var pf in prefabs)
{
    log.AppendLine("=== " + UnityEditor.AssetDatabase.GetAssetPath(pf));
    foreach (var ps in pf.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var m = ps.main; var r = ps.GetComponent<UnityEngine.ParticleSystemRenderer>();
        var sc = m.startColor;
        var mat = r ? r.sharedMaterial : null;
        string matInfo = "-";
        if (mat != null)
        {
            matInfo = UnityEditor.AssetDatabase.GetAssetPath(mat) + " shader=" + mat.shader.name;
            foreach (var pn in new[] { "_Color", "_TintColor", "_BaseColor", "_EmissionColor" }) if (mat.HasProperty(pn)) matInfo += " " + pn + "=#" + UnityEngine.ColorUtility.ToHtmlStringRGBA(mat.GetColor(pn));
            var tex = mat.mainTexture; if (tex) matInfo += " tex=" + UnityEditor.AssetDatabase.GetAssetPath(tex);
        }
        log.AppendLine("  " + ps.name + " startColor(" + sc.mode + ")=#" + UnityEngine.ColorUtility.ToHtmlStringRGBA(sc.color) + " min=#" + UnityEngine.ColorUtility.ToHtmlStringRGBA(sc.colorMin) + " max=#" + UnityEngine.ColorUtility.ToHtmlStringRGBA(sc.colorMax) + " grad=" + grad(sc.gradient)
            + " col=" + (ps.colorOverLifetime.enabled ? grad(ps.colorOverLifetime.color.gradient) + "/" + grad(ps.colorOverLifetime.color.gradientMax) : "off")
            + " trails=" + ps.trails.enabled + " | " + matInfo);
    }
    foreach (var sr in pf.GetComponentsInChildren<UnityEngine.SpriteRenderer>(true)) log.AppendLine("  SR " + sr.name + " color=#" + UnityEngine.ColorUtility.ToHtmlStringRGBA(sr.color) + " sprite=" + (sr.sprite ? sr.sprite.name : "-"));
}
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\unarmed_vfx.txt", log.ToString());
return "ok";
