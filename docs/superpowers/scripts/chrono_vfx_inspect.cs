// Dò các prefab VFX Chrono (Particle System) — chỉ đọc.
var log = new System.Text.StringBuilder();
var dir = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
System.Action<UnityEngine.Transform, int> dump = null;
dump = (t, d) =>
{
    var ps = t.GetComponent<UnityEngine.ParticleSystem>();
    var line = new string(' ', d * 2) + t.name + (t.gameObject.activeSelf ? "" : " (off)") + " lp=" + t.localPosition + " le=" + t.localEulerAngles + " ls=" + t.localScale;
    if (ps != null)
    {
        var m = ps.main;
        var r = t.GetComponent<UnityEngine.ParticleSystemRenderer>();
        line += " | dur=" + m.duration + " loop=" + m.loop + " delay=" + m.startDelay.constant + " life=" + m.startLifetime.constantMax + " size=" + m.startSize.constantMax
            + " sim=" + m.simulationSpace + " scaling=" + m.scalingMode + " playOnAwake=" + m.playOnAwake + " stop=" + m.stopAction
            + " burst=" + (ps.emission.burstCount > 0 ? ps.emission.GetBurst(0).count.constantMax.ToString() : "0") + " rate=" + ps.emission.rateOverTime.constantMax
            + " mat=" + (r && r.sharedMaterial ? r.sharedMaterial.name + "/" + r.sharedMaterial.shader.name : "-") + " sort=" + (r ? r.sortingLayerName + "/" + r.sortingOrder : "-")
            + " sheet=" + (ps.textureSheetAnimation.enabled ? ps.textureSheetAnimation.numTilesX + "x" + ps.textureSheetAnimation.numTilesY : "-")
            + " vel=" + (ps.velocityOverLifetime.enabled) + " speed=" + m.startSpeed.constantMax;
    }
    var comps = string.Join(",", System.Linq.Enumerable.Select(System.Linq.Enumerable.Where(t.GetComponents<UnityEngine.Component>(), c => !(c is UnityEngine.Transform) && !(c is UnityEngine.ParticleSystem) && !(c is UnityEngine.ParticleSystemRenderer)), c => c == null ? "null" : c.GetType().Name));
    if (comps.Length > 0) line += " [" + comps + "]";
    log.AppendLine(line);
    foreach (UnityEngine.Transform c in t) dump(c, d + 1);
};
foreach (var f in System.IO.Directory.GetFiles(dir, "*.prefab"))
{
    var p = f.Replace("\\", "/");
    var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p);
    log.AppendLine("=== " + p);
    dump(go.transform, 0);
}
// Prefab đạn cung hiện tại để so cấu trúc
foreach (var name in new[] { "Ice_ProjectileFly" })
{
    var guids = UnityEditor.AssetDatabase.FindAssets(name + " t:Prefab");
    foreach (var g in guids)
    {
        var p = UnityEditor.AssetDatabase.GUIDToAssetPath(g);
        log.AppendLine("=== " + p);
        dump(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p).transform, 0);
    }
}
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\chrono_vfx_inspect.txt", log.ToString());
return "ok";
