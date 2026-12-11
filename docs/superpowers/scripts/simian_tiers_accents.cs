// Khỉ bậc 2/3 — lớp phụ từ texture Codex (Texture/VFX/Hero/DivineSimian/Tiers/).
// Chạy SAU simian_tiers_vfx.cs (script đó dựng lại *_T2/_T3 từ bản gốc → mất lớp phụ). Chạy lại được: xoá con "Accent_*"/"FlyTrail" rồi thêm lại.
//  - Gậy T2: lá trúc xanh bay theo vệt chém. Gậy T3: mây cát tường vàng + tia lửa.
//  - Đòn Boss đồ cưỡi (vfx_attack4.1) T2: cánh sen bung. T3: xoáy khói vàng + tia lửa.
//  - Trap: Simian_LotusEngulf (sen khép bọc quái), Simian_GourdEngulf (hồ lô hút: xoáy thu nhỏ + đốm lửa hút vào).
//  - Khi bay: FlyTrail trên Simian_Cloud2 (cánh sen rơi) / Simian_Cloud3 (đốm lửa + mây nhỏ), gán vào WeaponMountView.flyOnly.
const string D = "Assets/_Game/Data/Configs/Hero/DivineSimian/";
const string PS = "Assets/_Game/Model_Spine/Character/Divine Simian/Particle Systems/";
const string O = PS + "Tiers/";
const string TX = "Assets/_Game/Texture/VFX/Hero/DivineSimian/Tiers/";
const string CP = "Assets/_Game/Prefabs/Character/Heroes/DivineSimian/Cloud/";
const string CK = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
var log = new System.Text.StringBuilder();
UnityEditor.AssetDatabase.Refresh();

// ---- material: alpha blend (giữ màu trên nền sáng) + additive cho tia lửa
UnityEngine.Material mat(string template, string name, string tex)
{
    var path = O + name + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    var src = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(template);
    if (m == null) { m = new UnityEngine.Material(src); UnityEditor.AssetDatabase.CreateAsset(m, path); } else m.CopyPropertiesFromMaterial(src);
    m.mainTexture = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(tex);
    if (m.mainTexture == null) throw new System.Exception("tex " + tex);
    m.mainTextureScale = UnityEngine.Vector2.one; m.mainTextureOffset = UnityEngine.Vector2.zero;
    UnityEditor.EditorUtility.SetDirty(m);
    return m;
}
var ALPHA = CK + "Sword/Materials/M_chrono_debris_2x2.mat";
var ADD = CK + "Sword/Tiers/M_chrono_twinkle_add.mat";
var mLeaf = mat(ALPHA, "M_simian_bamboo_leaf", TX + "simian_bamboo_leaf_2x2.png");
var mPetal = mat(ALPHA, "M_simian_lotus_petal", TX + "simian_lotus_petal_2x2.png");
var mCloud = mat(ALPHA, "M_simian_auspicious_cloud", TX + "simian_auspicious_cloud.png");
var mSwirl = mat(ALPHA, "M_simian_suction_swirl", TX + "simian_suction_swirl.png");
var mGlow = mat(ALPHA, "M_simian_glow", "Assets/Epic Toon FX/Textures/glow1.png");
var mSpark = mat(ADD, "M_simian_spark_add", "Assets/_Game/Texture/VFX/Hero/ChronoKnight/Tiers/chrono_twinkle.png");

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
UnityEngine.ParticleSystem addPs(UnityEngine.GameObject parent, string name, UnityEngine.Material m, bool world, int sort, bool sheet2x2)
{
    var go = new UnityEngine.GameObject(name);
    go.transform.SetParent(parent.transform, false);
    var ps = go.AddComponent<UnityEngine.ParticleSystem>();
    ps.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.sharedMaterial = m; r.renderMode = UnityEngine.ParticleSystemRenderMode.Billboard; r.sortingLayerName = "VFX"; r.sortingOrder = sort;
    var main = ps.main; main.loop = false; main.playOnAwake = true; main.duration = 1f;
    main.simulationSpace = world ? UnityEngine.ParticleSystemSimulationSpace.World : UnityEngine.ParticleSystemSimulationSpace.Local;
    main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    main.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, UnityEngine.Mathf.PI * 2f);
    var em = ps.emission; em.rateOverTime = 0;
    var sh = ps.shape; sh.enabled = false;
    var col = ps.colorOverLifetime; col.enabled = true; col.color = fade(0.1f, 0.7f);
    if (sheet2x2)
    {
        var tsa = ps.textureSheetAnimation; tsa.enabled = true; tsa.numTilesX = 2; tsa.numTilesY = 2;
        tsa.animation = UnityEngine.ParticleSystemAnimationType.WholeSheet; tsa.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 0.999f); tsa.cycleCount = 1;
    }
    return ps;
}
// burst vật thể (lá/cánh/mây) bung ra từ tâm, k = 1/scale của event để ra đúng kích thước world
UnityEngine.ParticleSystem burst(UnityEngine.GameObject root, string name, UnityEngine.Material m, bool sheet, int count, float time, float k,
    float lifeMin, float lifeMax, float spMin, float spMax, float szMin, float szMax, UnityEngine.Color c0, UnityEngine.Color c1, float gravity, float spin, float radius, int sort)
{
    var ps = addPs(root, name, m, true, sort, sheet);
    var mm = ps.main; mm.duration = time + 0.1f;
    mm.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
    mm.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(spMin * k, spMax * k);
    mm.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(szMin * k, szMax * k);
    mm.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(c0, c1);
    mm.gravityModifier = gravity;
    var e = ps.emission; e.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(time, (short)count) });
    var sh = ps.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; sh.radius = radius * k;
    if (spin != 0f) { var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-spin, spin); }
    var vel = ps.limitVelocityOverLifetime; vel.enabled = true; vel.limit = spMax * k * 0.4f; vel.dampen = 0.15f;
    return ps;
}
UnityEngine.Color C(float r, float g, float b, float a = 1f) => new UnityEngine.Color(r, g, b, a);
void clearAccents(UnityEngine.GameObject root, string prefix)
{
    for (int i = root.transform.childCount - 1; i >= 0; i--)
        if (root.transform.GetChild(i).name.StartsWith(prefix)) UnityEngine.Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
}
void editPrefab(string path, System.Action<UnityEngine.GameObject> edit)
{
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    try { edit(root); UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path); }
    finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
    log.Append(System.IO.Path.GetFileNameWithoutExtension(path) + " ok; ");
}
float dur(UnityEngine.GameObject root) => root.GetComponent<UnityEngine.ParticleSystem>().main.duration;

