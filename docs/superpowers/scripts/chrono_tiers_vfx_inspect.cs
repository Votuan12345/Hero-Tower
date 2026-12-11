// Liệt kê mọi prefab VFX mà Weapon_Sword_Chrono / Weapon_Crossbow_Chrono tham chiếu + particle/material bên trong.
var sb = new System.Text.StringBuilder();
var seen = new System.Collections.Generic.HashSet<string>();
var queue = new System.Collections.Generic.List<string>();
foreach (var path in new[] { "Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_Chrono.asset", "Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Crossbow_Chrono.asset" })
{
    sb.AppendLine("### " + path);
    var so = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(path));
    var it = so.GetIterator();
    while (it.Next(true))
    {
        if (it.propertyType != UnityEditor.SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
        var p = UnityEditor.AssetDatabase.GetAssetPath(it.objectReferenceValue);
        if (!p.EndsWith(".prefab")) continue;
        sb.AppendLine("  " + it.propertyPath + " = " + p);
        if (seen.Add(p)) queue.Add(p);
    }
}
sb.AppendLine();
foreach (var p in queue)
{
    var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p);
    sb.AppendLine("=== " + p);
    foreach (var ps in go.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var r = ps.GetComponent<UnityEngine.ParticleSystemRenderer>();
        var m = r != null ? r.sharedMaterial : null;
        var main = ps.main;
        string col = main.startColor.mode + ":" + (main.startColor.mode == UnityEngine.ParticleSystemGradientMode.Color ? UnityEngine.ColorUtility.ToHtmlStringRGBA(main.startColor.color) : "");
        string tex = m != null && m.mainTexture != null ? m.mainTexture.name : "-";
        string tint = "";
        if (m != null) foreach (var prop in new[] { "_Color", "_TintColor", "_BaseColor", "_EmissionColor", "_MainColor" }) if (m.HasProperty(prop)) tint += prop + "=" + UnityEngine.ColorUtility.ToHtmlStringRGBA(m.GetColor(prop)) + " ";
        sb.AppendLine("  " + UnityEditor.AnimationUtility.CalculateTransformPath(ps.transform, go.transform) + " | col " + col + " | COL " + ps.colorOverLifetime.enabled + " | mat " + (m != null ? UnityEditor.AssetDatabase.GetAssetPath(m) + " [" + m.shader.name + "] tex " + tex + " " + tint : "-"));
    }
    foreach (var rr in go.GetComponentsInChildren<UnityEngine.Renderer>(true))
        if (!(rr is UnityEngine.ParticleSystemRenderer)) sb.AppendLine("  R " + rr.GetType().Name + " " + rr.name + " mat " + (rr.sharedMaterial != null ? rr.sharedMaterial.name + " [" + rr.sharedMaterial.shader.name + "]" : "-"));
}
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\s\405071078441\scratchpad\vfx_inspect.txt", sb.ToString());
return "ok";
