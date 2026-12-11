// Shadow Prince bậc 2/3 — lớp phụ. Chạy SAU shadow_tiers_vfx.cs (script đó dựng lại *_T2/_T3 → mất lớp phụ). Chạy lại được: xoá con "Accent_*" rồi thêm lại.
// Bậc 3 (sprite 2D vẽ): Shadow_canh3 (vòng ấn) + Shadow_canh3.1 (pha lê) + Shadow_quacau_vfx (vầng sáng) = Shadow_TierSigil khi trúng
//   (lưỡi hái: hit cuối mỗi step; quả cầu: trong Shadow_OrbBurstAir_T3); Shadow_canh1 = cổng xoáy trên trời, bí ngô rơi ra từ cổng
//   (Shadow_PumpkinDrop_T3 / Shadow_PumpkinDropBoss_T3); vầng sáng quanh đạn cầu và lúc tụ lực ở quả cầu trên tay.
// Bậc 2+3: hồn ma (Codex shadow_ghost_wisp_2x2.png) bay ra từ vệt chém / đuôi đạn / vụ nổ — bỏ qua nếu chưa có texture.
const string D = "Assets/_Game/Data/Configs/Hero/ShadowPrince/";
const string SPINE = "Assets/_Game/Model_Spine/Character/Shadow Prince/";
const string SO = SPINE + "Particle Systems/Tiers/";
const string VFX = "Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Vfx/";
const string VO = VFX + "Tiers/";
const string MAT = "Assets/_Game/Materials/Particle/ShadowPrince/";
const string MO = MAT + "Tiers/";
const string GHOST_TEX = "Assets/_Game/Texture/VFX/Hero/ShadowPrince/Tiers/shadow_ghost_wisp_2x2.png";
var log = new System.Text.StringBuilder();
UnityEditor.AssetDatabase.Refresh();

UnityEngine.Material mat(string name, string tex, bool additive)
{
    var path = MO + name + ".mat";
    var src = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(MAT + "M_shadow_book_charge.mat");
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (m == null) { m = new UnityEngine.Material(src); UnityEditor.AssetDatabase.CreateAsset(m, path); } else { m.shader = src.shader; m.CopyPropertiesFromMaterial(src); }
    m.mainTexture = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(tex);
    if (m.mainTexture == null) throw new System.Exception("tex " + tex);
    m.mainTextureScale = UnityEngine.Vector2.one; m.mainTextureOffset = UnityEngine.Vector2.zero;
    if (additive) { m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 1f); m.SetFloat("_SrcBlendAlpha", 1f); m.SetFloat("_DstBlendAlpha", 1f); }
    UnityEditor.EditorUtility.SetDirty(m);
    return m;
}
var mRing = mat("M_shadow_sigil_ring", SPINE + "Shadow_canh3.png", false);
var mCrystal = mat("M_shadow_sigil_crystal", SPINE + "Shadow_canh3.1.png", false);
// alpha blend: additive thành đĩa trắng chói trên map be
var mGlow = mat("M_shadow_glow", "Assets/_Game/Sprites/Weapon/Shadow/Shadow_quacau_vfx.png", false);
var mPortal = mat("M_shadow_portal", "Assets/_Game/Sprites/Weapon/Shadow/Shadow_canh1.png", false);
var hasGhost = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(GHOST_TEX) != null;
if (hasGhost)
{
    // import như trail 2x2 của đạn cầu (alpha trong suốt, clamp)
    var srcImp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath("Assets/_Game/Texture/VFX/Hero/ShadowPrince/shadow_orb_trail_2x2.png");
    var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(GHOST_TEX);
    var st = new UnityEditor.TextureImporterSettings(); srcImp.ReadTextureSettings(st); imp.SetTextureSettings(st);
    imp.SetPlatformTextureSettings(srcImp.GetDefaultPlatformTextureSettings());
    foreach (var plat in new[] { "Android", "iPhone" }) { var ps = srcImp.GetPlatformTextureSettings(plat); if (ps.overridden) imp.SetPlatformTextureSettings(ps); }
    imp.SaveAndReimport();
}
var mGhost = hasGhost ? mat("M_shadow_ghost_wisp", GHOST_TEX, false) : null;
log.Append(hasGhost ? "ghost tex OK; " : "ghost tex MISSING (bỏ qua hồn ma); ");