// ---- Gậy (event scale ~0.35 → k ≈ 2.8)
const float KS = 2.8f;
foreach (var n in new[] { "vfx_attack1", "vfx_attack2.1", "vfx_attack2.3" })
{
    editPrefab(O + n + "_T2.prefab", r =>
    {
        clearAccents(r, "Accent_");
        burst(r, "Accent_Leaves", mLeaf, true, 7, dur(r) * 0.3f, KS, 0.55f, 0.85f, 3f, 6f, 1.0f, 1.6f, C(0.45f, 0.92f, 0.55f), C(0.75f, 1f, 0.65f), 0.25f, 6f, 0.6f, 2);
    });
    editPrefab(O + n + "_T3.prefab", r =>
    {
        clearAccents(r, "Accent_");
        var cl = burst(r, "Accent_Clouds", mCloud, false, 3, dur(r) * 0.35f, KS, 0.55f, 0.75f, 1.5f, 3f, 1.6f, 2.2f, C(1f, 0.86f, 0.42f), C(1f, 0.72f, 0.38f), 0f, 0f, 0.5f, 2);
        var csz = cl.sizeOverLifetime; csz.enabled = true; csz.size = curve(0, 0.5f, 0.3f, 1f, 1, 1.15f);
        var cm = cl.main; cm.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
        burst(r, "Accent_Sparks", mSpark, false, 9, dur(r) * 0.3f, KS, 0.3f, 0.5f, 4f, 8f, 0.5f, 0.9f, C(1f, 0.85f, 0.35f), C(1f, 0.45f, 0.2f), 0f, 0f, 0.3f, 3);
    });
}

// ---- Đòn Boss đồ cưỡi: nắm đấm vfx_attack4.1 (event scale 0.4 → k = 2.5), trúng ở ~40% flipbook
const float KM = 2.5f;
editPrefab(O + "vfx_attack4.1_T2.prefab", r =>
{
    clearAccents(r, "Accent_");
    burst(r, "Accent_Petals", mPetal, true, 9, dur(r) * 0.4f, KM, 0.6f, 0.9f, 3.5f, 6f, 0.9f, 1.4f, C(1f, 0.62f, 0.8f), C(1f, 0.85f, 0.92f), 0.3f, 5f, 0.5f, 2);
});
editPrefab(O + "vfx_attack4.1_T3.prefab", r =>
{
    clearAccents(r, "Accent_");
    var sw = burst(r, "Accent_Swirl", mSwirl, false, 1, dur(r) * 0.4f, KM, 0.5f, 0.5f, 0f, 0f, 3.2f, 3.2f, C(1f, 0.78f, 0.35f, 0.9f), C(1f, 0.78f, 0.35f, 0.9f), 0f, 0f, 0f, 1);
    var sws = sw.sizeOverLifetime; sws.enabled = true; sws.size = curve(0, 0.4f, 0.5f, 1f, 1, 1.2f);
    var swr = sw.rotationOverLifetime; swr.enabled = true; swr.z = -9f;
    burst(r, "Accent_Sparks", mSpark, false, 10, dur(r) * 0.4f, KM, 0.35f, 0.55f, 4f, 8f, 0.5f, 0.9f, C(1f, 0.85f, 0.35f), C(1f, 0.4f, 0.15f), 0f, 0f, 0.3f, 3);
});

