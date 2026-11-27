// Gắn texture vẽ riêng của Reaper vào material/prefab Reaper_* ĐANG CÓ (giữ chỉnh tay của user, không dựng lại prefab).
// Chạy: unity command eval_file <file> --detach. Chạy lại an toàn (idempotent).
var texDir = "Assets/_Game/Texture/VFX/Pet/Reaper/";
var matDir = "Assets/_Game/Materials/Particle/Pet/";
var vfxDir = "Assets/_Game/Prefabs/Pet/Vfx/";
var log = new System.Text.StringBuilder();
var shader = UnityEngine.Shader.Find("HeroTower/VFX/Particle Blend");

foreach (var n in new[] { "reaper_ghostfire_2x2", "reaper_soulribbon", "reaper_smokepuff_2x2", "reaper_soul", "reaper_soul_glow", "reaper_rune" })
{
    var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(texDir + n + ".png");
    imp.alphaIsTransparency = true;
    imp.wrapMode = UnityEngine.TextureWrapMode.Clamp;
    imp.maxTextureSize = 512;
    imp.SaveAndReimport();
}
System.Func<string, UnityEngine.Texture2D> tex = n => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texDir + n + ".png");

// Blend thường (viền tối của texture mới cần alpha blend để thấy trên map sáng).
System.Func<string, string, UnityEngine.Material> mat = (name, t) =>
{
    var path = matDir + name + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (m == null) { m = new UnityEngine.Material(shader); UnityEditor.AssetDatabase.CreateAsset(m, path); }
    m.shader = shader;
    m.SetTexture("_MainTex", tex(t));
    m.SetFloat("_Emission", 1f);
    m.SetFloat("_Opacity", 1f);
    m.SetFloat("_SrcBlend", 5f);
    m.SetFloat("_DstBlend", 10f);
    m.SetFloat("_SrcBlendAlpha", 1f);
    m.SetFloat("_DstBlendAlpha", 10f);
    m.SetFloat("_ZWrite", 0f);
    m.renderQueue = 3000;
    UnityEditor.EditorUtility.SetDirty(m);
    return m;
};
mat("M_Reaper_GhostFire", "reaper_ghostfire_2x2");
mat("M_Reaper_Smoke", "reaper_smokepuff_2x2");
mat("M_Reaper_SpiritBlend", "reaper_soul");
mat("M_Reaper_Rune", "reaper_rune");
var mRibbon = mat("M_Reaper_SoulRibbon", "reaper_soulribbon");
var mSoulGlow = mat("M_Reaper_SoulGlow", "reaper_soul_glow");
UnityEditor.AssetDatabase.SaveAssets();

System.Action<UnityEngine.ParticleSystem, int, int> sheet = (p, x, y) =>
{
    var t = p.textureSheetAnimation; t.enabled = true; t.numTilesX = x; t.numTilesY = y;
    t.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f);
    t.startFrame = new UnityEngine.ParticleSystem.MinMaxCurve(0f, x * y);
    t.cycleCount = 1;
};
System.Func<UnityEngine.GameObject, string, UnityEngine.ParticleSystem> find = (root, child) =>
{
    var tr = root.transform.Find(child);
    if (tr == null) { log.AppendLine("MISSING " + root.name + "/" + child); return null; }
    return tr.GetComponent<UnityEngine.ParticleSystem>();
};
System.Action<string, System.Action<UnityEngine.GameObject>> edit = (prefab, change) =>
{
    var path = vfxDir + prefab + ".prefab";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    change(root);
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log.AppendLine("saved " + prefab);
};

edit("Reaper_Trail", root =>
{
    var fire = find(root, "GhostFire"); if (fire != null) sheet(fire, 2, 2);
    var rib = find(root, "SoulRibbonDark"); if (rib != null) rib.GetComponent<UnityEngine.ParticleSystemRenderer>().trailMaterial = mRibbon;
});
edit("Reaper_Aura", root =>
{
    var wisp = find(root, "WillOWisps");
    if (wisp != null) { sheet(wisp, 2, 2); wisp.GetComponent<UnityEngine.ParticleSystemRenderer>().trailMaterial = mRibbon; }
});
edit("Reaper_Soul", root =>
{
    var spirit = find(root, "Spirit");
    if (spirit != null) { var m = spirit.main; m.startColor = UnityEngine.Color.white; }
    var wisp = find(root, "Wisp"); if (wisp != null) sheet(wisp, 2, 2);
    var rim = find(root, "Rim");
    if (rim != null && root.transform.Find("SoulGlow") == null)
    {
        var go = UnityEngine.Object.Instantiate(rim.gameObject, root.transform);
        go.name = "SoulGlow";
        go.transform.SetSiblingIndex(0);
        var p = go.GetComponent<UnityEngine.ParticleSystem>();
        var m = p.main;
        m.startSize = 1.7f;
        m.startColor = new UnityEngine.Color(0.45f, 0.15f, 0.85f, 0.75f);
        var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
        r.sharedMaterial = mSoulGlow;
        r.sortingOrder = rim.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingOrder - 1;
    }
});

UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
