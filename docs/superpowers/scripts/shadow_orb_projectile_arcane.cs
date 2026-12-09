// Hình đạn cầu Shadow = kỹ thuật ArcaneOrb_NamEnemy (9 lớp CFXR + flipbook Nấm), đổi màu chất Shadow. Chạy lại an toàn
// (ghi đè chỉnh tay trên Shadow_OrbProjectile; giữ GUID nên Weapon_Book_Shadow không mất tham chiếu).
// Không sửa material dùng chung với quái: chỉ đổi startColor / colorOverLifetime của từng particle.
// Cỡ: Scale (data flyArrowTransformOverride ở step cầu), vì PlayerSpineAnimator đặt lại localScale đạn mỗi lần bắn.
// Hit: Shadow_OrbBurstAir = kỹ thuật "Arcane Hit - Nam Range" (VFX trúng của chính ArcaneOrb), cùng bảng màu, scale gốc BurstScale;
//      gán hitVfxPrefab cho hit[0] step cầu, bỏ groundHitVfxPrefab (vòm nổ chân quái).
const float Scale = 3f;
const float FlySpeed = 16f;
const float Hue = 0.74f;
const string ProjPath = "Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Vfx/Shadow_OrbProjectile.prefab";
const string SrcPath = "Assets/_Game/Prefabs/Arrow/ArcaneOrb_NamEnemy.prefab";
const float BurstScale = 1.4f;
const string BurstPath = "Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Vfx/Shadow_OrbBurstAir.prefab";
const string BurstSrcPath = "Assets/_Game/Prefabs/Particle/Combat/Nam/Arcane Hit - Nam Range.prefab";
const string TexDir = "Assets/_Game/Texture/VFX/Hero/ShadowPrince/";
const string MatDir = "Assets/_Game/Materials/Particle/ShadowPrince/";
const string BookPath = "Assets/_Game/Data/Configs/Hero/ShadowPrince/Weapon_Book_Shadow.asset";
var log = new System.Text.StringBuilder();

// Texture riêng (ChatGPT, BRIEF_orb_projectile_v2.md) — import như texture particle của Nấm; material = bản sao M_nam_arcane_orb
// (URP Particles/Unlit, alpha blend) đổi _BaseMap. Thiếu texture nào thì lớp đó giữ texture mượn.
System.Func<string, UnityEngine.Texture2D> tex = n =>
{
    var path = TexDir + n + ".png";
    var imp = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.TextureImporter;
    if (imp == null) return null;
    if (imp.mipmapEnabled || !imp.alphaIsTransparency || imp.wrapMode != UnityEngine.TextureWrapMode.Clamp)
    {
        imp.textureType = UnityEditor.TextureImporterType.Default;
        imp.mipmapEnabled = false; imp.alphaIsTransparency = true; imp.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        imp.SaveAndReimport();
    }
    return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(path);
};
var srcMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/_Game/Texture/VFX/Enemy/Nam/M_nam_arcane_orb.mat");
System.Func<string, UnityEngine.Material> mat = n =>
{
    var t = tex(n);
    if (t == null) return null;
    var path = MatDir + "M_" + n + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (m == null) { m = new UnityEngine.Material(srcMat); UnityEditor.AssetDatabase.CreateAsset(m, path); }
    else m.CopyPropertiesFromMaterial(srcMat);
    m.SetTexture("_BaseMap", t); m.mainTexture = t;
    UnityEditor.EditorUtility.SetDirty(m);
    return m;
};
var mCore = mat("shadow_orb_core");
var mWisps = mat("shadow_orb_wisps");
var mTrail = mat("shadow_orb_trail_2x2");
var mStar = mat("shadow_orb_impact_star");
log.AppendLine($"tex core={mCore != null} wisps={mWisps != null} trail={mTrail != null} star={mStar != null}");

// Độ sáng theo lớp: lớp alpha-blend làm nền tối (đọc được trên map be), lớp cộng sáng giữ sáng.
var valueMul = new System.Collections.Generic.Dictionary<string, float>
{
    ["Aura"] = 0.85f, ["ArcaneFlame"] = 0.38f, ["Trail Ember"] = 1f, ["Ember"] = 1f,
};
// Bảng màu A (tím sáng + cam vàng bí ngô): tia/hạt bay theo và giọt nổ lấy màu cam của đầu bí ngô.
const float OrangeHue = 0.08f;
var orangeLayers = new System.Collections.Generic.HashSet<string> { "Ember", "Trail Ember", "Droplets", "Sparks", "Electric" };
var hueNow = Hue;
var coreTint = new UnityEngine.Color(0.82f, 0.72f, 1f, 1f);

