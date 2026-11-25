// Dump hierarchy + material/texture + vài thông số particle của các prefab VFX (chỉ đọc).
var J = "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/";
var paths = new[] { J + "Misc/CFXR Magical Source.prefab", J + "Misc/CFXR2 Power Aura (Loop).prefab", J + "Fire/Variants/CFXR2 Fireball (Green).prefab",
  J + "Impacts/Variants/CFXR Impact Glowing HDR (Green, No Flare).prefab", "Assets/_Game/Prefabs/Arrow/PoisonOrb_NamEnemy.prefab" };
var sb = new System.Text.StringBuilder();
System.Action<UnityEngine.Transform, int> dump = null;
dump = (t, d) =>
{
    var ps = t.GetComponent<UnityEngine.ParticleSystem>();
    var line = new string(' ', d * 2) + t.name + " ls=" + t.localScale.x + " le=" + t.localEulerAngles;
    if (ps != null)
    {
        var m = ps.main; var r = t.GetComponent<UnityEngine.ParticleSystemRenderer>();
        var mat = r.sharedMaterial;
        line += " | life=" + m.startLifetime.constantMax + " size=" + m.startSize.constantMax + " spd=" + m.startSpeed.constantMax + " loop=" + m.loop + " dur=" + m.duration
          + " rate=" + ps.emission.rateOverTime.constantMax + " dist=" + ps.emission.rateOverDistance.constantMax + " bursts=" + ps.emission.burstCount
          + " space=" + m.simulationSpace + " col=" + m.startColor.color + " mode=" + r.renderMode
          + " mat=" + (mat ? mat.name + "/" + mat.shader.name + "/tex=" + (mat.mainTexture ? mat.mainTexture.name : "-") : "null")
          + " trails=" + ps.trails.enabled + " rotL=" + ps.rotationOverLifetime.enabled + "/" + ps.rotationOverLifetime.z.constantMax + " sheet=" + ps.textureSheetAnimation.enabled;
    }
    sb.AppendLine(line);
    foreach (UnityEngine.Transform c in t) dump(c, d + 1);
};
foreach (var p in paths) { sb.AppendLine("=== " + p); dump(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p).transform, 0); }
System.IO.File.WriteAllText("C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/f094bd06-0b03-4a28-9f75-0ca4b1e28658/scratchpad/vfx_dump.txt", sb.ToString());
return "ok";