UnityEngine.Color C(float r, float g, float b, float a = 1f) => new UnityEngine.Color(r, g, b, a);
UnityEngine.Gradient fade(float inT, float outT)
{
    var g = new UnityEngine.Gradient();
    g.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1) },
              new[] { new UnityEngine.GradientAlphaKey(0, 0), new UnityEngine.GradientAlphaKey(1, inT), new UnityEngine.GradientAlphaKey(1, outT), new UnityEngine.GradientAlphaKey(0, 1) });
    return g;
}
UnityEngine.ParticleSystem.MinMaxCurve curve(params float[] tv)
{
    var keys = new UnityEngine.Keyframe[tv.Length / 2];
    for (int i = 0; i < keys.Length; i++) keys[i] = new UnityEngine.Keyframe(tv[i * 2], tv[i * 2 + 1]);
    return new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(keys));
}
// k = 1 / scale của gốc (prefab + event) để số đo dưới đây là world unit
UnityEngine.ParticleSystem layer(UnityEngine.GameObject parent, string name, UnityEngine.Material m, int sort, float time, int count, float k,
    float life, float size, UnityEngine.Color c0, UnityEngine.Color c1, bool world = true, bool sheet2x2 = false)
{
    var go = new UnityEngine.GameObject(name);
    go.transform.SetParent(parent.transform, false);
    var ps = go.AddComponent<UnityEngine.ParticleSystem>();
    ps.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.sharedMaterial = m; r.renderMode = UnityEngine.ParticleSystemRenderMode.Billboard; r.sortingLayerName = "VFX"; r.sortingOrder = sort;
    var main = ps.main; main.loop = false; main.playOnAwake = true; main.duration = time + 0.1f;
    main.simulationSpace = world ? UnityEngine.ParticleSystemSimulationSpace.World : UnityEngine.ParticleSystemSimulationSpace.Local;
    main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    main.startLifetime = life; main.startSpeed = 0f;
    main.startSize = size * k;
    main.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(c0, c1);
    var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(time, (short)count) });
    var sh = ps.shape; sh.enabled = false;
    var col = ps.colorOverLifetime; col.enabled = true; col.color = fade(0.1f, 0.65f);
    if (sheet2x2)
    {
        var tsa = ps.textureSheetAnimation; tsa.enabled = true; tsa.numTilesX = 2; tsa.numTilesY = 2;
        tsa.animation = UnityEngine.ParticleSystemAnimationType.WholeSheet; tsa.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 0.999f); tsa.cycleCount = 1;
    }
    return ps;
}
void scatter(UnityEngine.ParticleSystem ps, float k, float spMin, float spMax, float radius, float gravity, float spin, float arc = 360f, float rotZ = 0f)
{
    var main = ps.main; main.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(spMin * k, spMax * k); main.gravityModifier = gravity;
    var sh = ps.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; sh.radius = UnityEngine.Mathf.Max(0.01f, radius * k); sh.arc = arc;
    sh.rotation = new UnityEngine.Vector3(0f, 0f, rotZ);
    if (spin != 0f) { var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-spin, spin); }
    var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.limit = spMax * k * 0.45f; lim.dampen = 0.12f;
}
void clearAccents(UnityEngine.GameObject root)
{
    for (int i = root.transform.childCount - 1; i >= 0; i--)
        if (root.transform.GetChild(i).name.StartsWith("Accent_")) UnityEngine.Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
}
void editPrefab(string path, System.Action<UnityEngine.GameObject> edit)
{
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    try { clearAccents(root); edit(root); UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path); }
    finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
    log.Append(System.IO.Path.GetFileNameWithoutExtension(path) + " ok; ");
}
float dur(UnityEngine.GameObject root) { float d = 0f; foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) d = UnityEngine.Mathf.Max(d, ps.main.duration); return d; }