System.Func<UnityEngine.Color, float, UnityEngine.Color> remap = (c, v) =>
{
    UnityEngine.Color.RGBToHSV(c, out var h, out var s, out var val);
    if (s < 0.08f) return c;
    var o = UnityEngine.Color.HSVToRGB(hueNow, UnityEngine.Mathf.Min(1f, s * 1.05f), val * v);
    o.a = c.a; return o;
};
System.Func<UnityEngine.Gradient, float, UnityEngine.Gradient> remapG = (gr, v) =>
{
    if (gr == null) return null;
    var keys = gr.colorKeys;
    for (int i = 0; i < keys.Length; i++) keys[i].color = remap(keys[i].color, v);
    var n = new UnityEngine.Gradient { mode = gr.mode };
    n.SetKeys(keys, gr.alphaKeys); return n;
};
System.Func<UnityEngine.ParticleSystem.MinMaxGradient, float, UnityEngine.ParticleSystem.MinMaxGradient> remapMMG = (mg, v) =>
{
    switch (mg.mode)
    {
        case UnityEngine.ParticleSystemGradientMode.Color: return new UnityEngine.ParticleSystem.MinMaxGradient(remap(mg.color, v));
        case UnityEngine.ParticleSystemGradientMode.TwoColors: return new UnityEngine.ParticleSystem.MinMaxGradient(remap(mg.colorMin, v), remap(mg.colorMax, v));
        case UnityEngine.ParticleSystemGradientMode.Gradient: return new UnityEngine.ParticleSystem.MinMaxGradient(remapG(mg.gradient, v));
        case UnityEngine.ParticleSystemGradientMode.TwoGradients: return new UnityEngine.ParticleSystem.MinMaxGradient(remapG(mg.gradientMin, v), remapG(mg.gradientMax, v));
        default: return mg;
    }
};

var root = UnityEditor.PrefabUtility.LoadPrefabContents(ProjPath);
for (int i = root.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
foreach (var c in root.GetComponents<UnityEngine.Component>())
    if (!(c is UnityEngine.Transform) && !(c is HeroTower.Player.ArrowProjectile)) UnityEngine.Object.DestroyImmediate(c);

var src = UnityEditor.PrefabUtility.LoadPrefabContents(SrcPath);
foreach (UnityEngine.Transform child in src.transform)
{
    var copy = UnityEngine.Object.Instantiate(child.gameObject, root.transform, false);
    copy.name = child.name;
}
var srcProj = src.GetComponent<HeroTower.Player.ArrowProjectile>();
var proj = root.GetComponent<HeroTower.Player.ArrowProjectile>() ?? root.AddComponent<HeroTower.Player.ArrowProjectile>();
if (srcProj != null) UnityEditor.EditorUtility.CopySerialized(srcProj, proj);
UnityEditor.PrefabUtility.UnloadPrefabContents(src);

var so = new UnityEditor.SerializedObject(proj);
so.FindProperty("flySpeed").floatValue = FlySpeed;
so.FindProperty("arcHeight").floatValue = 0f;
so.ApplyModifiedPropertiesWithoutUndo();

foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
{
    var m = ps.main;
    var own = ps.name == "Core" ? mCore : ps.name == "Wisps" ? mWisps : null;
    if (own != null)
    {
        ps.GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial = own;
        m.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(UnityEngine.Color.white);
    }
    else if (ps.name == "Core" || ps.name == "Wisps")
    {
        m.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(coreTint);
    }
    else if (ps.name == "ArcaneFlame" && mTrail != null)
    {
        // Khói trail: 4 cụm vẽ sẵn màu → bỏ tint, chọn ngẫu nhiên 1 trong 4 ô, xoay ngẫu nhiên.
        ps.GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial = mTrail;
        m.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(UnityEngine.Color.white);
        m.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 2f * UnityEngine.Mathf.PI);
        var tsa = ps.textureSheetAnimation;
        tsa.enabled = true; tsa.mode = UnityEngine.ParticleSystemAnimationMode.Grid;
        tsa.numTilesX = 2; tsa.numTilesY = 2;
        tsa.animation = UnityEngine.ParticleSystemAnimationType.WholeSheet;
        tsa.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f);
        tsa.startFrame = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 3.999f / 4f);
        tsa.cycleCount = 1;
    }
    else
    {
        var v = valueMul.TryGetValue(ps.name, out var vv) ? vv : 1f;
        hueNow = orangeLayers.Contains(ps.name) ? OrangeHue : Hue;
        m.startColor = remapMMG(m.startColor, v);
        if (ps.colorOverLifetime.enabled)
        {
            var col = ps.colorOverLifetime;
            col.color = remapMMG(col.color, v);
        }
    }
    log.AppendLine($"{ps.name}: {UnityEngine.ColorUtility.ToHtmlStringRGBA(m.startColor.mode == UnityEngine.ParticleSystemGradientMode.Color ? m.startColor.color : m.startColor.colorMax)}");
}
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, ProjPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(root);

