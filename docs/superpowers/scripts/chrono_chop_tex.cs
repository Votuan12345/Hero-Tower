// Vết chém có màu nằm trong texture → copy texture + material, đổi hue pixel sang cyan, gán cho prefab Chop*_T*_Chrono. Idempotent.
var log = new System.Text.StringBuilder();
const float TargetHue = 0.53f;
const string Dir = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Sword/";
const string MatDir = Dir + "Materials/";
const string TexDir = Dir + "Textures/";
if (!UnityEditor.AssetDatabase.IsValidFolder(Dir + "Textures")) UnityEditor.AssetDatabase.CreateFolder(Dir.TrimEnd('/'), "Textures");

System.Func<UnityEngine.Texture2D, float> meanSat = t =>
{
    var px = t.GetPixels32(); double s = 0, wsum = 0;
    for (int i = 0; i < px.Length; i += 7)
    {
        var c = (UnityEngine.Color)px[i]; if (c.a < 0.15f) continue;
        UnityEngine.Color.RGBToHSV(c, out _, out var sat, out var v); s += sat * v; wsum += v;
    }
    return wsum > 0 ? (float)(s / wsum) : 0f;
};
var texCache = new System.Collections.Generic.Dictionary<UnityEngine.Texture, UnityEngine.Texture2D>();
System.Func<UnityEngine.Texture, UnityEngine.Texture2D> shiftTex = tex =>
{
    if (tex == null) return null;
    if (texCache.TryGetValue(tex, out var c0)) return c0;
    var srcPath = UnityEditor.AssetDatabase.GetAssetPath(tex);
    if (!srcPath.EndsWith(".png") && !srcPath.EndsWith(".tga")) { texCache[tex] = null; return null; }
    var raw = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.RGBA32, false);
    UnityEngine.ImageConversion.LoadImage(raw, System.IO.File.ReadAllBytes(srcPath));
    if (meanSat(raw) < 0.12f) { texCache[tex] = null; log.AppendLine("  tex " + tex.name + " xám → giữ"); return null; }
    var px = raw.GetPixels();
    for (int i = 0; i < px.Length; i++)
    {
        var c = px[i];
        UnityEngine.Color.RGBToHSV(c, out _, out var s, out var v);
        if (s < 0.08f) continue;
        var o = UnityEngine.Color.HSVToRGB(TargetHue, s, v, true); o.a = c.a; px[i] = o;
    }
    raw.SetPixels(px); raw.Apply();
    var dst = TexDir + System.IO.Path.GetFileNameWithoutExtension(srcPath) + "_Chrono.png";
    if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(dst) == null) UnityEditor.AssetDatabase.CopyAsset(srcPath, dst); // giữ import settings
    System.IO.File.WriteAllBytes(dst, UnityEngine.ImageConversion.EncodeToPNG(raw));
    UnityEditor.AssetDatabase.ImportAsset(dst, UnityEditor.ImportAssetOptions.ForceUpdate);
    var res = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(dst);
    texCache[tex] = res; log.AppendLine("  tex " + tex.name + " -> " + dst);
    return res;
};
var matCache = new System.Collections.Generic.Dictionary<UnityEngine.Material, UnityEngine.Material>();
System.Func<UnityEngine.Material, UnityEngine.Material> shiftMat = m =>
{
    if (m == null) return null;
    if (matCache.TryGetValue(m, out var c1)) return c1;
    var texProps = m.GetTexturePropertyNames();
    var swaps = new System.Collections.Generic.List<(string, UnityEngine.Texture2D)>();
    foreach (var tp in texProps)
    {
        var t = m.GetTexture(tp);
        if (t != null && UnityEditor.AssetDatabase.GetAssetPath(t).StartsWith(TexDir)) continue;
        var nt = shiftTex(t); if (nt != null) swaps.Add((tp, nt));
    }
    if (UnityEditor.AssetDatabase.GetAssetPath(m).StartsWith(MatDir))
    {
        foreach (var (tp, nt) in swaps) m.SetTexture(tp, nt);
        UnityEditor.EditorUtility.SetDirty(m);
        matCache[m] = m; log.AppendLine("  mat (Chrono) " + m.name + " đổi " + swaps.Count + " texture");
        return m;
    }
    if (swaps.Count == 0) { matCache[m] = m; return m; }
    var path = MatDir + m.name + "_Chrono.mat";
    var nm = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (nm == null) { nm = new UnityEngine.Material(m); UnityEditor.AssetDatabase.CreateAsset(nm, path); } else nm.CopyPropertiesFromMaterial(m);
    foreach (var (tp, nt) in swaps) nm.SetTexture(tp, nt);
    UnityEditor.EditorUtility.SetDirty(nm);
    matCache[m] = nm; log.AppendLine("  mat " + m.name + " -> " + path);
    return nm;
};
foreach (var f in System.IO.Directory.GetFiles(Dir, "Chop *_T*_Chrono.prefab"))
{
    var p = f.Replace("\\", "/");
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(p);
    int n = 0;
    foreach (var r in root.GetComponentsInChildren<UnityEngine.ParticleSystemRenderer>(true))
    {
        var nm = shiftMat(r.sharedMaterial); if (nm != r.sharedMaterial) { r.sharedMaterial = nm; n++; }
        if (r.trailMaterial) { var nt = shiftMat(r.trailMaterial); if (nt != r.trailMaterial) { r.trailMaterial = nt; n++; } }
    }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, p);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log.AppendLine(System.IO.Path.GetFileName(p) + ": " + n + " material đổi");
}
UnityEditor.AssetDatabase.SaveAssets();
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\chrono_chop_tex.txt", log.ToString());
return "ok";