// ---- Trap: dựng mới từ đầu (world scale 1, đặt ở quái như CloudEngulf)
UnityEngine.GameObject newPrefab(string path, System.Action<UnityEngine.GameObject> build)
{
    var root = new UnityEngine.GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
    try
    {
        build(root);
        var existing = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
        if (existing != null)
        {
            // giữ GUID: ghi vào prefab cũ
            var inst = UnityEditor.PrefabUtility.LoadPrefabContents(path);
            try
            {
                for (int i = inst.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(inst.transform.GetChild(i).gameObject);
                while (root.transform.childCount > 0) root.transform.GetChild(0).SetParent(inst.transform, false);
                UnityEditor.PrefabUtility.SaveAsPrefabAsset(inst, path);
            }
            finally { UnityEditor.PrefabUtility.UnloadPrefabContents(inst); }
        }
        else UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    }
    finally { UnityEngine.Object.DestroyImmediate(root); }
    log.Append(System.IO.Path.GetFileNameWithoutExtension(path) + " built; ");
    return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
}

var lotusEngulf = newPrefab(CP + "Simian_LotusEngulf.prefab", r =>
{
    var glow = addPs(r, "Glow", mGlow, true, 49, false);
    var gm = glow.main; gm.startLifetime = 1.2f; gm.startSpeed = 0f; gm.startSize = 3.8f; gm.startColor = C(1f, 0.6f, 0.82f, 0.8f); gm.duration = 1.2f;
    var ge = glow.emission; ge.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)1) });
    var gc = glow.colorOverLifetime; gc.color = fade(0.25f, 0.7f);

    // cánh sen xếp vòng quanh quái rồi khép vào
    var close = addPs(r, "PetalsClose", mPetal, true, 51, true);
    var cm = close.main; cm.startLifetime = 1.0f; cm.startSpeed = -1.4f; cm.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(1.3f, 1.7f); cm.duration = 1.2f;
    cm.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(C(1f, 0.6f, 0.8f), C(1f, 0.82f, 0.9f));
    var ce = close.emission; ce.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)10) });
    var csh = close.shape; csh.enabled = true; csh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; csh.radius = 1.8f; csh.radiusThickness = 0f;
    var cs = close.sizeOverLifetime; cs.enabled = true; cs.size = curve(0, 0.4f, 0.25f, 1f, 1, 0.8f);
    var cc = close.colorOverLifetime; cc.color = fade(0.15f, 0.75f);

    // cuối: vài cánh bung ra rơi xuống
    var outp = burst(r, "PetalsOut", mPetal, true, 8, 0.85f, 1f, 0.5f, 0.8f, 2.5f, 4.5f, 0.7f, 1.1f, C(1f, 0.62f, 0.8f), C(1f, 0.85f, 0.92f), 0.4f, 5f, 0.3f, 52);
    var om = outp.main; om.duration = 1.2f;
});
var gourdEngulf = newPrefab(CP + "Simian_GourdEngulf.prefab", r =>
{
    for (int i = 0; i < 2; i++)
    {
        var sw = addPs(r, "Swirl" + (i + 1), mSwirl, true, 50 + i, false);
        var sm = sw.main; sm.startLifetime = 1.0f; sm.startSpeed = 0f; sm.startSize = i == 0 ? 4.2f : 3.2f; sm.duration = 1.2f; sm.startDelay = i * 0.15f;
        sm.startColor = i == 0 ? C(1f, 0.78f, 0.35f, 0.9f) : C(1f, 0.55f, 0.25f, 0.7f);
        var se = sw.emission; se.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)1) });
        var ss = sw.sizeOverLifetime; ss.enabled = true; ss.size = curve(0, 1f, 1, 0.12f);
        var sr = sw.rotationOverLifetime; sr.enabled = true; sr.z = i == 0 ? -10f : -14f;
        var sc = sw.colorOverLifetime; sc.color = fade(0.15f, 0.8f);
    }
    var em = addPs(r, "EmbersIn", mSpark, true, 53, false);
    var emm = em.main; emm.startLifetime = 0.7f; emm.startSpeed = -3f; emm.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.35f, 0.6f); emm.duration = 0.7f;
    emm.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(C(1f, 0.88f, 0.4f), C(1f, 0.5f, 0.2f));
    var eme = em.emission; eme.rateOverTime = 22f;
    var emsh = em.shape; emsh.enabled = true; emsh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; emsh.radius = 2.3f; emsh.radiusThickness = 0f;
    var emc = em.colorOverLifetime; emc.color = fade(0.2f, 0.8f);
});