// ---- Ấn bậc 3: vòng tím vàng bung + xoay, vầng sáng, pha lê văng (k = 1/scale gốc)
void addSigil(UnityEngine.GameObject root, float k, float time, int sort)
{
    var ring = layer(root, "Accent_SigilRing", mRing, sort + 1, time, 1, k, 0.55f, 2.6f, UnityEngine.Color.white, UnityEngine.Color.white);
    var rs = ring.sizeOverLifetime; rs.enabled = true; rs.size = curve(0, 0.35f, 0.25f, 1f, 1, 1.15f);
    var rr = ring.rotationOverLifetime; rr.enabled = true; rr.z = -2.5f;
    var rm = ring.main; rm.startRotation = 0f;
    var glow = layer(root, "Accent_SigilGlow", mGlow, sort, time, 1, k, 0.35f, 3.2f, C(0.7f, 0.4f, 1f, 0.55f), C(0.7f, 0.4f, 1f, 0.55f));
    var gc = glow.colorOverLifetime; gc.color = fade(0.05f, 0.3f);
    var cr = layer(root, "Accent_SigilCrystals", mCrystal, sort + 2, time, 6, k, 0.55f, 0.8f, UnityEngine.Color.white, C(1f, 0.92f, 1f));
    var cm = cr.main; cm.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.55f * k, 0.9f * k); cm.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.45f, 0.65f);
    cm.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
    scatter(cr, k, 5f, 8f, 0.3f, 1.2f, 4f);
}

// ---- Hồn ma: Stretched Billboard = hình tự quay theo hướng bay (alignToDirection làm quad dựng nghiêng 3D → không thấy). Stretch vẽ đuôi đi trước → flipX.
const bool GhostFlipX = true;
void ghostRenderer(UnityEngine.ParticleSystem g)
{
    var r = g.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.renderMode = UnityEngine.ParticleSystemRenderMode.Stretch; r.lengthScale = 1f; r.velocityScale = 0f; r.cameraVelocityScale = 0f;
    r.flip = new UnityEngine.Vector3(GhostFlipX ? 1f : 0f, 0f, 0f);
}
void addGhosts(UnityEngine.GameObject root, float k, float time, int count, UnityEngine.Color c0, UnityEngine.Color c1, int sort, float spMin, float spMax, float radius, float arc = 360f, float rotZ = 0f)
{
    if (!hasGhost) return;
    var g = layer(root, "Accent_Ghosts", mGhost, sort, time, count, k, 0.6f, 1.8f, c0, c1, true, true);
    var gm = g.main; gm.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.5f, 0.75f); gm.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(1.4f * k, 2.1f * k);
    scatter(g, k, spMin, spMax, radius, -0.25f, 0f, arc, rotZ);
    ghostRenderer(g);
    var gs = g.sizeOverLifetime; gs.enabled = true; gs.size = curve(0, 0.5f, 0.25f, 1f, 1, 0.8f);
}
var GreenGhost0 = C(0.55f, 1f, 0.7f, 0.95f); var GreenGhost1 = C(0.8f, 1f, 0.85f, 0.95f);
var GoldGhost = C(1f, 0.9f, 0.55f, 0.95f);
var OrbGhost0 = C(0.72f, 0.7f, 1f, 0.95f); var OrbGhost1 = C(0.6f, 0.9f, 1f, 0.95f);

// ---- Lưỡi hái: hồn ma bay ra từ vệt chém (scale event: chém 1.3, lốc 1.5, vòng chém 1.1)
foreach (var t in new[] { 2, 3 })
{
    var c1 = t == 3 ? GoldGhost : GreenGhost1;
    editPrefab(SO + "Shadow_ScytheSlashA_T" + t + ".prefab", r => addGhosts(r, 1f / 1.3f, dur(r) * 0.35f, 4, GreenGhost0, c1, 2, 3f, 6f, 1.6f, 120f, 30f));
    editPrefab(SO + "vfx_attack2_T" + t + ".prefab", r => addGhosts(r, 1f / 1.5f, dur(r) * 0.3f, 5, GreenGhost0, c1, 2, 2.5f, 5f, 1.2f));
    editPrefab(SO + "vfx_attack3_T" + t + ".prefab", r => addGhosts(r, 1f / 1.1f, dur(r) * 0.25f, 5, GreenGhost0, c1, 2, 3f, 6f, 1.5f));
}