// Hit: FlameBurst (alpha-blend HDR) tối lại để không ra mảng hồng; quầng cộng sáng (Glow/Circle/Flare) thu nhỏ
// vì scale 1.4 làm chúng thành đĩa trắng trên map be.
var burstValue = new System.Collections.Generic.Dictionary<string, float> { ["FlameBurst"] = 0.85f, ["Droplets"] = 1f };
var burstSize = new System.Collections.Generic.Dictionary<string, float> { ["Glow"] = 0.6f, ["Circle"] = 0.6f, ["Flare"] = 0.55f };
System.Action<UnityEngine.GameObject> recolor = go =>
{
    foreach (var ps in go.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var m = ps.main;
        var v = burstValue.TryGetValue(ps.name, out var bv) ? bv : 1f;
        hueNow = orangeLayers.Contains(ps.name) ? OrangeHue : Hue;
        log.AppendLine($"burst layer {ps.name}");
        m.startColor = remapMMG(m.startColor, v);
        if (ps.colorOverLifetime.enabled) { var col = ps.colorOverLifetime; col.color = remapMMG(col.color, v); }
        if (burstSize.TryGetValue(ps.name, out var k))
        {
            if (m.startSize3D) { m.startSizeXMultiplier *= k; m.startSizeYMultiplier *= k; m.startSizeZMultiplier *= k; }
            else m.startSizeMultiplier *= k;
        }
    }
};
if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(BurstPath) == null)
    UnityEditor.AssetDatabase.CopyAsset(BurstSrcPath, BurstPath);
var burst = UnityEditor.PrefabUtility.LoadPrefabContents(BurstPath);
for (int i = burst.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(burst.transform.GetChild(i).gameObject);
var bsrc = UnityEditor.PrefabUtility.LoadPrefabContents(BurstSrcPath);
foreach (UnityEngine.Transform child in bsrc.transform)
{
    var copy = UnityEngine.Object.Instantiate(child.gameObject, burst.transform, false);
    copy.name = child.name;
}
UnityEditor.PrefabUtility.UnloadPrefabContents(bsrc);
burst.transform.localScale = UnityEngine.Vector3.one * BurstScale;
recolor(burst);
if (mStar != null)
{
    // Ngôi sao nổ vẽ sẵn thay mesh spikes CFXR (ra hồng): tắt renderer lớp Core, giữ các lớp con (Ring/Glow/Flare).
    var coreT = burst.transform.Find("Core");
    if (coreT != null) coreT.GetComponent<UnityEngine.ParticleSystemRenderer>().enabled = false;
    var starGo = new UnityEngine.GameObject("ImpactStar");
    starGo.transform.SetParent(burst.transform, false);
    var star = starGo.AddComponent<UnityEngine.ParticleSystem>();
    var sm = star.main;
    sm.loop = false; sm.playOnAwake = true; sm.duration = 0.4f; sm.startLifetime = 0.32f; sm.startSpeed = 0f;
    sm.startSize = 4.2f; sm.maxParticles = 1; sm.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
    sm.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    sm.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 2f * UnityEngine.Mathf.PI);
    var se = star.emission; se.rateOverTime = 0f; se.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, 1) });
    var ssh = star.shape; ssh.enabled = false;
    var sol = star.sizeOverLifetime; sol.enabled = true;
    sol.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(
        new UnityEngine.Keyframe(0f, 0.6f, 0f, 6f), new UnityEngine.Keyframe(0.25f, 1f), new UnityEngine.Keyframe(1f, 1.08f)));
    var scol = star.colorOverLifetime; scol.enabled = true;
    var sg = new UnityEngine.Gradient();
    sg.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0f), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1f) },
        new[] { new UnityEngine.GradientAlphaKey(1f, 0f), new UnityEngine.GradientAlphaKey(1f, 0.45f), new UnityEngine.GradientAlphaKey(0f, 1f) });
    scol.color = sg;
    var sr = starGo.GetComponent<UnityEngine.ParticleSystemRenderer>();
    sr.sharedMaterial = mStar; sr.renderMode = UnityEngine.ParticleSystemRenderMode.Billboard;
    sr.sortingOrder = coreT != null ? coreT.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingOrder : 5;
    sr.sortingLayerID = coreT != null ? coreT.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingLayerID : 0;
}
UnityEditor.PrefabUtility.SaveAsPrefabAsset(burst, BurstPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(burst);
var burstPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(BurstPath);
log.AppendLine($"burst {BurstPath} scale={BurstScale}");

var book = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(BookPath);
var projectile = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Player.ArrowProjectile>(ProjPath);
foreach (var seq in new[] { book.attackB, book.attackC, book.attackChest })
foreach (var step in seq.steps)
{
    if (step.flyArrowPrefabOverride != projectile) continue;
    step.overrideArrowTransform = true;
    step.flyArrowTransformOverride = new HeroTower.Entities.ArrowIconTranform { localScale = UnityEngine.Vector3.one * Scale };
    if (step.hitEvents.Count > 0)
    {
        step.hitEvents[0].hitVfxPrefab = burstPrefab;
        step.hitEvents[0].groundHitVfxPrefab = null;
    }
    log.AppendLine($"scale {Scale} → {step.animationName}");
}
UnityEditor.EditorUtility.SetDirty(book);
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