// ---- Khi bay: thêm FlyTrail vào prefab đồ cưỡi (giữ nguyên phần user đã chỉnh), gán flyOnly
void flyTrail(string path, System.Action<UnityEngine.GameObject> build)
{
    editPrefab(path, r =>
    {
        clearAccents(r, "FlyTrail");
        var t = new UnityEngine.GameObject("FlyTrail");
        t.transform.SetParent(r.transform, false);
        build(t);
        var so = new UnityEditor.SerializedObject(r.GetComponent<HeroTower.Hero.WeaponMountView>());
        so.FindProperty("flyOnly").objectReferenceValue = t;
        so.ApplyModifiedPropertiesWithoutUndo();
    });
}
flyTrail(CP + "Simian_Cloud2.prefab", t =>
{
    var p = addPs(t, "Petals", mPetal, true, 0, true);
    var m = p.main; m.loop = true; m.duration = 1f; m.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.9f, 1.3f);
    m.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(0.1f, 0.4f); m.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.3f, 0.5f);
    m.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(C(1f, 0.62f, 0.8f), C(1f, 0.85f, 0.92f)); m.gravityModifier = 0.12f; m.maxParticles = 30;
    var e = p.emission; e.rateOverTime = 1.5f; e.rateOverDistance = 1.2f;
    var sh = p.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; sh.radius = 0.6f;
    var rot = p.rotationOverLifetime; rot.enabled = true; rot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-3f, 3f);
    var col = p.colorOverLifetime; col.color = fade(0.15f, 0.6f);
});
flyTrail(CP + "Simian_Cloud3.prefab", t =>
{
    var p = addPs(t, "Embers", mSpark, true, 0, false);
    var m = p.main; m.loop = true; m.duration = 1f; m.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.4f, 0.7f);
    m.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(0.2f, 0.8f); m.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.15f, 0.3f);
    m.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(C(1f, 0.88f, 0.4f), C(1f, 0.5f, 0.2f)); m.gravityModifier = -0.05f; m.maxParticles = 40;
    var e = p.emission; e.rateOverTime = 4f; e.rateOverDistance = 2f;
    var sh = p.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; sh.radius = 0.5f;
    var col = p.colorOverLifetime; col.color = fade(0.1f, 0.6f);

    var c = addPs(t, "Clouds", mCloud, true, -1, false);
    var cm = c.main; cm.loop = true; cm.duration = 1f; cm.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.6f, 0.9f);
    cm.startSpeed = 0.1f; cm.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.45f, 0.7f); cm.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
    cm.startColor = C(1f, 0.86f, 0.5f, 0.85f); cm.maxParticles = 12;
    var ce = c.emission; ce.rateOverDistance = 0.45f;
    var cs = c.sizeOverLifetime; cs.enabled = true; cs.size = curve(0, 0.6f, 1, 1.1f);
    var cc = c.colorOverLifetime; cc.color = fade(0.15f, 0.5f);
});

// ---- data: Trap của đồ cưỡi 2/3 → engulf mới
void setTrap(string asset, UnityEngine.GameObject prefab)
{
    var so = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(asset));
    var engulf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(CP + "Simian_CloudEngulf.prefab");
    var it = so.GetIterator(); int n = 0;
    while (it.Next(true))
        if (it.propertyType == UnityEditor.SerializedPropertyType.ObjectReference && (it.objectReferenceValue == engulf || it.objectReferenceValue == prefab)) { it.objectReferenceValue = prefab; n++; }
    so.ApplyModifiedPropertiesWithoutUndo();
    log.Append(System.IO.Path.GetFileNameWithoutExtension(asset) + " trap refs " + n + "; ");
}
setTrap(D + "Weapon_Cloud_Simian_2.asset", lotusEngulf);
setTrap(D + "Weapon_Cloud_Simian_3.asset", gourdEngulf);

UnityEditor.AssetDatabase.SaveAssets();
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\s\405071078441\scratchpad\simian_accents.txt", log.ToString());
return log.ToString();