// ---- Quả cầu: đạn (gốc scale 3 lúc bay), nổ (gốc 1.4), tụ lực (event 1)
foreach (var t in new[] { 2, 3 })
{
    editPrefab(VO + "Shadow_OrbProjectile_T" + t + ".prefab", r =>
    {
        const float k = 1f / 3f;
        if (t == 3)
        {
            var g = layer(r, "Accent_Glow", mGlow, 3, 0f, 0, k, 0.4f, 2.4f, C(0.62f, 0.45f, 1f, 0.4f), C(0.5f, 0.6f, 1f, 0.4f), false);
            var gm = g.main; gm.loop = true; gm.duration = 1f;
            var ge = g.emission; ge.SetBursts(new UnityEngine.ParticleSystem.Burst[0]); ge.rateOverTime = 12f;
            var gc = g.colorOverLifetime; gc.color = fade(0.3f, 0.6f);
        }
        if (hasGhost)
        {
            var gh = layer(r, "Accent_Ghosts", mGhost, 4, 0f, 0, k, 0.5f, 2.2f, OrbGhost0, OrbGhost1, true, true);
            var gm = gh.main; gm.loop = true; gm.duration = 1f; gm.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(0.2f * k, 0.6f * k);
            var ge = gh.emission; ge.SetBursts(new UnityEngine.ParticleSystem.Burst[0]); ge.rateOverDistance = 0.6f; // theo unit world: ~10 con/giây ở tốc độ bay 16
            var sh = gh.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; sh.radius = 0.7f * k;
            // trôi theo hướng đạn → đầu ma đi trước
            var iv = gh.inheritVelocity; iv.enabled = true; iv.mode = UnityEngine.ParticleSystemInheritVelocityMode.Initial; iv.curve = 0.25f;
            ghostRenderer(gh);
            var gs = gh.sizeOverLifetime; gs.enabled = true; gs.size = curve(0, 1f, 1, 0.4f);
        }
    });
    editPrefab(VO + "Shadow_OrbBurstAir_T" + t + ".prefab", r =>
    {
        const float k = 1f / 1.4f;
        if (t == 3) addSigil(r, k, 0.02f, 8);
        addGhosts(r, k, 0.03f, 5, OrbGhost0, OrbGhost1, 9, 3f, 6f, 0.6f);
    });
    if (t == 3)
        editPrefab(VO + "Shadow_BookCharge_T3.prefab", r =>
        {
            var g = layer(r, "Accent_Glow", mGlow, 59, 0f, 1, 1f, 0.5f, 2.6f, C(0.62f, 0.45f, 1f, 0.55f), C(0.5f, 0.6f, 1f, 0.55f), false);
            var gs = g.sizeOverLifetime; gs.enabled = true; gs.size = curve(0, 0.5f, 0.7f, 1.1f, 1, 0.9f);
        });
}

