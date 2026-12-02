// Dò cấu trúc 3 prefab chém bổ hero gốc Kiếm 1 (chỉ đọc).
var log = new System.Text.StringBuilder();
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/Hero_Default/Weapon_Data/Weapon_Sword_1.asset");
var step = w.attackA.steps.Find(s => s.animationName == "sword_attacks_1");
System.Func<UnityEngine.Gradient, string> g = gr => gr == null ? "-" : string.Join(",", System.Linq.Enumerable.Select(gr.colorKeys, k => "#" + UnityEngine.ColorUtility.ToHtmlStringRGB(k.color) + "@" + k.time.ToString("0.00"))) + " a:" + string.Join(",", System.Linq.Enumerable.Select(gr.alphaKeys, k => k.alpha.ToString("0.0") + "@" + k.time.ToString("0.00")));
foreach (var e in step.vfxEvents)
{
    var path = UnityEditor.AssetDatabase.GetAssetPath(e.vfxPrefab);
    log.AppendLine("=== " + path + " d=" + e.delay + " off=" + e.offset + " rot=" + e.localRotation + " sc=" + e.localScale);
    foreach (var ps in e.vfxPrefab.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var m = ps.main; var r = ps.GetComponent<UnityEngine.ParticleSystemRenderer>(); var mat = r ? r.sharedMaterial : null;
        log.AppendLine("  " + ps.name + (ps.gameObject.activeSelf ? "" : "(off)") + " lp=" + ps.transform.localPosition + " le=" + ps.transform.localEulerAngles + " ls=" + ps.transform.localScale
            + " delay=" + m.startDelay.constant + " life=" + m.startLifetime.constantMax + " size=" + m.startSize.constantMax + (m.startSize3D ? "(3D " + m.startSizeX.constantMax + "x" + m.startSizeY.constantMax + ")" : "")
            + " burst=" + (ps.emission.burstCount > 0 ? ps.emission.GetBurst(0).count.constantMax.ToString() : "0") + " rate=" + ps.emission.rateOverTime.constantMax
            + " start=#" + UnityEngine.ColorUtility.ToHtmlStringRGBA(m.startColor.color) + " col=" + (ps.colorOverLifetime.enabled ? g(ps.colorOverLifetime.color.gradient) : "off")
            + " mode=" + r.renderMode + " mat=" + (mat ? mat.name + "(" + mat.shader.name + ", src" + (mat.HasProperty("_SrcBlend") ? mat.GetFloat("_SrcBlend").ToString() : "?") + "/dst" + (mat.HasProperty("_DstBlend") ? mat.GetFloat("_DstBlend").ToString() : "?") + ")" : "-")
            + " sort=" + r.sortingOrder);
    }
}
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\default_chop.txt", log.ToString());
return "ok";