// ---- Ấn trúng bậc 3 (prefab riêng, world scale 1) cho lưỡi hái
var sigilPath = VO + "Shadow_TierSigil.prefab";
{
    var root = new UnityEngine.GameObject("Shadow_TierSigil");
    try { addSigil(root, 1f, 0f, 8); UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, sigilPath); }
    finally { UnityEngine.Object.DestroyImmediate(root); }
    log.Append("Shadow_TierSigil ok; ");
}
var sigil = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(sigilPath);
{
    var so = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(D + "Weapon_Scythe_Shadow_3.asset"));
    int n = 0;
    foreach (var seq in new[] { "attackA", "attackB", "attackC", "attackChest", "attackTrap" })
    {
        var steps = so.FindProperty(seq + ".steps");
        for (int i = 0; i < steps.arraySize; i++)
        {
            var hits = steps.GetArrayElementAtIndex(i).FindPropertyRelative("hitEvents");
            if (hits.arraySize == 0) continue;
            var last = hits.GetArrayElementAtIndex(hits.arraySize - 1).FindPropertyRelative("hitVfxPrefab");
            if (last.objectReferenceValue != null && last.objectReferenceValue != sigil) continue;
            last.objectReferenceValue = sigil; n++;
        }
    }
    so.ApplyModifiedPropertiesWithoutUndo();
    log.Append("scythe3 sigil hits " + n + "; ");
}

// ---- Cổng bí ngô bậc 3: cổng xoáy sau chỗ bí ngô hiện ra, xoay, đóng lại khi bí ngô rơi
foreach (var name in new[] { "Shadow_PumpkinDrop", "Shadow_PumpkinDropBoss" })
{
    var dst = VO + name + "_T3.prefab";
    if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(dst) != null) { System.IO.File.Copy(VFX + name + ".prefab", dst, true); UnityEditor.AssetDatabase.ImportAsset(dst, UnityEditor.ImportAssetOptions.ForceUpdate); }
    else if (!UnityEditor.AssetDatabase.CopyAsset(VFX + name + ".prefab", dst)) throw new System.Exception("copy " + name);
    editPrefab(dst, r =>
    {
        var view = r.GetComponent<HeroTower.Hero.PumpkinDropView>();
        var dropH = new UnityEditor.SerializedObject(view).FindProperty("dropHeight").floatValue;
        var land = view.LandTime;
        var holder = new UnityEngine.GameObject("Accent_Portal");
        holder.transform.SetParent(r.transform, false);
        holder.transform.localPosition = new UnityEngine.Vector3(0f, dropH + 0.9f, 0f);
        var life = land + 0.25f;
        var portal = layer(holder, "Ring", mPortal, 49, 0f, 1, 1f, life, 4.2f, UnityEngine.Color.white, UnityEngine.Color.white, false);
        var pc = portal.colorOverLifetime; pc.color = fade(0.08f, 0.82f);
        var ps = portal.sizeOverLifetime; ps.enabled = true; ps.size = curve(0, 0f, 0.12f, 1.05f, 0.2f, 1f, 0.8f, 1f, 1, 0.2f);
        var pr = portal.rotationOverLifetime; pr.enabled = true; pr.z = -1.6f;
        var pm = portal.main; pm.startRotation = 0f;
        var glow = layer(holder, "Glow", mGlow, 48, 0f, 1, 1f, life, 5.5f, C(0.6f, 0.3f, 1f, 0.5f), C(0.6f, 0.3f, 1f, 0.5f), false);
        var gc = glow.colorOverLifetime; gc.color = fade(0.1f, 0.75f);
    });
}
// bí ngô bậc 3 trong data quả cầu 3
{
    var so = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(D + "Weapon_Orb_Shadow_3.asset"));
    var map = new System.Collections.Generic.Dictionary<string, string>
    {
        { VFX + "Shadow_PumpkinDrop.prefab", VO + "Shadow_PumpkinDrop_T3.prefab" },
        { VFX + "Shadow_PumpkinDropBoss.prefab", VO + "Shadow_PumpkinDropBoss_T3.prefab" },
    };
    var it = so.GetIterator(); int n = 0;
    while (it.Next(true))
    {
        if (it.propertyType != UnityEditor.SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
        if (!map.TryGetValue(UnityEditor.AssetDatabase.GetAssetPath(it.objectReferenceValue), out var np)) continue;
        var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(np);
        it.objectReferenceValue = it.objectReferenceValue is UnityEngine.Component c ? (UnityEngine.Object)go.GetComponent(c.GetType()) : go;
        n++;
    }
    so.ApplyModifiedPropertiesWithoutUndo();
    log.Append("orb3 pumpkin refs " + n + "; ");
}
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
